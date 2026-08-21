param(
    [string]$Repository = "D:\MySelf\AI-CleanCode\AI-CleanCode-API-Demo"
)

$ErrorActionPreference = "Stop"
$evidenceRoot = Join-Path $Repository "docs\evidence\day-15\solid"
$runsRoot = Join-Path $evidenceRoot "runs"
$outputPath = Join-Path $evidenceRoot "experiment-results.json"
$baselineCommit = "fb22f445f383c7977dfac71f35cc028b0ca53e00"

$runDirectories = Get-ChildItem -LiteralPath $runsRoot -Directory |
    Where-Object { $_.Name -match '^(.+)-run-(\d{2})$' } |
    Sort-Object Name

$results = foreach ($runDirectory in $runDirectories)
{
    if ($runDirectory.Name -notmatch '^(.+)-run-(\d{2})$')
    {
        continue
    }

    $strategy = $Matches[1]
    $run = $Matches[2]
    $tag = "day-15-formal-$strategy-run-$run"
    $head = (git -C $Repository rev-list -n 1 $tag).Trim()
    if ([string]::IsNullOrWhiteSpace($head))
    {
        throw "找不到 Tag：$tag"
    }

    $numStat = @(git -C $Repository diff --numstat "$baselineCommit..$head")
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

    $toolItemTypes = @("command_execution", "file_change", "mcp_tool_call", "web_search")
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
        strategy = $strategy
        run = $run
        tag = $tag
        baseCommit = $baselineCommit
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
