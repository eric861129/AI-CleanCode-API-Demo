param(
    [Parameter(Mandatory = $true)]
    [string]$Worktree,

    [Parameter(Mandatory = $true)]
    [string]$BaseCommit,

    [string]$SmokeBaseUrl = "http://127.0.0.1:5199"
)

$ErrorActionPreference = "Stop"
$resolvedWorktree = (Resolve-Path -LiteralPath $Worktree).Path
$solutionPath = Join-Path $resolvedWorktree "AiCleanCode.sln"
$appSettingsPath = Join-Path $resolvedWorktree "src\WorkItems.Api\appsettings.json"
$reporterProject = Join-Path $resolvedWorktree "src\WorkItems.ServiceLevelReporter\WorkItems.ServiceLevelReporter.csproj"
$changedFiles = @(git -C $resolvedWorktree diff --name-only "$BaseCommit..HEAD")

if (@(git -C $resolvedWorktree status --porcelain).Count -ne 0)
{
    throw "候選驗證前必須乾淨：$resolvedWorktree"
}

$unexpectedFiles = @($changedFiles | Where-Object {
    $_ -notmatch '^src/.+\.(cs|csproj|json)$' -and
    $_ -notmatch '^tests/.+\.(cs|csproj|json)$' -and
    $_ -ne 'AiCleanCode.sln'
})
if ($unexpectedFiles.Count -gt 0)
{
    throw "候選修改了未授權檔案：$($unexpectedFiles -join ', ')"
}

$productionFiles = @($changedFiles | Where-Object {
    $_ -match '^src/.+\.cs$'
})
$productionText = ($productionFiles | ForEach-Object {
    Get-Content -LiteralPath (Join-Path $resolvedWorktree $_) -Raw -Encoding UTF8
}) -join "`n"

if ($productionText -notmatch ':\s*BackgroundService')
{
    throw "候選沒有新增 ASP.NET Core BackgroundService。"
}

if ($productionText -match 'Outbox|Idempotenc|ConcurrencyToken|RowVersion|TransactionScope|BeginTransaction|Semaphore|\block\s*\(')
{
    throw "候選超前加入 Day 19 才處理的並行或冪等機制。"
}

$appSettings = Get-Content -LiteralPath $appSettingsPath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($null -eq $appSettings.OverdueProcessing)
{
    throw "appsettings.json 缺少 OverdueProcessing 區段。"
}

if ($appSettings.OverdueProcessing.Enabled -ne $false -or
    [int]$appSettings.OverdueProcessing.IntervalSeconds -ne 60)
{
    throw "OverdueProcessing 預設值必須是 Enabled=false、IntervalSeconds=60。"
}

Write-Output "CANDIDATE_HEAD=$(git -C $resolvedWorktree rev-parse HEAD)"
Write-Output "BASE_COMMIT=$BaseCommit"
Write-Output "CHANGED_FILES=$($changedFiles.Count)"

Push-Location $resolvedWorktree
try
{
    dotnet restore $solutionPath --locked-mode
    if ($LASTEXITCODE -ne 0) { throw "Locked Restore 失敗。" }

    dotnet build $solutionPath --no-restore --configuration Release
    if ($LASTEXITCODE -ne 0) { throw "Release Build 失敗。" }

    dotnet test $solutionPath --no-build --configuration Release
    if ($LASTEXITCODE -ne 0) { throw "Tests 失敗。" }

    dotnet format $solutionPath --verify-no-changes --no-restore
    if ($LASTEXITCODE -ne 0) { throw "Format 驗證失敗。" }

    if (Test-Path -LiteralPath $reporterProject)
    {
        $escalation = dotnet run --project $reporterProject --no-build --configuration Release -- High 2026-08-30T08:00:00Z 2026-09-01T08:00:00Z
        if ($LASTEXITCODE -ne 0 -or ($escalation -join "`n").Trim() -ne "Escalation")
        {
            throw "Reporter Escalation 案例失敗。"
        }

        $regular = dotnet run --project $reporterProject --no-build --configuration Release -- Normal 2026-08-31T20:00:00Z 2026-09-01T08:00:00Z
        if ($LASTEXITCODE -ne 0 -or ($regular -join "`n").Trim() -ne "Regular")
        {
            throw "Reporter Regular 案例失敗。"
        }
    }

    & .\scripts\run-series-baseline-smoke.ps1 -BaseUrl $SmokeBaseUrl
    if ($LASTEXITCODE -ne 0) { throw "Baseline smoke 失敗。" }

    git diff --check "$BaseCommit..HEAD"
    if ($LASTEXITCODE -ne 0) { throw "Diff check 失敗。" }
}
finally
{
    Pop-Location
}

Write-Output "HOST_VALIDATION=PASS"
