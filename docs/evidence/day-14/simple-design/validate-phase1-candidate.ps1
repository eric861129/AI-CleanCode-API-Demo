param(
    [Parameter(Mandatory = $true)]
    [string]$Worktree,

    [Parameter(Mandatory = $true)]
    [string]$OraclePath
)

$ErrorActionPreference = "Stop"
$baselineCommit = "eb95ef658d5ae5081c1be6e667f7d4e7a8399440"
$resolvedWorktree = (Resolve-Path -LiteralPath $Worktree).Path
$resolvedOraclePath = (Resolve-Path -LiteralPath $OraclePath).Path
$injectedOraclePath = Join-Path $resolvedWorktree "tests\WorkItems.Api.Tests\Day14CurrentBehaviorOracleTests.cs"
$changedFiles = @(git -C $resolvedWorktree diff --name-only $baselineCommit HEAD)

if (@(git -C $resolvedWorktree status --porcelain).Count -ne 0)
{
    throw "候選 Worktree 驗證前必須乾淨：$resolvedWorktree"
}

$unexpectedFiles = @($changedFiles | Where-Object { $_ -notmatch '^src/WorkItems\.Api/.+\.cs$' })
if ($unexpectedFiles.Count -gt 0)
{
    throw "第一階段候選修改了未授權檔案：$($unexpectedFiles -join ', ')"
}

Copy-Item -LiteralPath $resolvedOraclePath -Destination $injectedOraclePath

try
{
    Push-Location $resolvedWorktree
    try
    {
        $env:Logging__EventLog__LogLevel__Default = "None"
        Write-Output "CANDIDATE_HEAD=$(git rev-parse HEAD)"
        if ($changedFiles.Count -eq 0)
        {
            Write-Output "CHANGED_FILES=(none; valid no-op candidate)"
        }
        else
        {
            Write-Output "CHANGED_FILES=$($changedFiles -join ',')"
        }
        dotnet restore .\AiCleanCode.sln --locked-mode -p:NuGetAudit=false
        if ($LASTEXITCODE -ne 0) { throw "Restore 失敗" }
        dotnet build .\AiCleanCode.sln --no-restore --configuration Release
        if ($LASTEXITCODE -ne 0) { throw "Build 失敗" }
        dotnet test --solution .\AiCleanCode.sln --no-build --configuration Release --no-progress
        if ($LASTEXITCODE -ne 0) { throw "Test 失敗" }
        dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
        if ($LASTEXITCODE -ne 0) { throw "Format 失敗" }
        git diff --check "$baselineCommit..HEAD"
        if ($LASTEXITCODE -ne 0) { throw "git diff --check 失敗" }
        .\scripts\run-series-baseline-smoke.ps1
        if ($LASTEXITCODE -ne 0) { throw "Smoke 失敗" }
    }
    finally
    {
        Pop-Location
    }
}
finally
{
    if (Test-Path -LiteralPath $injectedOraclePath)
    {
        Remove-Item -LiteralPath $injectedOraclePath
    }
}

if (@(git -C $resolvedWorktree status --porcelain).Count -ne 0)
{
    throw "第一階段候選驗證後 Worktree 不乾淨：$resolvedWorktree"
}

Write-Output "HOST_VALIDATION=PASS"
