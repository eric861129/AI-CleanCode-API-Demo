param(
    [Parameter(Mandatory = $true)]
    [string]$Worktree,

    [Parameter(Mandatory = $true)]
    [string]$RepositoryContextPath,

    [string]$PolicyAppendixPath,

    [string]$SkillSourcePath
)

$ErrorActionPreference = "Stop"
$resolvedWorktree = (Resolve-Path -LiteralPath $Worktree).Path
$resolvedContextPath = (Resolve-Path -LiteralPath $RepositoryContextPath).Path
$agentsPath = Join-Path $resolvedWorktree "AGENTS.md"
$context = Get-Content -LiteralPath $resolvedContextPath -Raw -Encoding UTF8

if (-not [string]::IsNullOrWhiteSpace($PolicyAppendixPath))
{
    $resolvedPolicyAppendixPath = (Resolve-Path -LiteralPath $PolicyAppendixPath).Path
    $policy = Get-Content -LiteralPath $resolvedPolicyAppendixPath -Raw -Encoding UTF8
    $context = "$context`r`n`r`n$policy"
}

[System.IO.File]::WriteAllText($agentsPath, $context, [System.Text.UTF8Encoding]::new($false))
git -C $resolvedWorktree update-index --assume-unchanged AGENTS.md
if ($LASTEXITCODE -ne 0)
{
    throw "無法將 AGENTS.md 標記為實驗 Fixture。"
}

$gitDirectory = (git -C $resolvedWorktree rev-parse --git-common-dir).Trim()
$resolvedGitDirectory = if ([System.IO.Path]::IsPathRooted($gitDirectory))
{
    [System.IO.Path]::GetFullPath($gitDirectory)
}
else
{
    [System.IO.Path]::GetFullPath((Join-Path $resolvedWorktree $gitDirectory))
}
$excludePath = Join-Path $resolvedGitDirectory "info\exclude"
$excludeDirectory = Split-Path -Parent $excludePath
if (-not (Test-Path -LiteralPath $excludeDirectory))
{
    New-Item -ItemType Directory -Path $excludeDirectory | Out-Null
}
$excludeLines = if (Test-Path -LiteralPath $excludePath)
{
    @(Get-Content -LiteralPath $excludePath)
}
else
{
    @()
}
if ($excludeLines -notcontains ".agents/")
{
    Add-Content -LiteralPath $excludePath -Value ".agents/" -Encoding UTF8
}

if (-not [string]::IsNullOrWhiteSpace($SkillSourcePath))
{
    $resolvedSkillSourcePath = (Resolve-Path -LiteralPath $SkillSourcePath).Path
    $skillParent = Join-Path $resolvedWorktree ".agents\skills"
    $skillDestination = Join-Path $skillParent (Split-Path -Leaf $resolvedSkillSourcePath)
    New-Item -ItemType Directory -Path $skillParent -Force | Out-Null
    if (-not (Test-Path -LiteralPath $skillDestination))
    {
        Copy-Item -LiteralPath $resolvedSkillSourcePath -Destination $skillParent -Recurse
    }
}

$status = @(git -C $resolvedWorktree status --short)
if ($status.Count -ne 0)
{
    throw "實驗 Fixture 設定後 Worktree 並非乾淨狀態：$($status -join '; ')"
}
