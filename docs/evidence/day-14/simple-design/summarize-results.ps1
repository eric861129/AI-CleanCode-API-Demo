param(
    [string]$Repository = "D:\MySelf\AI-CleanCode\AI-CleanCode-API-Demo"
)

$ErrorActionPreference = "Stop"
$evidenceRoot = Join-Path $Repository "docs\evidence\day-14\simple-design"
$runsRoot = Join-Path $evidenceRoot "runs"
$outputPath = Join-Path $evidenceRoot "experiment-results.json"
$baselineCommit = "eb95ef658d5ae5081c1be6e667f7d4e7a8399440"
$pressureBases = @{
    "minimal-structure" = "4eed04a890618ec0e51c51200bd85dc09fa6d937"
    "intention-revealing-rule" = "4925da9c6960677451980340e7250592f3a3c569"
    "pattern-ready" = "022f310faf9e838bf1e04ed25095b4ddcc2677fd"
}

$runDirectories = Get-ChildItem -LiteralPath $runsRoot -Directory |
    Where-Object { $_.Name -match '^(formal|pressure)-(.+)-run-(\d{2})$' } |
    Sort-Object Name

$results = foreach ($runDirectory in $runDirectories)
{
    if ($runDirectory.Name -notmatch '^(formal|pressure)-(.+)-run-(\d{2})$')
    {
        continue
    }

    $phase = $Matches[1]
    $strategy = $Matches[2]
    $run = $Matches[3]
    $tag = "day-14-$phase-$strategy-run-$run"
    $head = (git -C $Repository rev-list -n 1 $tag).Trim()
    if ([string]::IsNullOrWhiteSpace($head))
    {
        throw "找不到 Tag：$tag"
    }

    $baseCommit = if ($phase -eq "formal")
    {
        $baselineCommit
    }
    else
    {
        $pressureBases[$strategy]
    }

    $numStat = @(git -C $Repository diff --numstat "$baseCommit..$head")
    $insertions = 0
    $deletions = 0
    $changedFiles = @()
    foreach ($line in $numStat)
    {
        $parts = $line -split "`t", 3
        if ($parts.Count -ne 3)
        {
            continue
        }

        if ($parts[0] -match '^\d+$')
        {
            $insertions += [int]$parts[0]
        }

        if ($parts[1] -match '^\d+$')
        {
            $deletions += [int]$parts[1]
        }

        $changedFiles += $parts[2]
    }

    $rawPath = Join-Path $runDirectory.FullName "raw.jsonl"
    $metadataPath = Join-Path $runDirectory.FullName "run-metadata.json"
    $metadata = Get-Content -LiteralPath $metadataPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $events = foreach ($line in Get-Content -LiteralPath $rawPath -Encoding UTF8)
    {
        try
        {
            $line | ConvertFrom-Json -Depth 100
        }
        catch
        {
            continue
        }
    }

    $turnCompleted = @($events | Where-Object { $_.type -eq "turn.completed" })[-1]
    if ($null -eq $turnCompleted)
    {
        throw "找不到 turn.completed：$($runDirectory.Name)"
    }

    $toolItemTypes = @(
        "command_execution",
        "file_change",
        "mcp_tool_call",
        "web_search"
    )
    $toolCalls = @(
        $events |
            Where-Object {
                $_.type -eq "item.completed" -and
                $toolItemTypes -contains $_.item.type
            } |
            ForEach-Object { $_.item.id } |
            Sort-Object -Unique
    ).Count

    $inputTokens = [long]$turnCompleted.usage.input_tokens
    $cachedInputTokens = [long]$turnCompleted.usage.cached_input_tokens

    [ordered]@{
        phase = $phase
        strategy = $strategy
        run = $run
        tag = $tag
        baseCommit = $baseCommit
        headCommit = $head
        changedFiles = $changedFiles
        changedFileCount = $changedFiles.Count
        insertions = $insertions
        deletions = $deletions
        inputTokens = $inputTokens
        cachedInputTokens = $cachedInputTokens
        freshInputTokens = $inputTokens - $cachedInputTokens
        outputTokens = [long]$turnCompleted.usage.output_tokens
        reasoningOutputTokens = [long]$turnCompleted.usage.reasoning_output_tokens
        toolCalls = $toolCalls
        durationSeconds = [double]$metadata.durationSeconds
        hostValidation = $(
            $hostValidationPath = Join-Path $runDirectory.FullName "host-validation.log"
            if (-not (Test-Path -LiteralPath $hostValidationPath))
            {
                "MISSING"
            }
            elseif ((Get-Content -LiteralPath $hostValidationPath -Raw -Encoding UTF8) -match 'HOST_VALIDATION=PASS')
            {
                "PASS"
            }
            else
            {
                "FAIL"
            }
        )
    }
}

$results | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $outputPath -Encoding UTF8
Write-Output "RESULTS=$outputPath"
Write-Output "RUNS=$($results.Count)"
