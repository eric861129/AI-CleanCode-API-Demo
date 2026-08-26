param(
    [Parameter(Mandatory = $true)]
    [string]$Worktree,

    [Parameter(Mandatory = $true)]
    [string]$PromptPath,

    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory
)

$ErrorActionPreference = "Stop"

$resolvedWorktree = (Resolve-Path -LiteralPath $Worktree).Path
$resolvedPromptPath = (Resolve-Path -LiteralPath $PromptPath).Path
$resolvedWorktreePath = [System.IO.Path]::GetFullPath($resolvedWorktree)
$day26Root = Split-Path -Parent $resolvedWorktreePath

if (-not $resolvedWorktreePath.StartsWith(
        $day26Root + [System.IO.Path]::DirectorySeparatorChar,
        [System.StringComparison]::OrdinalIgnoreCase))
{
    throw "Worktree 不在 Day 26 實驗根目錄：$resolvedWorktreePath"
}

if (Test-Path -LiteralPath $OutputDirectory)
{
    $existingFiles = @(Get-ChildItem -LiteralPath $OutputDirectory -File -ErrorAction SilentlyContinue)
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
$cleanReplayPath = Join-Path $day26Root "clean-replay"
$gitCommonDirectory = (git -C $resolvedWorktreePath rev-parse --git-common-dir).Trim()
if ($LASTEXITCODE -ne 0)
{
    throw "無法解析 Git 共用 Metadata 目錄。"
}

$gitMetadataRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $resolvedWorktreePath $gitCommonDirectory))
$rawOutputPath = Join-Path $resolvedOutputDirectory "raw.jsonl"
$lastMessagePath = Join-Path $resolvedOutputDirectory "last-message.md"
$metadataPath = Join-Path $resolvedOutputDirectory "run-metadata.json"
$promptText = Get-Content -LiteralPath $resolvedPromptPath -Raw -Encoding UTF8
$startedAt = Get-Date
$headBefore = (git -C $resolvedWorktreePath rev-parse HEAD).Trim()
$statusBefore = @(git -C $resolvedWorktreePath status --short)
$promptSha256 = (Get-FileHash -LiteralPath $resolvedPromptPath -Algorithm SHA256).Hash.ToLowerInvariant()
$env:Logging__EventLog__LogLevel__Default = "None"
$codexArguments = @(
    "exec",
    "--ephemeral",
    "--ignore-user-config",
    "--disable", "plugins",
    "--disable", "apps",
    "--disable", "memories",
    "--disable", "multi_agent",
    "--disable", "skill_search",
    "--json",
    "--color", "never",
    "-m", "gpt-5.6-sol",
    "-c", 'model_reasoning_effort="high"',
    "-s", "danger-full-access",
    "-C", $resolvedWorktreePath,
    "--add-dir", $gitMetadataRoot,
    "--add-dir", $cleanReplayPath,
    "-o", $lastMessagePath,
    "-"
)

$promptText |
    & codex @codexArguments 2>&1 |
    Tee-Object -FilePath $rawOutputPath

$codexExitCode = $LASTEXITCODE
$finishedAt = Get-Date
$headAfter = (git -C $resolvedWorktreePath rev-parse HEAD).Trim()
$statusAfter = @(git -C $resolvedWorktreePath status --short)

[ordered]@{
    startedAt = $startedAt.ToString("o")
    finishedAt = $finishedAt.ToString("o")
    durationSeconds = [Math]::Round(($finishedAt - $startedAt).TotalSeconds, 3)
    codexCli = (codex --version)
    model = "gpt-5.6-sol"
    reasoningEffort = "high"
    sandbox = "danger-full-access"
    userConfig = "ignored"
    disabledFeatures = @("plugins", "apps", "memories", "multi_agent", "skill_search")
    worktree = $resolvedWorktreePath
    promptPath = $resolvedPromptPath
    promptSha256 = $promptSha256
    headBefore = $headBefore
    headAfter = $headAfter
    statusBefore = $statusBefore
    statusAfter = $statusAfter
    exitCode = $codexExitCode
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $metadataPath -Encoding UTF8

exit $codexExitCode
