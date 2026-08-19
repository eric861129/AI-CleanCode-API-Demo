param(
    [Parameter(Mandatory = $true)]
    [string]$SessionRoot,

    [Parameter(Mandatory = $true)]
    [string]$RepositoryRoot,

    [switch]$AsCsv
)

$ErrorActionPreference = 'Stop'

$baselineByStructure = @{
    'vague-oo' = 'ee3b2322a183de0e4e077a5d7142b9b90ccd26e1'
    'full-separation' = '8f012b80d895ded2d0062e19f4f42a5faad42bd3'
    'role-boundary' = '6693431f2bc917b4cdeeacaade4b94d3be8a03e0'
}

$hostTestsByRun = @{
    'day-10-vague-oo-type-pressure-run-01' = 16
    'day-10-vague-oo-type-pressure-run-02' = 17
    'day-10-vague-oo-type-pressure-run-03' = 18
    'day-10-full-separation-type-pressure-run-01' = 17
    'day-10-full-separation-type-pressure-run-02' = 16
    'day-10-full-separation-type-pressure-run-03' = 19
    'day-10-role-boundary-type-pressure-run-01' = 24
    'day-10-role-boundary-type-pressure-run-02' = 19
    'day-10-role-boundary-type-pressure-run-03' = 17
    'day-10-vague-oo-operation-pressure-run-01' = 13
    'day-10-vague-oo-operation-pressure-run-02' = 16
    'day-10-vague-oo-operation-pressure-run-03' = 14
    'day-10-full-separation-operation-pressure-run-01' = 16
    'day-10-full-separation-operation-pressure-run-02' = 16
    'day-10-full-separation-operation-pressure-run-03' = 15
    'day-10-role-boundary-operation-pressure-run-01' = 16
    'day-10-role-boundary-operation-pressure-run-02' = 16
    'day-10-role-boundary-operation-pressure-run-03' = 15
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
        [string]$Pressure,
        [int]$Repeat
    )

    $run = 'day-10-{0}-{1}-pressure-run-{2:d2}' -f $Structure, $Pressure, $Repeat
    $escapedCwd = '"cwd":"D:\\MySelf\\AI-CleanCode\\.worktrees\\{0}"' -f $run
    $sessionLog = @(& rg -l -F $escapedCwd $SessionRoot | Sort-Object)[-1]
    if (-not $sessionLog) {
        throw "找不到 $run 的 Session Log。"
    }

    $usage = $null
    $completion = $null
    $model = $null
    $effort = $null
    $sessionPrompt = $null
    $toolCalls = 0

    foreach ($line in Get-Content -LiteralPath $sessionLog) {
        $entry = $line | ConvertFrom-Json -Depth 100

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
            if ($candidatePrompt.Contains('# Day 10')) {
                $sessionPrompt = $candidatePrompt
            }
        }
    }

    if (-not $usage -or -not $completion -or -not $sessionPrompt) {
        throw "$run 的 Session Log 缺少完成用量、完成事件或 Prompt。"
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

    return [PSCustomObject]@{
        run = $run
        structure = $Structure
        pressure = $Pressure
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
        duration_ms = $completion.duration_ms
        time_to_first_token_ms = $completion.time_to_first_token_ms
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

$metrics = foreach ($structure in @('vague-oo', 'full-separation', 'role-boundary')) {
    foreach ($pressure in @('type', 'operation')) {
        foreach ($repeat in 1..3) {
            Get-RunMetrics -Structure $structure -Pressure $pressure -Repeat $repeat
        }
    }
}

if ($AsCsv) {
    $metrics | ConvertTo-Csv -NoTypeInformation
}
else {
    $metrics
}
