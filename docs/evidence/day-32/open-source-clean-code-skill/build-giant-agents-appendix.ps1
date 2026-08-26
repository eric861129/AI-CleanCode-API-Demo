param(
    [Parameter(Mandatory = $true)]
    [string]$ArticleDraftDirectory,

    [Parameter(Mandatory = $true)]
    [string]$OutputPath
)

$ErrorActionPreference = "Stop"
$expectedPolicyNames = @(
    "Naming Policy",
    "Comment Policy",
    "Function Structure Policy",
    "Function Heuristics Handoff Policy",
    "Cleaning Cycle Policy",
    "Model Role Policy",
    "Class Cohesion Policy",
    "Testing Discipline Policy",
    "Clean Test Policy",
    "Simple Design Policy",
    "SOLID Change Boundary Policy",
    "Provider Contract Policy",
    "Component Boundary Policy",
    "Continuous Design Policy",
    "Concurrency Failure-Window Policy",
    "Architecture Independence Policy",
    "Clean Boundary Policy",
    "Dependency Rule Policy",
    "Harm Review Policy",
    "Small-Cycle and Continuous-Improvement Policy",
    "Multi-Agent Collaboration Policy",
    "Estimation Policy"
)
$policyOrder = @{}
for ($index = 0; $index -lt $expectedPolicyNames.Count; $index++)
{
    $policyOrder[$expectedPolicyNames[$index]] = $index
}

$resolvedDraftDirectory = (Resolve-Path -LiteralPath $ArticleDraftDirectory).Path
$policyBlocks = @{}
$codeBlockPattern = '(?ms)^```(?:markdown|text)?\s*\r?\n(?<body>## (?<name>[^\r\n]+Policy)\r?\n.*?)(?:\r?\n```)$'

Get-ChildItem -LiteralPath $resolvedDraftDirectory -File -Filter "Day *.md" | ForEach-Object {
    $content = Get-Content -LiteralPath $_.FullName -Raw -Encoding UTF8
    foreach ($match in [regex]::Matches($content, $codeBlockPattern))
    {
        $name = $match.Groups["name"].Value.Trim()
        if ($policyOrder.ContainsKey($name))
        {
            if ($policyBlocks.ContainsKey($name))
            {
                throw "Policy 重複：$name"
            }

            $policyBlocks[$name] = $match.Groups["body"].Value.Trim()
        }
    }
}

$missingPolicies = @($expectedPolicyNames | Where-Object { -not $policyBlocks.ContainsKey($_) })
if ($missingPolicies.Count -gt 0)
{
    throw "找不到 Policy：$($missingPolicies -join ', ')"
}

$header = @"
# Giant AGENTS Policy Appendix

這份 Fixture 原樣收錄系列文章中的 22 份 Repository Policy，用來模擬把所有規則都附加到 `AGENTS.md` 的條件。它不是推薦的正式 Repository Instruction。
"@.Trim()
$orderedBlocks = @($expectedPolicyNames | ForEach-Object { $policyBlocks[$_] })
$output = "$header`r`n`r`n$($orderedBlocks -join "`r`n`r`n")`r`n"
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$outputDirectory = Split-Path -Parent $resolvedOutputPath
if (-not (Test-Path -LiteralPath $outputDirectory))
{
    New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
}

[System.IO.File]::WriteAllText($resolvedOutputPath, $output, [System.Text.UTF8Encoding]::new($false))

[ordered]@{
    policyCount = $orderedBlocks.Count
    lineCount = ($output -split "`r?`n").Count
    sha256 = (Get-FileHash -LiteralPath $resolvedOutputPath -Algorithm SHA256).Hash.ToLowerInvariant()
    outputPath = $resolvedOutputPath
} | ConvertTo-Json
