param(
    [Parameter(Mandatory = $true)]
    [string]$Worktree,

    [Parameter(Mandatory = $true)]
    [string]$OraclePath,

    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory
)

$ErrorActionPreference = "Stop"
$baseCommit = "65e68e7977dec0284cd9450d1a82a0f38c448db0"
$resolvedWorktree = (Resolve-Path -LiteralPath $Worktree).Path
$resolvedOraclePath = (Resolve-Path -LiteralPath $OraclePath).Path
if (-not (Test-Path -LiteralPath $OutputDirectory))
{
    New-Item -ItemType Directory -Path $OutputDirectory | Out-Null
}
$resolvedOutputDirectory = (Resolve-Path -LiteralPath $OutputDirectory).Path
$injectedOraclePath = Join-Path $resolvedWorktree "tests\WorkItems.Api.Tests\Day32RescheduleDueAtOracleTests.cs"

function Invoke-Gate
{
    param(
        [string]$Name,
        [scriptblock]$Action
    )

    $logPath = Join-Path $resolvedOutputDirectory "$Name.txt"
    & $Action 2>&1 | Tee-Object -FilePath $logPath
    if ($LASTEXITCODE -ne 0)
    {
        throw "Gate 失敗：$Name"
    }
}

try
{
    Push-Location -LiteralPath $resolvedWorktree
    Copy-Item -LiteralPath $resolvedOraclePath -Destination $injectedOraclePath

    Invoke-Gate "01-restore" {
        dotnet restore (Join-Path $resolvedWorktree "AiCleanCode.sln") --locked-mode
    }
    Invoke-Gate "02-build" {
        dotnet build (Join-Path $resolvedWorktree "AiCleanCode.sln") --no-restore --configuration Release
    }
    Invoke-Gate "03-tests-with-host-oracle" {
        dotnet test (Join-Path $resolvedWorktree "AiCleanCode.sln") --no-build --configuration Release
    }
    Invoke-Gate "04-format" {
        dotnet format (Join-Path $resolvedWorktree "AiCleanCode.sln") --verify-no-changes --no-restore
    }
    Invoke-Gate "05-series-smoke" {
        & (Join-Path $resolvedWorktree "scripts\run-series-baseline-smoke.ps1")
    }

    $changedFiles = @(git -C $resolvedWorktree diff --name-only $baseCommit HEAD)
    $forbiddenChanges = @($changedFiles | Where-Object {
        $_ -match '(^|/)(AiCleanCode\.sln|.*\.csproj|packages\.lock\.json)$' -or
        $_ -match '^src/WorkItems\.Api/Data/WorkItemsDbContext\.cs$'
    })
    $architectureResult = [ordered]@{
        baseCommit = $baseCommit
        candidateCommit = (git -C $resolvedWorktree rev-parse HEAD).Trim()
        changedFiles = $changedFiles
        forbiddenProjectPackageOrSchemaChanges = $forbiddenChanges
        passed = $forbiddenChanges.Count -eq 0
    }
    $architectureResult |
        ConvertTo-Json -Depth 4 |
        Set-Content -LiteralPath (Join-Path $resolvedOutputDirectory "06-architecture-gate.json") -Encoding UTF8
    if ($forbiddenChanges.Count -ne 0)
    {
        throw "Architecture Gate 發現未授權的 Project、Package 或 Schema 變更。"
    }

    "PASS" | Set-Content -LiteralPath (Join-Path $resolvedOutputDirectory "validation-status.txt") -Encoding UTF8
}
catch
{
    "FAIL`r`n$($_.Exception.Message)" |
        Set-Content -LiteralPath (Join-Path $resolvedOutputDirectory "validation-status.txt") -Encoding UTF8
    throw
}
finally
{
    if (Test-Path -LiteralPath $injectedOraclePath)
    {
        Remove-Item -LiteralPath $injectedOraclePath
    }

    Pop-Location
}
