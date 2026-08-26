param(
    [Parameter(Mandatory = $true)]
    [string]$RepositoryPath,

    [Parameter(Mandatory = $true)]
    [string]$ExpectedCommit,

    [string]$OutputDirectory
)

$ErrorActionPreference = "Stop"

function Write-GateOutput {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path,

        [Parameter(Mandatory = $true)]
        [string]$GateName,

        [Parameter(Mandatory = $true)]
        [string]$CommandText,

        [Parameter(Mandatory = $true)]
        [string]$WorkingDirectory,

        [Parameter(Mandatory = $true)]
        [DateTimeOffset]$StartedAtUtc,

        [Parameter(Mandatory = $true)]
        [AllowEmptyCollection()]
        [AllowEmptyString()]
        [string[]]$RawOutput,

        [Parameter(Mandatory = $true)]
        [int]$ExitCode
    )

    if ($RawOutput.Count -eq 0)
    {
        $RawOutput = @("(no output)")
    }

    @(
        "Gate: $GateName"
        "Command: $CommandText"
        "Working directory: $WorkingDirectory"
        "Started at UTC: $($StartedAtUtc.ToString('o'))"
        "--- raw output ---"
        $RawOutput
        "--- result ---"
        "Exit code: $ExitCode"
    ) | Set-Content -LiteralPath $Path -Encoding utf8
}

function Invoke-DotNetGate {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Name,

        [Parameter(Mandatory = $true)]
        [string]$FileName,

        [Parameter(Mandatory = $true)]
        [string]$CommandText,

        [Parameter(Mandatory = $true)]
        [AllowEmptyCollection()]
        [string[]]$Arguments
    )

    $startedAtUtc = [DateTimeOffset]::UtcNow
    $rawOutput = @(& dotnet @Arguments 2>&1 | ForEach-Object { $_.ToString() })
    $exitCode = $LASTEXITCODE
    $outputPath = Join-Path $script:ResolvedOutputDirectory $FileName

    Write-GateOutput `
        -Path $outputPath `
        -GateName $Name `
        -CommandText $CommandText `
        -WorkingDirectory $script:ResolvedRepositoryPath `
        -StartedAtUtc $startedAtUtc `
        -RawOutput $rawOutput `
        -ExitCode $exitCode

    if ($exitCode -ne 0)
    {
        throw "Gate '$Name' 失敗，退出碼為 $exitCode。原始輸出：$outputPath"
    }
}

$resolvedRepositoryPath = (Resolve-Path -LiteralPath $RepositoryPath).Path
$script:ResolvedRepositoryPath = $resolvedRepositoryPath

$headOutput = @(& git -C $resolvedRepositoryPath rev-parse HEAD 2>&1)
if ($LASTEXITCODE -ne 0)
{
    throw "無法讀取 Repository HEAD：$($headOutput -join [Environment]::NewLine)"
}

$expectedOutput = @(& git -C $resolvedRepositoryPath rev-parse --verify "$ExpectedCommit^{commit}" 2>&1)
if ($LASTEXITCODE -ne 0)
{
    throw "Expected Commit 無法解析：$($expectedOutput -join [Environment]::NewLine)"
}

$headCommit = $headOutput[-1].ToString().Trim()
$resolvedExpectedCommit = $expectedOutput[-1].ToString().Trim()
if ($headCommit -ne $resolvedExpectedCommit)
{
    throw "HEAD 不符合 Expected Commit。HEAD：$headCommit；Expected：$resolvedExpectedCommit"
}

$statusOutput = @(& git -C $resolvedRepositoryPath status --porcelain=v1 --untracked-files=all 2>&1)
if ($LASTEXITCODE -ne 0)
{
    throw "無法檢查 Git Status：$($statusOutput -join [Environment]::NewLine)"
}

if ($statusOutput.Count -ne 0)
{
    throw "Repository 不是乾淨狀態，拒絕執行 Gate：$([Environment]::NewLine)$($statusOutput -join [Environment]::NewLine)"
}

if ([string]::IsNullOrWhiteSpace($OutputDirectory))
{
    $runName = "replay-{0}" -f (Get-Date -Format "yyyyMMdd-HHmmss")
    $OutputDirectory = Join-Path $PSScriptRoot "gate-output\$runName"
}

$resolvedOutputDirectory = [System.IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $resolvedOutputDirectory)
{
    $existingEntries = @(Get-ChildItem -LiteralPath $resolvedOutputDirectory -Force)
    if ($existingEntries.Count -ne 0)
    {
        throw "輸出目錄已有內容，拒絕覆寫：$resolvedOutputDirectory"
    }
}
else
{
    New-Item -ItemType Directory -Path $resolvedOutputDirectory | Out-Null
}

$script:ResolvedOutputDirectory = $resolvedOutputDirectory
$preflightPath = Join-Path $resolvedOutputDirectory "00-repository-preflight.txt"
Write-GateOutput `
    -Path $preflightPath `
    -GateName "repository-preflight" `
    -CommandText "git rev-parse HEAD; git rev-parse --verify $ExpectedCommit^{commit}; git status --porcelain=v1 --untracked-files=all" `
    -WorkingDirectory $resolvedRepositoryPath `
    -StartedAtUtc ([DateTimeOffset]::UtcNow) `
    -RawOutput @(
        "HEAD: $headCommit"
        "Resolved expected commit: $resolvedExpectedCommit"
        "Git status: (no output)"
    ) `
    -ExitCode 0

Push-Location -LiteralPath $resolvedRepositoryPath
try
{
    Invoke-DotNetGate `
        -Name "dotnet-info" `
        -FileName "01-dotnet-info.txt" `
        -CommandText "dotnet --info" `
        -Arguments @("--info")

    Invoke-DotNetGate `
        -Name "locked-restore" `
        -FileName "02-restore.txt" `
        -CommandText "dotnet restore .\AiCleanCode.sln --locked-mode" `
        -Arguments @("restore", ".\AiCleanCode.sln", "--locked-mode")

    Invoke-DotNetGate `
        -Name "release-build" `
        -FileName "03-build.txt" `
        -CommandText "dotnet build .\AiCleanCode.sln --configuration Release --no-restore" `
        -Arguments @(
            "build",
            ".\AiCleanCode.sln",
            "--configuration",
            "Release",
            "--no-restore"
        )

    Invoke-DotNetGate `
        -Name "format-verify" `
        -FileName "04-format.txt" `
        -CommandText "dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore" `
        -Arguments @(
            "format",
            ".\AiCleanCode.sln",
            "--verify-no-changes",
            "--no-restore"
        )

    Invoke-DotNetGate `
        -Name "release-test" `
        -FileName "05-test.txt" `
        -CommandText "dotnet test .\AiCleanCode.sln --configuration Release --no-build --no-restore" `
        -Arguments @(
            "test",
            ".\AiCleanCode.sln",
            "--configuration",
            "Release",
            "--no-build",
            "--no-restore"
        )

    $smokeScriptPath = Join-Path $resolvedRepositoryPath "scripts\run-series-baseline-smoke.ps1"
    $smokeStartedAtUtc = [DateTimeOffset]::UtcNow
    $smokeExitCode = 0
    $smokeOutput = @()

    try
    {
        $smokeOutput = @(& $smokeScriptPath 2>&1 | ForEach-Object { $_.ToString() })
        if (-not $?)
        {
            $smokeExitCode = 1
        }
    }
    catch
    {
        $smokeOutput += ($_ | Out-String).TrimEnd()
        $smokeExitCode = 1
    }

    $smokeOutputPath = Join-Path $resolvedOutputDirectory "06-smoke.txt"
    Write-GateOutput `
        -Path $smokeOutputPath `
        -GateName "series-baseline-smoke" `
        -CommandText ".\scripts\run-series-baseline-smoke.ps1" `
        -WorkingDirectory $resolvedRepositoryPath `
        -StartedAtUtc $smokeStartedAtUtc `
        -RawOutput $smokeOutput `
        -ExitCode $smokeExitCode

    if ($smokeExitCode -ne 0)
    {
        throw "Gate 'series-baseline-smoke' 失敗。原始輸出：$smokeOutputPath"
    }

    & git diff --quiet --exit-code
    if ($LASTEXITCODE -ne 0)
    {
        throw "Gate 執行後出現 tracked file Diff，請人工檢查 Repository。"
    }
}
finally
{
    Pop-Location
}

Write-Host "Replay 完成：六項主要 Gate 全部通過。"
Write-Host "HEAD：$headCommit"
Write-Host "原始輸出：$resolvedOutputDirectory"
