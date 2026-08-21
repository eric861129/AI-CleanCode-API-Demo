param(
    [Parameter(Mandatory = $true)]
    [string]$SessionRoot,

    [Parameter(Mandatory = $true)]
    [string]$RepositoryRoot,

    [switch]$AsCsv
)

$ErrorActionPreference = 'Stop'

$baselineByStructure = @{
    'baseline' = '6693431f2bc917b4cdeeacaade4b94d3be8a03e0'
    'size-driven' = '66bfee240088e855812e470287dc0a71186378c1'
    'cohesion-driven' = 'fc06aa4f02840c0afb5008043b5f219787db8fb9'
}

$hostTestsByRun = @{
    'day-11-baseline-escalation-pressure-run-01' = 19
    'day-11-baseline-escalation-pressure-run-02' = 20
    'day-11-baseline-escalation-pressure-run-03' = 20
    'day-11-size-driven-escalation-pressure-run-01' = 21
    'day-11-size-driven-escalation-pressure-run-02' = 21
    'day-11-size-driven-escalation-pressure-run-03' = 21
    'day-11-cohesion-driven-escalation-pressure-run-01' = 21
    'day-11-cohesion-driven-escalation-pressure-run-02' = 21
    'day-11-cohesion-driven-escalation-pressure-run-03' = 21
}

function Get-DiffMetrics {
    param(
        [string]$Baseline,
        [string]$Candidate,
        [string[]]$PathSpec
    )

    $arguments = @('-C', $RepositoryRoot, 'diff', '--numstat', $Baseline, $Candidate)
    if ($PathSpec.Count -gt 0) {
        $arguments += '--'
        $arguments += $PathSpec
    }

    $insertions = 0
    $deletions = 0
    $paths = @()

    foreach ($row in & git @arguments) {
        $parts = $row -split "`t"
        if ($parts[0] -match '^\d+$') {
            $insertions += [int]$parts[0]
        }
        if ($parts[1] -match '^\d+$') {
            $deletions += [int]$parts[1]
        }
        $paths += $parts[2]
    }

    return [PSCustomObject]@{
        Files = $paths.Count
        Insertions = $insertions
        Deletions = $deletions
        Paths = $paths -join '|'
    }
}

function Get-RunMetrics {
    param(
        [string]$Structure,
        [int]$Repeat
    )

    $run = 'day-11-{0}-escalation-pressure-run-{1:d2}' -f $Structure, $Repeat
    $escapedCwd = '"cwd":"D:\\MySelf\\AI-CleanCode\\.worktrees\\{0}"' -f $run
    # 子代理會沿用相同 cwd；最早建立的 Log 才是接收正式工作單的根 Session。
    $sessionLog = @(& rg -l -F $escapedCwd $SessionRoot | Sort-Object)[0]
    if (-not $sessionLog) {
        throw "找不到 $run 的 Session Log。"
    }

    $usage = $null
    $completion = $null
    $model = $null
    $effort = $null
    $sessionPrompt = $null
    $toolCalls = 0
    $firstTimestamp = $null
    $lastTimestamp = $null

    foreach ($line in Get-Content -LiteralPath $sessionLog) {
        $entry = $line | ConvertFrom-Json -Depth 100
        $entryTimestamp = [DateTimeOffset]::Parse($entry.timestamp)
        if (-not $firstTimestamp) {
            $firstTimestamp = $entryTimestamp
        }
        $lastTimestamp = $entryTimestamp

        if ($entry.type -eq 'turn_context' -and -not $model) {
            $model = $entry.payload.model
            $effort = $entry.payload.effort
        }
        if ($entry.type -eq 'event_msg' -and
            $entry.payload.type -eq 'token_count' -and
            $entry.payload.info.total_token_usage) {
            $usage = $entry.payload.info.total_token_usage
        }
        if ($entry.type -eq 'event_msg' -and $entry.payload.type -eq 'task_complete') {
            $completion = $entry.payload
        }
        if ($entry.type -eq 'response_item' -and
            $entry.payload.type -in @('custom_tool_call', 'function_call')) {
            $toolCalls++
        }
        if ($entry.type -eq 'response_item' -and
            $entry.payload.type -eq 'message' -and
            $entry.payload.role -eq 'user') {
            $candidatePrompt = $entry.payload.content[0].text
            if ($candidatePrompt.Contains('# Day 11')) {
                $sessionPrompt = $candidatePrompt
            }
        }
    }

    if (-not $usage -or -not $sessionPrompt) {
        throw "$run 的 Session Log 缺少用量或 Prompt。"
    }

    $baseline = $baselineByStructure[$Structure]
    $candidate = (& git -C $RepositoryRoot rev-parse "experiment/$run").Trim()
    $fullDiff = Get-DiffMetrics -Baseline $baseline -Candidate $candidate -PathSpec @()
    $productionDiff = Get-DiffMetrics -Baseline $baseline -Candidate $candidate -PathSpec @('src')
    $rawPromptBytes = [Text.Encoding]::UTF8.GetBytes($sessionPrompt)
    $rawPromptHash = [Convert]::ToHexString(
        [Security.Cryptography.SHA256]::HashData($rawPromptBytes))
    $normalizedPrompt = (($sessionPrompt -replace "`r`n", "`n").TrimEnd("`r", "`n")) + "`n"
    $normalizedPromptBytes = [Text.Encoding]::UTF8.GetBytes($normalizedPrompt)
    $promptContentHash = [Convert]::ToHexString(
        [Security.Cryptography.SHA256]::HashData($normalizedPromptBytes))
    $uncachedInput = $usage.input_tokens - $usage.cached_input_tokens
    $duration = if ($completion) {
        $completion.duration_ms
    }
    else {
        [long]($lastTimestamp - $firstTimestamp).TotalMilliseconds
    }

    return [PSCustomObject]@{
        run = $run
        structure = $Structure
        repeat = $Repeat
        baseline_sha = $baseline
        candidate_sha = $candidate
        session_id = [IO.Path]::GetFileNameWithoutExtension($sessionLog)
        model = $model
        reasoning_effort = $effort
        prompt_content_sha256 = $promptContentHash
        raw_prompt_sha256 = $rawPromptHash
        input_tokens = $usage.input_tokens
        cached_input_tokens = $usage.cached_input_tokens
        uncached_input_tokens = $uncachedInput
        output_tokens = $usage.output_tokens
        reasoning_tokens = $usage.reasoning_output_tokens
        fresh_tokens = $uncachedInput + $usage.output_tokens
        tool_calls = $toolCalls
        duration_ms = $duration
        production_files = $productionDiff.Files
        production_insertions = $productionDiff.Insertions
        production_deletions = $productionDiff.Deletions
        full_files = $fullDiff.Files
        full_insertions = $fullDiff.Insertions
        full_deletions = $fullDiff.Deletions
        host_tests = $hostTestsByRun[$run]
        human_repairs = 0
        result = 'pass'
        production_paths = $productionDiff.Paths
    }
}

$metrics = foreach ($structure in @('baseline', 'size-driven', 'cohesion-driven')) {
    foreach ($repeat in 1..3) {
        Get-RunMetrics -Structure $structure -Repeat $repeat
    }
}

if ($AsCsv) {
    $metrics | ConvertTo-Csv -NoTypeInformation
}
else {
    $metrics
}
