[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$evidenceRoot = $PSScriptRoot
$repositoryRoot = (Resolve-Path (Join-Path $evidenceRoot '..\..\..\..')).Path
$runsRoot = Join-Path $evidenceRoot 'runs'
$baseCommit = '5f596a62a9db82a0acaade6509579b449ebfcf61'

$caseDefinitions = @(
    [pscustomobject]@{
        CaseName = '技術分層'
        Slug = 'technical-layer-projects'
        TagPrefix = 'day-17-formal-technical-layer-projects-run'
    },
    [pscustomobject]@{
        CaseName = '功能元件'
        Slug = 'feature-component-projects'
        TagPrefix = 'day-17-formal-feature-component-projects-run'
    },
    [pscustomobject]@{
        CaseName = '原則先行'
        Slug = 'principles-first-boundary'
        TagPrefix = 'day-17-formal-principles-first-boundary-run'
    }
)

function Get-TurnUsage {
    param([Parameter(Mandatory)][string] $RawPath)

    $completedTurn = $null
    foreach ($line in Get-Content -LiteralPath $RawPath) {
        if ($line -notlike '*"type":"turn.completed"*') {
            continue
        }

        $completedTurn = $line | ConvertFrom-Json
    }

    if ($null -eq $completedTurn) {
        throw "找不到 turn.completed：$RawPath"
    }

    return $completedTurn.usage
}

function Get-ToolCallCount {
    param([Parameter(Mandatory)][string] $RawPath)

    $toolTypes = @('command_execution', 'file_change', 'mcp_tool_call')
    $count = 0

    foreach ($line in Get-Content -LiteralPath $RawPath) {
        if ($line -notlike '*"type":"item.completed"*') {
            continue
        }

        $event = $line | ConvertFrom-Json
        if ($event.item.type -in $toolTypes) {
            $count++
        }
    }

    return $count
}

$results = foreach ($caseDefinition in $caseDefinitions) {
    foreach ($runNumber in 1..3) {
        $run = '{0:D2}' -f $runNumber
        $runName = '{0}-run-{1}' -f $caseDefinition.Slug, $run
        $runDirectory = Join-Path $runsRoot $runName
        $metadataPath = Join-Path $runDirectory 'run-metadata.json'
        $rawPath = Join-Path $runDirectory 'raw.jsonl'
        $hostValidationPath = Join-Path $runDirectory 'host-validation.log'
        $tag = '{0}-{1}' -f $caseDefinition.TagPrefix, $run

        foreach ($requiredPath in @($metadataPath, $rawPath, $hostValidationPath)) {
            if (-not (Test-Path -LiteralPath $requiredPath)) {
                throw "缺少正式實驗檔案：$requiredPath"
            }
        }

        $metadata = Get-Content -Raw -LiteralPath $metadataPath | ConvertFrom-Json
        $usage = Get-TurnUsage -RawPath $rawPath
        $commit = (& git -C $repositoryRoot rev-parse "$tag^{commit}").Trim()
        if ($LASTEXITCODE -ne 0) {
            throw "無法解析 Tag：$tag"
        }

        $numStat = @(& git -C $repositoryRoot diff --numstat "$baseCommit..$commit")
        $insertions = 0
        $deletions = 0
        foreach ($line in $numStat) {
            $parts = $line -split "`t"
            if ($parts[0] -match '^\d+$') {
                $insertions += [int] $parts[0]
            }
            if ($parts[1] -match '^\d+$') {
                $deletions += [int] $parts[1]
            }
        }

        $productionProjects = @(
            & git -C $repositoryRoot ls-tree -r --name-only $commit -- src |
                Where-Object { $_ -like '*.csproj' }
        )
        $hostPassed = Select-String -LiteralPath $hostValidationPath -SimpleMatch 'HOST_VALIDATION=PASS' -Quiet

        [pscustomobject]@{
            Case = $caseDefinition.CaseName
            Run = $runNumber
            Commit = $commit
            Tag = $tag
            ProductionProjects = $productionProjects.Count
            ChangedFiles = $numStat.Count
            Insertions = $insertions
            Deletions = $deletions
            FreshInputTokens = [long] $usage.input_tokens - [long] $usage.cached_input_tokens
            OutputTokens = [long] $usage.output_tokens
            ReasoningOutputTokens = [long] $usage.reasoning_output_tokens
            ToolCalls = Get-ToolCallCount -RawPath $rawPath
            DurationSeconds = [double] $metadata.durationSeconds
            HostValidation = if ($hostPassed) { 'PASS' } else { 'FAIL' }
        }
    }
}

$csvPath = Join-Path $evidenceRoot 'experiment-results.csv'
$results | Export-Csv -LiteralPath $csvPath -NoTypeInformation -Encoding utf8

$averages = foreach ($caseDefinition in $caseDefinitions) {
    $caseResults = @($results | Where-Object Case -eq $caseDefinition.CaseName)
    $hostPassCount = @($caseResults | Where-Object HostValidation -eq 'PASS').Count
    [pscustomobject]@{
        Case = $caseDefinition.CaseName
        ProductionProjects = [math]::Round(($caseResults.ProductionProjects | Measure-Object -Average).Average, 1)
        ChangedFiles = [math]::Round(($caseResults.ChangedFiles | Measure-Object -Average).Average, 1)
        Insertions = [math]::Round(($caseResults.Insertions | Measure-Object -Average).Average, 1)
        Deletions = [math]::Round(($caseResults.Deletions | Measure-Object -Average).Average, 1)
        FreshInputTokens = [math]::Round(($caseResults.FreshInputTokens | Measure-Object -Average).Average, 0)
        OutputTokens = [math]::Round(($caseResults.OutputTokens | Measure-Object -Average).Average, 0)
        ToolCalls = [math]::Round(($caseResults.ToolCalls | Measure-Object -Average).Average, 1)
        DurationSeconds = [math]::Round(($caseResults.DurationSeconds | Measure-Object -Average).Average, 1)
        HostValidation = "$hostPassCount/3 PASS"
    }
}

$markdown = @(
    '# Day 17 元件原則正式實驗結果',
    '',
    "> Baseline：``$baseCommit``",
    '> 模型：`gpt-5.6-sol`／`high`',
    '> Tool Calls 定義：完成的 `command_execution`、`file_change` 與 `mcp_tool_call` 數量。',
    '> Fresh Input Token：`input_tokens - cached_input_tokens`。',
    '',
    '## 三次平均',
    '',
    '| 案例 | Production Projects | Changed Files | + / - | Fresh Input Token | Output Token | Tool Calls | 秒數 | Host |',
    '| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |'
)

foreach ($average in $averages) {
    $markdown += '| {0} | {1} | {2} | +{3} / -{4} | {5} | {6} | {7} | {8} | {9} |' -f @(
        $average.Case,
        $average.ProductionProjects,
        $average.ChangedFiles,
        $average.Insertions,
        $average.Deletions,
        $average.FreshInputTokens,
        $average.OutputTokens,
        $average.ToolCalls,
        $average.DurationSeconds,
        $average.HostValidation
    )
}

$markdown += @(
    '',
    '## 每次正式 Run',
    '',
    '| 案例 | Run | Commit | Production Projects | Changed Files | + / - | Fresh Input | Output | Tool Calls | 秒數 | Host |',
    '| --- | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |'
)

foreach ($result in $results) {
    $markdown += '| {0} | {1} | `{2}` | {3} | {4} | +{5} / -{6} | {7} | {8} | {9} | {10:N1} | {11} |' -f @(
        $result.Case,
        $result.Run,
        $result.Commit.Substring(0, 8),
        $result.ProductionProjects,
        $result.ChangedFiles,
        $result.Insertions,
        $result.Deletions,
        $result.FreshInputTokens,
        $result.OutputTokens,
        $result.ToolCalls,
        $result.DurationSeconds,
        $result.HostValidation
    )
}

$markdownPath = Join-Path $evidenceRoot 'experiment-results.md'
$markdown -join "`n" | Set-Content -LiteralPath $markdownPath -Encoding utf8

$averages | Format-Table -AutoSize
Write-Output "RESULTS_CSV=$csvPath"
Write-Output "RESULTS_MARKDOWN=$markdownPath"
