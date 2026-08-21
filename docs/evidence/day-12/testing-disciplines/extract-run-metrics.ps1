param(
    [Parameter(Mandatory = $true)]
    [string]$RunsRoot,

    [Parameter(Mandatory = $true)]
    [string]$RepositoryRoot,

    [switch]$AsCsv
)

$ErrorActionPreference = "Stop"
$baselineCommit = "fc06aa4f02840c0afb5008043b5f219787db8fb9"
$toolTypes = @(
    "command_execution",
    "file_change",
    "mcp_tool_call",
    "web_search"
)
$knownRevertCounts = @{
    "tcr-run-03" = 2
}

function Get-JsonLines {
    param([string]$Path)

    foreach ($line in Get-Content -LiteralPath $Path -Encoding UTF8)
    {
        try
        {
            $line | ConvertFrom-Json -Depth 100 -ErrorAction Stop
        }
        catch
        {
            continue
        }
    }
}

function Get-DiffMetrics {
    param(
        [string]$Baseline,
        [string]$Candidate
    )

    $insertions = 0
    $deletions = 0
    $files = 0

    foreach ($line in & git -C $RepositoryRoot diff --numstat $Baseline $Candidate)
    {
        $parts = $line -split "`t"
        if ($parts.Count -lt 3) { continue }
        if ($parts[0] -match "^\d+$") { $insertions += [int]$parts[0] }
        if ($parts[1] -match "^\d+$") { $deletions += [int]$parts[1] }
        $files++
    }

    [PSCustomObject]@{
        files = $files
        insertions = $insertions
        deletions = $deletions
    }
}

$metrics = foreach ($runDirectory in Get-ChildItem -LiteralPath $RunsRoot -Directory |
    Where-Object Name -match "^(direct|tdd|tcr)-run-\d{2}$" |
    Sort-Object Name)
{
    $run = $runDirectory.Name
    $strategy = $run.Split("-")[0]
    $repeat = [int]$run.Split("-")[-1]
    $rawPath = Join-Path $runDirectory.FullName "raw.jsonl"
    $metadataPath = Join-Path $runDirectory.FullName "run-metadata.json"
    $entries = @(Get-JsonLines -Path $rawPath)
    $completion = @($entries |
        Where-Object type -eq "turn.completed" |
        Select-Object -Last 1)[0]
    if (-not $completion) { throw "$run 尚未完成，缺少 turn.completed。" }

    $metadata = Get-Content -LiteralPath $metadataPath -Raw -Encoding UTF8 |
        ConvertFrom-Json
    $branch = "day-12-$run"
    $candidate = (& git -C $RepositoryRoot rev-parse "refs/heads/$branch").Trim()
    $range = "$baselineCommit..$candidate"
    $diff = Get-DiffMetrics -Baseline $baselineCommit -Candidate $candidate
    $commitCount = [int](& git -C $RepositoryRoot rev-list --count $range)
    $commitTotals = @()
    foreach ($commit in & git -C $RepositoryRoot rev-list --reverse $range)
    {
        $commitInsertions = 0
        $commitDeletions = 0
        foreach ($line in & git -C $RepositoryRoot show --numstat --format= $commit)
        {
            $parts = $line -split "`t"
            if ($parts.Count -lt 3) { continue }
            if ($parts[0] -match "^\d+$") { $commitInsertions += [int]$parts[0] }
            if ($parts[1] -match "^\d+$") { $commitDeletions += [int]$parts[1] }
        }
        $commitTotals += $commitInsertions + $commitDeletions
    }

    $usage = $completion.usage
    $toolCalls = @($entries | Where-Object {
        $_.type -eq "item.completed" -and $_.item.type -in $toolTypes
    }).Count
    $redConfirmed = @($entries | Where-Object {
        $_.type -eq "item.completed" -and
        $_.item.type -eq "agent_message" -and
        $_.item.text -match "Red 已成立"
    }).Count -gt 0
    $revertMentions = @($entries | Where-Object {
        $_.type -eq "item.completed" -and
        $_.item.type -eq "agent_message" -and
        $_.item.text -match "Revert 已完成|已還原"
    }).Count
    if ($knownRevertCounts.ContainsKey($run))
    {
        $revertMentions = $knownRevertCounts[$run]
    }

    [PSCustomObject]@{
        run = $run
        strategy = $strategy
        repeat = $repeat
        sandbox = $metadata.sandbox
        baseline_sha = $baselineCommit
        candidate_sha = $candidate
        input_tokens = [long]$usage.input_tokens
        cached_input_tokens = [long]$usage.cached_input_tokens
        fresh_input_tokens = [long]$usage.input_tokens - [long]$usage.cached_input_tokens
        output_tokens = [long]$usage.output_tokens
        reasoning_tokens = [long]$usage.reasoning_output_tokens
        tool_calls = $toolCalls
        duration_seconds = [double]$metadata.durationSeconds
        commit_count = $commitCount
        largest_commit_lines = if ($commitTotals.Count -gt 0) {
            ($commitTotals | Measure-Object -Maximum).Maximum
        } else { 0 }
        changed_files = $diff.files
        insertions = $diff.insertions
        deletions = $diff.deletions
        red_confirmed = $redConfirmed
        revert_count = $revertMentions
    }
}

if ($AsCsv)
{
    $metrics | ConvertTo-Csv -NoTypeInformation
}
else
{
    $metrics
}
