param(
    [Parameter(Mandatory = $true)]
    [string]$Worktree,

    [Parameter(Mandatory = $true)]
    [string]$PromptPath,

    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory,

    [ValidateSet("workspace-write", "danger-full-access")]
    [string]$Sandbox = "workspace-write"
)

$ErrorActionPreference = "Stop"

$resolvedWorktree = (Resolve-Path -LiteralPath $Worktree).Path
$resolvedPromptPath = (Resolve-Path -LiteralPath $PromptPath).Path
$worktreeRoot = [System.IO.Path]::GetFullPath("D:\MySelf\AI-CleanCode\.worktrees")
$resolvedWorktreePath = [System.IO.Path]::GetFullPath($resolvedWorktree)

if (-not $resolvedWorktreePath.StartsWith(
        $worktreeRoot + [System.IO.Path]::DirectorySeparatorChar,
        [System.StringComparison]::OrdinalIgnoreCase))
{
    throw "Worktree 不在核准的實驗根目錄：$resolvedWorktreePath"
}

if (Test-Path -LiteralPath $OutputDirectory)
{
    $existingFiles = Get-ChildItem -LiteralPath $OutputDirectory -File -ErrorAction SilentlyContinue
    if ($existingFiles.Count -gt 0)
    {
        throw "輸出目錄已有檔案，拒絕覆寫：$OutputDirectory"
    }
}
else
{
    New-Item -ItemType Directory -Path $OutputDirectory | Out-Null
}

$resolvedOutputDirectory = (Resolve-Path -LiteralPath $OutputDirectory).Path
$gitMetadataRoot = "D:\MySelf\AI-CleanCode\AI-CleanCode-API-Demo\.git"
$rawOutputPath = Join-Path $resolvedOutputDirectory "raw.jsonl"
$lastMessagePath = Join-Path $resolvedOutputDirectory "last-message.md"
$metadataPath = Join-Path $resolvedOutputDirectory "run-metadata.json"
$promptText = Get-Content -LiteralPath $resolvedPromptPath -Raw -Encoding UTF8
$startedAt = Get-Date

$headBefore = git -C $resolvedWorktreePath rev-parse HEAD
if ($LASTEXITCODE -ne 0)
{
    throw "無法讀取 Worktree HEAD：$resolvedWorktreePath"
}

$promptSha256 = (Get-FileHash -LiteralPath $resolvedPromptPath -Algorithm SHA256).Hash.ToLowerInvariant()

$codexArguments = @(
    "exec",
    "--json",
    "--color", "never",
    "-m", "gpt-5.6-sol",
    "-c", 'model_reasoning_effort="high"',
    "-s", $Sandbox,
    "-C", $resolvedWorktreePath,
    "-o", $lastMessagePath
)

if ($Sandbox -eq "workspace-write")
{
    $codexArguments += @("--add-dir", $gitMetadataRoot)
}

$codexArguments += "-"

$promptText |
    & codex @codexArguments 2>&1 |
    Tee-Object -FilePath $rawOutputPath

$codexExitCode = $LASTEXITCODE
$finishedAt = Get-Date
$headAfter = git -C $resolvedWorktreePath rev-parse HEAD

[ordered]@{
    startedAt = $startedAt.ToString("o")
    finishedAt = $finishedAt.ToString("o")
    durationSeconds = [Math]::Round(($finishedAt - $startedAt).TotalSeconds, 3)
    codexCli = (codex --version)
    model = "gpt-5.6-sol"
    reasoningEffort = "high"
    sandbox = $Sandbox
    worktree = $resolvedWorktreePath
    promptPath = $resolvedPromptPath
    promptSha256 = $promptSha256
    headBefore = $headBefore
    headAfter = $headAfter
    exitCode = $codexExitCode
} | ConvertTo-Json | Set-Content -LiteralPath $metadataPath -Encoding UTF8

exit $codexExitCode
