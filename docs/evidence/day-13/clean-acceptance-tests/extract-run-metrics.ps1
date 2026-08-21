param(
    [Parameter(Mandatory = $true)]
    [string]$RunsRoot,

    [Parameter(Mandatory = $true)]
    [string]$RepositoryRoot,

    [switch]$AsCsv
)

$ErrorActionPreference = "Stop"
$baselineCommit = "9b8c94c79a18eea24645aaee268e81783d94886f"
$toolTypes = @(
    "command_execution",
    "file_change",
    "mcp_tool_call",
    "web_search"
)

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
    Where-Object Name -match "^formal-(.+)-run-(\d{2})$" |
    Sort-Object Name)
{
    $run = $runDirectory.Name
    if ($run -notmatch "^formal-(?<strategy>.+)-run-(?<repeat>\d{2})$")
    {
        continue
    }

    $strategy = $Matches.strategy
    $repeat = [int]$Matches.repeat
    $rawPath = Join-Path $runDirectory.FullName "raw.jsonl"
    $metadataPath = Join-Path $runDirectory.FullName "run-metadata.json"
    $mutationPath = Join-Path $runDirectory.FullName "mutations\mutation-results.csv"
    $hostValidationPath = Join-Path $runDirectory.FullName "host-validation.log"
    $entries = @(Get-JsonLines -Path $rawPath)
    $completion = @($entries |
        Where-Object type -eq "turn.completed" |
        Select-Object -Last 1)[0]
    if (-not $completion) { throw "$run 尚未完成，缺少 turn.completed。" }

    $metadata = Get-Content -LiteralPath $metadataPath -Raw -Encoding UTF8 |
        ConvertFrom-Json
    $candidateTag = "day-13-$run"
    $candidate = (& git -C $RepositoryRoot rev-parse "refs/tags/$candidateTag^{}").Trim()
    $diff = Get-DiffMetrics -Baseline $baselineCommit -Candidate $candidate
    $mutationResults = @(Import-Csv -LiteralPath $mutationPath)
    $usage = $completion.usage
    $toolCalls = @($entries | Where-Object {
        $_.type -eq "item.completed" -and $_.item.type -in $toolTypes
    }).Count

    [PSCustomObject]@{
        run = $run
        strategy = $strategy
        repeat = $repeat
        model = $metadata.model
        reasoning_effort = $metadata.reasoningEffort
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
        changed_files = $diff.files
        insertions = $diff.insertions
        deletions = $diff.deletions
        m1_boundary = @($mutationResults | Where-Object mutation -eq "M1-boundary-equality")[0].result
        m2_failure = @($mutationResults | Where-Object mutation -eq "M2-escalation-failure-summary")[0].result
        m3_rerun = @($mutationResults | Where-Object mutation -eq "M3-overdue-rerun-route")[0].result
        mutations_killed = @($mutationResults | Where-Object result -eq "KILLED").Count
        host_validation = if ((Get-Content -LiteralPath $hostValidationPath -Raw) -match "HOST_VALIDATION=PASS") {
            "PASS"
        } else {
            "FAIL"
        }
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
