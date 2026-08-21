param(
    [Parameter(Mandatory = $true)]
    [string]$Worktree,

    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory
)

$ErrorActionPreference = "Stop"

$resolvedWorktree = (Resolve-Path -LiteralPath $Worktree).Path
$productionPath = Join-Path $resolvedWorktree "src\WorkItems.Api\OverdueWorkItemProcessor.cs"
$statusBefore = @(git -C $resolvedWorktree status --porcelain)

if ($LASTEXITCODE -ne 0 -or $statusBefore.Count -ne 0)
{
    throw "Mutation 前 Worktree 必須乾淨：$resolvedWorktree"
}

if (-not (Test-Path -LiteralPath $OutputDirectory))
{
    New-Item -ItemType Directory -Path $OutputDirectory | Out-Null
}

function Invoke-TestRun {
    param([string]$OutputPath)

    $startedAt = Get-Date
    Push-Location $resolvedWorktree
    try
    {
        dotnet test --solution .\AiCleanCode.sln --configuration Release --no-progress -p:NuGetAudit=false 2>&1 |
            Tee-Object -FilePath $OutputPath
        $exitCode = $LASTEXITCODE
    }
    finally
    {
        Pop-Location
    }

    return [PSCustomObject]@{
        exitCode = $exitCode
        durationSeconds = [Math]::Round(((Get-Date) - $startedAt).TotalSeconds, 3)
    }
}

function Invoke-Mutation {
    param(
        [string]$Name,
        [string]$Description,
        [string]$OldText,
        [string]$NewText
    )

    $source = [System.IO.File]::ReadAllText($productionPath)
    $occurrenceCount = ([regex]::Matches($source, [regex]::Escape($OldText))).Count
    if ($occurrenceCount -ne 1)
    {
        throw "$Name 找到 $occurrenceCount 個目標片段，預期必須剛好一個。"
    }

    [System.IO.File]::WriteAllText(
        $productionPath,
        $source.Replace($OldText, $NewText),
        [System.Text.UTF8Encoding]::new($false))

    try
    {
        $outputPath = Join-Path $OutputDirectory "$Name.txt"
        $testRun = Invoke-TestRun -OutputPath $outputPath
        return [PSCustomObject]@{
            mutation = $Name
            description = $Description
            result = if ($testRun.exitCode -eq 0) { "SURVIVED" } else { "KILLED" }
            exitCode = $testRun.exitCode
            durationSeconds = $testRun.durationSeconds
        }
    }
    finally
    {
        git -C $resolvedWorktree restore --source HEAD -- src/WorkItems.Api/OverdueWorkItemProcessor.cs
        if ($LASTEXITCODE -ne 0)
        {
            throw "$Name 無法還原 Production 檔案。"
        }
    }
}

$baselineOutputPath = Join-Path $OutputDirectory "baseline-tests.txt"
$baselineRun = Invoke-TestRun -OutputPath $baselineOutputPath
if ($baselineRun.exitCode -ne 0)
{
    throw "候選原始 Tests 未通過，不能執行 Mutation。"
}

$results = @()
$results += Invoke-Mutation `
    -Name "M1-boundary-equality" `
    -Description "把剛好二十四小時從升級路由排除" `
    -OldText 'workItem.DueAtUtc <= escalationThresholdUtc' `
    -NewText 'workItem.DueAtUtc < escalationThresholdUtc'
$results += Invoke-Mutation `
    -Name "M2-escalation-failure-summary" `
    -Description "把升級通知失敗錯誤回報為成功" `
    -OldText 'notificationSucceeded);' `
    -NewText @'
notificationSucceeded ||
            (string.Equals(workItem.Priority, "High", StringComparison.Ordinal) &&
                workItem.DueAtUtc <= escalationThresholdUtc));
'@
$results += Invoke-Mutation `
    -Name "M3-overdue-rerun-route" `
    -Description "已是 Overdue 的項目重跑時改走一般通知" `
    -OldText 'var notificationSucceeded = string.Equals(' `
    -NewText @'
var notificationSucceeded = overdueStatusChanged &&
            string.Equals(
'@

$results | Export-Csv -LiteralPath (Join-Path $OutputDirectory "mutation-results.csv") -NoTypeInformation -Encoding UTF8

$statusAfter = @(git -C $resolvedWorktree status --porcelain)
if ($LASTEXITCODE -ne 0 -or $statusAfter.Count -ne 0)
{
    throw "Mutation 後 Worktree 不乾淨：$resolvedWorktree"
}

$results
