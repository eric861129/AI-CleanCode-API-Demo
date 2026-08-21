param(
    [Parameter(Mandatory = $true)]
    [string]$Worktree,

    [Parameter(Mandatory = $true)]
    [string]$OraclePath
)

$ErrorActionPreference = "Stop"

$resolvedWorktree = (Resolve-Path -LiteralPath $Worktree).Path
$resolvedOraclePath = (Resolve-Path -LiteralPath $OraclePath).Path
$injectedOraclePath = Join-Path $resolvedWorktree "tests\WorkItems.Api.Tests\Day12EscalationOracleTests.cs"
$baselineCommit = "fc06aa4f02840c0afb5008043b5f219787db8fb9"
$commitRange = "$baselineCommit..HEAD"
$allowedFiles = @(
    "src/WorkItems.Api/Notifications/NotificationGateway.cs",
    "src/WorkItems.Api/OverdueWorkItemProcessor.cs",
    "tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs",
    "tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs"
)

$statusBefore = @(git -C $resolvedWorktree status --porcelain)
if ($LASTEXITCODE -ne 0 -or $statusBefore.Count -ne 0)
{
    throw "候選 Worktree 驗證前必須乾淨：$resolvedWorktree"
}

$changedFiles = @(git -C $resolvedWorktree diff --name-only $baselineCommit HEAD)
if ($LASTEXITCODE -ne 0)
{
    throw "無法取得候選 Diff：$resolvedWorktree"
}

$unexpectedFiles = @($changedFiles | Where-Object { $_ -notin $allowedFiles })
if ($unexpectedFiles.Count -gt 0)
{
    throw "候選修改了未授權檔案：$($unexpectedFiles -join ', ')"
}

Copy-Item -LiteralPath $resolvedOraclePath -Destination $injectedOraclePath

try
{
    Push-Location $resolvedWorktree
    try
    {
        $env:Logging__EventLog__LogLevel__Default = "None"

        Write-Output "CANDIDATE_HEAD=$(git rev-parse HEAD)"
        Write-Output "COMMIT_COUNT=$(git rev-list --count $commitRange)"
        Write-Output "CHANGED_FILES=$($changedFiles -join ',')"

        dotnet restore .\AiCleanCode.sln --locked-mode -p:NuGetAudit=false
        if ($LASTEXITCODE -ne 0) { throw "Restore 失敗" }

        dotnet build .\AiCleanCode.sln --no-restore --configuration Release
        if ($LASTEXITCODE -ne 0) { throw "Build 失敗" }

        dotnet test --solution .\AiCleanCode.sln --no-build --configuration Release --no-progress
        if ($LASTEXITCODE -ne 0) { throw "Test 失敗" }

        dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
        if ($LASTEXITCODE -ne 0) { throw "Format 失敗" }

        git diff --check $commitRange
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

$statusAfter = @(git -C $resolvedWorktree status --porcelain)
if ($LASTEXITCODE -ne 0 -or $statusAfter.Count -ne 0)
{
    throw "候選驗證後 Worktree 不乾淨：$resolvedWorktree"
}

Write-Output "HOST_VALIDATION=PASS"
