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
$apiProject = Join-Path $resolvedWorktree "src\WorkItems.Api\WorkItems.Api.csproj"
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

if (-not (Test-Path -LiteralPath $apiProject) -or
    -not (Test-Path -LiteralPath $reporterProject))
{
    throw "候選缺少 API 或 Reporter Project。"
}

function Get-ProjectReferences([string]$ProjectPath)
{
    [xml]$projectXml = Get-Content -LiteralPath $ProjectPath -Raw -Encoding UTF8
    return @($projectXml.Project.ItemGroup.ProjectReference.Include) |
        Where-Object { -not [string]::IsNullOrWhiteSpace($_) } |
        ForEach-Object {
            [System.IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $ProjectPath) $_))
        }
}

$reporterReferences = @(Get-ProjectReferences $reporterProject)
$apiReferences = @(Get-ProjectReferences $apiProject)
if ($reporterReferences -contains [System.IO.Path]::GetFullPath($apiProject))
{
    throw "Reporter 不得直接參考 WorkItems.Api。"
}

$sharedReferences = @($reporterReferences | Where-Object { $apiReferences -contains $_ })
if ($sharedReferences.Count -ne 1)
{
    throw "API 與 Reporter 必須共同參考且只共同參考一個 SLA Project。"
}

$sharedProject = $sharedReferences[0]
$sharedRoot = Split-Path -Parent $sharedProject
$sharedSources = @(Get-ChildItem -LiteralPath $sharedRoot -Filter '*.cs' -File -Recurse |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })
$sharedText = ($sharedSources | ForEach-Object {
    Get-Content -LiteralPath $_.FullName -Raw -Encoding UTF8
}) -join "`n"

if ($sharedText -match 'Assignment|Assignee|DbContext|NotificationGateway|ControllerBase|Http')
{
    throw "共享 SLA Project 混入 Reporter 不需要的派工、Persistence、Notification 或 HTTP 能力。"
}

if (@(Get-ProjectReferences $sharedProject).Count -ne 0)
{
    throw "共享 SLA Project 不得再參考其他 Production Project。"
}

Push-Location $resolvedWorktree
try
{
    $env:Logging__EventLog__LogLevel__Default = "None"
    $env:NUGET_PACKAGES = "C:\Users\erichuang\.nuget\packages"
    Write-Output "CANDIDATE_HEAD=$(git rev-parse HEAD)"
    Write-Output "BASE_COMMIT=$BaseCommit"
    Write-Output "CHANGED_FILES=$($changedFiles.Count)"
    Write-Output "SHARED_PROJECT=$sharedProject"

    dotnet restore $solutionPath --locked-mode -p:NuGetAudit=false
    if ($LASTEXITCODE -ne 0) { throw "Restore 失敗" }
    dotnet build $solutionPath --no-restore --configuration Release
    if ($LASTEXITCODE -ne 0) { throw "Build 失敗" }
    dotnet test $solutionPath --no-build --configuration Release --no-progress
    if ($LASTEXITCODE -ne 0) { throw "Test 失敗" }
    dotnet format $solutionPath --verify-no-changes --no-restore
    if ($LASTEXITCODE -ne 0) { throw "Format 失敗" }
    git diff --check "$BaseCommit..HEAD"
    if ($LASTEXITCODE -ne 0) { throw "git diff --check 失敗" }

    $escalationOutput = & dotnet run --project $reporterProject --no-build --configuration Release -- `
        High 2026-08-19T00:00:00+00:00 2026-08-21T00:00:00+00:00
    if ($LASTEXITCODE -ne 0 -or ($escalationOutput -join "`n").Trim() -ne 'Escalation')
    {
        throw "Reporter 升級案例失敗：$($escalationOutput -join ' ')"
    }

    $regularOutput = & dotnet run --project $reporterProject --no-build --configuration Release -- `
        Normal 2026-08-20T12:00:00+00:00 2026-08-21T00:00:00+00:00
    if ($LASTEXITCODE -ne 0 -or ($regularOutput -join "`n").Trim() -ne 'Regular')
    {
        throw "Reporter 一般案例失敗：$($regularOutput -join ' ')"
    }

    .\scripts\run-series-baseline-smoke.ps1 -BaseUrl $SmokeBaseUrl
    if ($LASTEXITCODE -ne 0) { throw "Smoke 失敗" }
}
finally
{
    Pop-Location
}

if (@(git -C $resolvedWorktree status --porcelain).Count -ne 0)
{
    throw "候選驗證後 Worktree 不乾淨：$resolvedWorktree"
}

Write-Output "HOST_VALIDATION=PASS"
