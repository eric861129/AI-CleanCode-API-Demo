param(
    [Parameter(Mandatory = $true)]
    [string]$Worktree,

    [Parameter(Mandatory = $true)]
    [string]$OraclePath,

    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory
)

$ErrorActionPreference = "Stop"

$resolvedWorktree = (Resolve-Path -LiteralPath $Worktree).Path
$resolvedOraclePath = (Resolve-Path -LiteralPath $OraclePath).Path

if (Test-Path -LiteralPath $OutputDirectory)
{
    $existingFiles = @(Get-ChildItem -LiteralPath $OutputDirectory -File -ErrorAction SilentlyContinue)
    if ($existingFiles.Count -gt 0)
    {
        throw "驗證輸出目錄已有檔案，拒絕覆寫：$OutputDirectory"
    }
}
else
{
    New-Item -ItemType Directory -Path $OutputDirectory | Out-Null
}

$resolvedOutputDirectory = (Resolve-Path -LiteralPath $OutputDirectory).Path
$oracleTarget = Join-Path $resolvedWorktree "tests\WorkItems.Api.Tests\Day28HostOracleTests.cs"
$timeline = [ordered]@{}

function Invoke-ValidationStep
{
    param(
        [Parameter(Mandatory = $true)]
        [string]$Name,

        [Parameter(Mandatory = $true)]
        [scriptblock]$Command
    )

    $outputPath = Join-Path $resolvedOutputDirectory "$Name.txt"
    $startedAt = Get-Date
    & $Command 2>&1 | Tee-Object -FilePath $outputPath
    $exitCode = $LASTEXITCODE
    $finishedAt = Get-Date

    $timeline[$Name] = [ordered]@{
        startedAt = $startedAt.ToString("o")
        finishedAt = $finishedAt.ToString("o")
        durationSeconds = [Math]::Round(($finishedAt - $startedAt).TotalSeconds, 3)
        exitCode = $exitCode
    }

    if ($exitCode -ne 0)
    {
        throw "驗證步驟失敗：$Name"
    }
}

Copy-Item -LiteralPath $resolvedOraclePath -Destination $oracleTarget

try
{
    Invoke-ValidationStep "01-restore" {
        dotnet restore (Join-Path $resolvedWorktree "AiCleanCode.sln") --locked-mode
    }
    Invoke-ValidationStep "02-build" {
        dotnet build (Join-Path $resolvedWorktree "AiCleanCode.sln") --no-restore --configuration Release
    }
    Invoke-ValidationStep "03-tests-with-host-oracle" {
        dotnet test (Join-Path $resolvedWorktree "AiCleanCode.sln") --no-build --configuration Release
    }
    Invoke-ValidationStep "04-format" {
        dotnet format (Join-Path $resolvedWorktree "AiCleanCode.sln") --verify-no-changes --no-restore
    }
    Invoke-ValidationStep "05-publish" {
        dotnet publish (Join-Path $resolvedWorktree "src\WorkItems.Api\WorkItems.Api.csproj") --no-restore --configuration Release
    }
    Invoke-ValidationStep "06-series-smoke" {
        & (Join-Path $resolvedWorktree "scripts\run-series-baseline-smoke.ps1")
    }
}
finally
{
    if (Test-Path -LiteralPath $oracleTarget)
    {
        Remove-Item -LiteralPath $oracleTarget
    }

    $timeline | ConvertTo-Json -Depth 4 |
        Set-Content -LiteralPath (Join-Path $resolvedOutputDirectory "timeline.json") -Encoding UTF8
}

