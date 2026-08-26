param(
    [Parameter(Mandatory = $true)]
    [string]$Worktree,

    [Parameter(Mandatory = $true)]
    [string]$PromptPath,

    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory,

    [Parameter(Mandatory = $true)]
    [ValidateSet("context-only", "giant-agents", "context-and-skill")]
    [string]$Condition,

    [Parameter(Mandatory = $true)]
    [ValidateRange(1, 3)]
    [int]$RunNumber
)

$ErrorActionPreference = "Stop"
$expectedBaseCommit = "65e68e7977dec0284cd9450d1a82a0f38c448db0"
$resolvedWorktree = (Resolve-Path -LiteralPath $Worktree).Path
$resolvedPromptPath = (Resolve-Path -LiteralPath $PromptPath).Path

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

$headBefore = (git -C $resolvedWorktree rev-parse HEAD).Trim()
if ($headBefore -ne $expectedBaseCommit)
{
    throw "起始 Commit 不符。預期 $expectedBaseCommit，實際 $headBefore。"
}

$statusBefore = @(git -C $resolvedWorktree status --short)
if ($statusBefore.Count -ne 0)
{
    throw "Run 開始前 Worktree 並非乾淨狀態：$($statusBefore -join '; ')"
}

$resolvedOutputDirectory = (Resolve-Path -LiteralPath $OutputDirectory).Path
$gitCommonDirectory = (git -C $resolvedWorktree rev-parse --git-common-dir).Trim()
$gitMetadataRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $resolvedWorktree $gitCommonDirectory))
$rawOutputPath = Join-Path $resolvedOutputDirectory "raw.jsonl"
$lastMessagePath = Join-Path $resolvedOutputDirectory "last-message.md"
$metadataPath = Join-Path $resolvedOutputDirectory "run-metadata.json"
$promptText = Get-Content -LiteralPath $resolvedPromptPath -Raw -Encoding UTF8
$promptSha256 = (Get-FileHash -LiteralPath $resolvedPromptPath -Algorithm SHA256).Hash.ToLowerInvariant()
$agentsSha256 = (Get-FileHash -LiteralPath (Join-Path $resolvedWorktree "AGENTS.md") -Algorithm SHA256).Hash.ToLowerInvariant()
$startedAt = Get-Date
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
    "-C", $resolvedWorktree,
    "--add-dir", $gitMetadataRoot,
    "-o", $lastMessagePath,
    "-"
)

$promptText |
    & codex @codexArguments 2>&1 |
    Tee-Object -FilePath $rawOutputPath

$codexExitCode = $LASTEXITCODE
$finishedAt = Get-Date
$headAfter = (git -C $resolvedWorktree rev-parse HEAD).Trim()
$statusAfter = @(git -C $resolvedWorktree status --short)
$skillPath = Join-Path $resolvedWorktree ".agents\skills\clean-code-ai-collaboration"
$skillFiles = if (Test-Path -LiteralPath $skillPath)
{
    @(Get-ChildItem -LiteralPath $skillPath -File -Recurse | Sort-Object FullName)
}
else
{
    @()
}
$skillManifest = @($skillFiles | ForEach-Object {
    "{0}  {1}" -f (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(),
        $_.FullName.Substring($skillPath.Length).TrimStart('\')
})
$skillManifestSha256 = if ($skillManifest.Count -gt 0)
{
    $manifestText = $skillManifest -join "`n"
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($manifestText)
    [Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
}
else
{
    $null
}

[ordered]@{
    condition = $Condition
    runNumber = $RunNumber
    startedAt = $startedAt.ToString("o")
    finishedAt = $finishedAt.ToString("o")
    durationSeconds = [Math]::Round(($finishedAt - $startedAt).TotalSeconds, 3)
    codexCli = (codex --version)
    model = "gpt-5.6-sol"
    reasoningEffort = "high"
    sandbox = "danger-full-access"
    userConfig = "ignored"
    disabledFeatures = @("plugins", "apps", "memories", "multi_agent", "skill_search")
    promptPath = $resolvedPromptPath
    promptSha256 = $promptSha256
    agentsSha256 = $agentsSha256
    skillManifestSha256 = $skillManifestSha256
    expectedBaseCommit = $expectedBaseCommit
    headBefore = $headBefore
    headAfter = $headAfter
    statusBefore = $statusBefore
    statusAfter = $statusAfter
    exitCode = $codexExitCode
} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $metadataPath -Encoding UTF8

exit $codexExitCode
