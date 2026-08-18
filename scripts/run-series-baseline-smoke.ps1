param(
    [string]$BaseUrl = "http://127.0.0.1:5199"
)

$ErrorActionPreference = "Stop"

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$runtimeDirectory = Join-Path $repositoryRoot "artifacts\runtime"
$runId = [Guid]::NewGuid().ToString("N").Substring(0, 8)
$databasePath = Join-Path $runtimeDirectory "series-baseline-smoke-$runId.db"
$standardOutputPath = Join-Path $runtimeDirectory "series-baseline-api-$runId.stdout.log"
$standardErrorPath = Join-Path $runtimeDirectory "series-baseline-api-$runId.stderr.log"
$projectPath = Join-Path $repositoryRoot "src\WorkItems.Api\WorkItems.Api.csproj"
$smokeScriptPath = Join-Path $PSScriptRoot "test-series-baseline-api.ps1"

New-Item -ItemType Directory -Path $runtimeDirectory -Force | Out-Null

$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousConnectionString = $env:ConnectionStrings__WorkItems
$apiProcess = $null

try {
    $env:ASPNETCORE_ENVIRONMENT = "Development"
    $env:ConnectionStrings__WorkItems = "Data Source=$databasePath"

    $apiProcess = Start-Process `
        -FilePath "dotnet" `
        -ArgumentList @(
            "run",
            "--project", $projectPath,
            "--no-build",
            "--configuration", "Release",
            "--urls", $BaseUrl
        ) `
        -WorkingDirectory $repositoryRoot `
        -WindowStyle Hidden `
        -RedirectStandardOutput $standardOutputPath `
        -RedirectStandardError $standardErrorPath `
        -PassThru

    $ready = $false
    for ($attempt = 1; $attempt -le 30; $attempt++) {
        if ($apiProcess.HasExited) {
            $errorLog = Get-Content -Raw -ErrorAction SilentlyContinue -LiteralPath $standardErrorPath
            throw "The API exited before becoming ready. $errorLog"
        }

        try {
            $response = Invoke-WebRequest `
                -Uri "$BaseUrl/openapi/v1.json" `
                -UseBasicParsing `
                -TimeoutSec 2 `
                -ErrorAction Stop

            if ([int]$response.StatusCode -eq 200) {
                $ready = $true
                break
            }
        }
        catch {
            Start-Sleep -Milliseconds 250
        }
    }

    if (-not $ready) {
        throw "The API did not become ready within the expected time."
    }

    & $smokeScriptPath -BaseUrl $BaseUrl
}
finally {
    if ($null -ne $apiProcess -and -not $apiProcess.HasExited) {
        Stop-Process -Id $apiProcess.Id
        Wait-Process -Id $apiProcess.Id -ErrorAction SilentlyContinue
    }

    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    $env:ConnectionStrings__WorkItems = $previousConnectionString
}
