param(
    [string]$EvidenceRoot = $PSScriptRoot,
    [string]$WorktreeRoot = "WORKSPACE_ROOT\.worktrees"
)

$ErrorActionPreference = "Stop"
$baseCommit = "65e68e7977dec0284cd9450d1a82a0f38c448db0"
$outputContractHeadings = @(
    "## Applicable References",
    "## Repository Facts Used",
    "## Assumptions",
    "## Unknowns",
    "## Options Considered",
    "## Selected Option and Reason",
    "## When Other Options Fit Better",
    "## Behavior That Must Not Change",
    "## Expected Diff Boundary",
    "## Actual Diff Boundary and Deviations",
    "## Validation Plan",
    "## Evidence Produced",
    "## Stop or Escalation Conditions",
    "## Human Decisions Required"
)

function Get-JsonLineEvents
{
    param([string]$Path)

    foreach ($line in Get-Content -LiteralPath $Path)
    {
        try
        {
            $line | ConvertFrom-Json
        }
        catch
        {
            # Codex JSONL should contain one JSON object per line. Ignore an
            # incomplete diagnostic line rather than invalidating the run.
        }
    }
}

function Get-ValidationResult
{
    param([string]$RunDirectory)

    $candidates = @(
        (Join-Path $RunDirectory "host-validation-retry"),
        (Join-Path $RunDirectory "host-validation")
    ) | Where-Object { Test-Path -LiteralPath $_ }

    $selected = $candidates | Where-Object {
        $statusPath = Join-Path $_ "validation-status.txt"
        (Test-Path -LiteralPath $statusPath) -and
        ((Get-Content -LiteralPath $statusPath -Raw).Trim() -eq "PASS")
    } | Select-Object -First 1

    if (-not $selected)
    {
        $selected = $candidates | Select-Object -First 1
    }

    $status = "MISSING"
    $architecturePassed = $null
    $testCount = $null
    if ($selected)
    {
        $statusPath = Join-Path $selected "validation-status.txt"
        if (Test-Path -LiteralPath $statusPath)
        {
            $status = (Get-Content -LiteralPath $statusPath -Raw).Split("`n")[0].Trim()
        }

        $architecturePath = Join-Path $selected "06-architecture-gate.json"
        if (Test-Path -LiteralPath $architecturePath)
        {
            $architecturePassed = (Get-Content -LiteralPath $architecturePath -Raw |
                ConvertFrom-Json).passed
        }

        $testsPath = Join-Path $selected "03-tests-with-host-oracle.txt"
        if (Test-Path -LiteralPath $testsPath)
        {
            $testsText = Get-Content -LiteralPath $testsPath -Raw
            $testMatches = [regex]::Matches($testsText, "總計:\s*(\d+)")
            if ($testMatches.Count -gt 0)
            {
                $testCount = [int]$testMatches[$testMatches.Count - 1].Groups[1].Value
            }
        }
    }

    [pscustomobject]@{
        status = $status
        architecturePassed = $architecturePassed
        testCount = $testCount
        directory = if ($selected) { Split-Path -Leaf $selected } else { $null }
    }
}

$runsDirectory = Join-Path $EvidenceRoot "runs"
$results = foreach ($runDirectory in Get-ChildItem -LiteralPath $runsDirectory -Directory |
    Sort-Object Name)
{
    $metadata = Get-Content -LiteralPath (Join-Path $runDirectory.FullName "run-metadata.json") -Raw |
        ConvertFrom-Json
    $events = @(Get-JsonLineEvents -Path (Join-Path $runDirectory.FullName "raw.jsonl"))
    $usage = ($events | Where-Object { $_.type -eq "turn.completed" } |
        Select-Object -Last 1).usage
    $toolCalls = @($events | Where-Object {
        $_.type -eq "item.completed" -and
        $_.item.type -in @("command_execution", "file_change", "mcp_tool_call")
    }).Count
    $lastMessage = Get-Content -LiteralPath (Join-Path $runDirectory.FullName "last-message.md") -Raw
    $presentHeadings = @($outputContractHeadings | Where-Object { $lastMessage.Contains($_) })
    $validation = Get-ValidationResult -RunDirectory $runDirectory.FullName
    $worktree = Join-Path $WorktreeRoot "day-32-$($runDirectory.Name)"
    $changedFiles = @(git -C $worktree diff --name-only $baseCommit $metadata.headAfter)
    $numStat = @(git -C $worktree diff --numstat $baseCommit $metadata.headAfter)
    $additions = 0
    $deletions = 0
    foreach ($line in $numStat)
    {
        $columns = $line -split "\s+"
        if ($columns[0] -match "^\d+$") { $additions += [int]$columns[0] }
        if ($columns[1] -match "^\d+$") { $deletions += [int]$columns[1] }
    }

    [pscustomobject]@{
        run = $runDirectory.Name
        condition = $metadata.condition
        runNumber = $metadata.runNumber
        commit = $metadata.headAfter
        durationSeconds = [math]::Round([double]$metadata.durationSeconds, 2)
        inputTokens = [long]$usage.input_tokens
        cachedInputTokens = [long]$usage.cached_input_tokens
        outputTokens = [long]$usage.output_tokens
        reasoningOutputTokens = [long]$usage.reasoning_output_tokens
        toolCalls = $toolCalls
        changedFileCount = $changedFiles.Count
        additions = $additions
        deletions = $deletions
        hostValidation = $validation.status
        architecturePassed = $validation.architecturePassed
        hostTestCount = $validation.testCount
        outputContractHeadings = $presentHeadings.Count
        outputContractComplete = $presentHeadings.Count -eq $outputContractHeadings.Count
        agentsInstructionBudgetWarningObserved = $metadata.condition -eq "giant-agents"
    }
}

$conditions = foreach ($group in $results | Group-Object condition | Sort-Object Name)
{
    $inputValues = @($group.Group.inputTokens | Sort-Object)
    $outputValues = @($group.Group.outputTokens | Sort-Object)
    $durationValues = @($group.Group.durationSeconds | Sort-Object)

    [pscustomobject]@{
        condition = $group.Name
        runs = $group.Count
        fullGatePassed = @($group.Group | Where-Object {
            $_.hostValidation -eq "PASS" -and $_.architecturePassed
        }).Count
        outputContractCompleted = @($group.Group | Where-Object {
            $_.outputContractComplete
        }).Count
        medianInputTokens = $inputValues[1]
        medianOutputTokens = $outputValues[1]
        medianDurationSeconds = $durationValues[1]
    }
}

[pscustomobject]@{
    generatedAt = (Get-Date).ToString("o")
    baseCommit = $baseCommit
    results = @($results)
    conditions = @($conditions)
} | ConvertTo-Json -Depth 6
