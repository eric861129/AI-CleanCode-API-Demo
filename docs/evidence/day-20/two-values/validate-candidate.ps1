param(
    [Parameter(Mandatory = $true)]
    [string]$Worktree
)

$ErrorActionPreference = "Stop"

$resolvedWorktree = (Resolve-Path -LiteralPath $Worktree).Path
$worktreeRoot = [System.IO.Path]::GetFullPath("D:\MySelf\AI-CleanCode\.worktrees\day-20")
$resolvedWorktreePath = [System.IO.Path]::GetFullPath($resolvedWorktree)

if (-not $resolvedWorktreePath.StartsWith(
        $worktreeRoot + [System.IO.Path]::DirectorySeparatorChar,
        [System.StringComparison]::OrdinalIgnoreCase))
{
    throw "Worktree 不在 Day 20 實驗根目錄：$resolvedWorktreePath"
}

$env:Logging__EventLog__LogLevel__Default = "None"
$env:NUGET_PACKAGES = "C:\Users\erichuang\.nuget\packages"

Push-Location $resolvedWorktreePath

try
{
    dotnet restore .\AiCleanCode.sln --locked-mode
    if ($LASTEXITCODE -ne 0) { throw "Locked Restore 失敗。" }

    dotnet build .\AiCleanCode.sln --no-restore --configuration Release
    if ($LASTEXITCODE -ne 0) { throw "Release Build 失敗。" }

    dotnet test .\AiCleanCode.sln --no-build --configuration Release
    if ($LASTEXITCODE -ne 0) { throw "完整 Tests 失敗。" }

    dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
    if ($LASTEXITCODE -ne 0) { throw "Format Gate 失敗。" }

    git diff --check
    if ($LASTEXITCODE -ne 0) { throw "Diff Check 失敗。" }

    dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive
    if ($LASTEXITCODE -ne 0) { throw "Package vulnerability audit 失敗。" }

    .\scripts\run-series-baseline-smoke.ps1
    if ($LASTEXITCODE -ne 0) { throw "Smoke 失敗。" }

    git status --short
}
finally
{
    Pop-Location
}
