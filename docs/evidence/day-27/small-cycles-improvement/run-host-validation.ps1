param(
    [Parameter(Mandatory = $true)]
    [string]$BigBatchRoot,

    [Parameter(Mandatory = $true)]
    [string]$SmallCycleRoot
)

$ErrorActionPreference = "Stop"

$evidenceRoot = $PSScriptRoot
$oracleSource = Join-Path $evidenceRoot "oracle\Day27HostOracleTests.cs"
$validationRoot = Join-Path $evidenceRoot "host-validation"

function Invoke-RecordedCommand {
    param(
        [Parameter(Mandatory = $true)]
        [string]$WorkingDirectory,

        [Parameter(Mandatory = $true)]
        [string]$OutputPath,

        [Parameter(Mandatory = $true)]
        [scriptblock]$Command
    )

    Push-Location $WorkingDirectory
    try {
        & $Command 2>&1 | Tee-Object -FilePath $OutputPath
        if ($LASTEXITCODE -ne 0) {
            throw "驗證命令失敗，Exit Code：$LASTEXITCODE。"
        }

        "COMMAND_EXIT_CODE=0" | Add-Content -LiteralPath $OutputPath
    }
    finally {
        Pop-Location
    }
}

function Test-Candidate {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Name,

        [Parameter(Mandatory = $true)]
        [string]$RepositoryRoot,

        [Parameter(Mandatory = $true)]
        [int]$SmokePort
    )

    $resolvedRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path
    $temporaryOraclePath = Join-Path $resolvedRoot `
        "tests\WorkItems.Api.Tests\Day27HostOracleTests.cs"
    if (-not $temporaryOraclePath.StartsWith($resolvedRoot, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Oracle 暫存路徑超出候選工作樹。"
    }

    $outputRoot = Join-Path $validationRoot $Name
    New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null
    Copy-Item -LiteralPath $oracleSource -Destination $temporaryOraclePath

    try {
        Invoke-RecordedCommand $resolvedRoot (Join-Path $outputRoot "01-restore.txt") {
            dotnet restore AiCleanCode.sln --locked-mode
        }
        Invoke-RecordedCommand $resolvedRoot (Join-Path $outputRoot "02-build.txt") {
            dotnet build AiCleanCode.sln -c Release --no-restore
        }
        Invoke-RecordedCommand $resolvedRoot (Join-Path $outputRoot "03-tests-with-host-oracle.txt") {
            dotnet test AiCleanCode.sln -c Release --no-build
        }
        Invoke-RecordedCommand $resolvedRoot (Join-Path $outputRoot "04-format.txt") {
            dotnet format AiCleanCode.sln --verify-no-changes --no-restore
        }
        Invoke-RecordedCommand $resolvedRoot (Join-Path $outputRoot "05-series-smoke.txt") {
            & .\scripts\run-series-baseline-smoke.ps1 `
                -BaseUrl "http://127.0.0.1:$SmokePort"
        }
    }
    finally {
        if (Test-Path -LiteralPath $temporaryOraclePath) {
            Remove-Item -LiteralPath $temporaryOraclePath
        }
    }

    Invoke-RecordedCommand $resolvedRoot (Join-Path $outputRoot "06-clean-worktree.txt") {
        git status --short
        git diff --check
    }
}

Test-Candidate -Name "big-batch" -RepositoryRoot $BigBatchRoot -SmokePort 5227
Test-Candidate -Name "small-cycle" -RepositoryRoot $SmallCycleRoot -SmokePort 5228
