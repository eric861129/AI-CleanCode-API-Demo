param(
    [string]$BaseUrl = "http://127.0.0.1:5199"
)

$ErrorActionPreference = "Stop"

function Assert-Equal {
    param(
        [Parameter(Mandatory = $true)]
        [object]$Expected,

        [Parameter(Mandatory = $true)]
        [object]$Actual,

        [Parameter(Mandatory = $true)]
        [string]$Message
    )

    if ($Expected -ne $Actual) {
        throw "$Message; expected: $Expected, actual: $Actual"
    }
}

function Invoke-JsonRequest {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Method,

        [Parameter(Mandatory = $true)]
        [string]$Path,

        [object]$Body
    )

    $request = @{
        Method          = $Method
        Uri             = "$BaseUrl$Path"
        Headers         = @{ Accept = "application/json" }
        TimeoutSec      = 10
        UseBasicParsing = $true
        ErrorAction     = "Stop"
    }

    if ($null -ne $Body) {
        $request.ContentType = "application/json; charset=utf-8"
        $request.Body = $Body | ConvertTo-Json -Depth 5
    }

    Invoke-WebRequest @request
}

function Assert-NotFound {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Method,

        [Parameter(Mandatory = $true)]
        [string]$Path
    )

    try {
        Invoke-JsonRequest -Method $Method -Path $Path | Out-Null
        throw "Expected $Path to return 404, but the request succeeded."
    }
    catch {
        $statusCode = [int]$_.Exception.Response.StatusCode
        if ($statusCode -ne 404) {
            throw
        }
    }
}

$now = [DateTimeOffset]::UtcNow
$runId = [Guid]::NewGuid().ToString("N").Substring(0, 8)

$normalResponse = Invoke-JsonRequest -Method Post -Path "/api/work-items" -Body @{
    title    = "normal-overdue-$runId"
    priority = "Normal"
    dueAtUtc = $now.AddHours(-2).ToString("O")
}
$normal = $normalResponse.Content | ConvertFrom-Json

Assert-Equal -Expected 201 -Actual ([int]$normalResponse.StatusCode) -Message "Unexpected create status for the normal overdue item"
Assert-Equal -Expected "Open" -Actual $normal.status -Message "Unexpected initial status"
Assert-Equal -Expected "Normal" -Actual $normal.priority -Message "Priority was not preserved"

$highResponse = Invoke-JsonRequest -Method Post -Path "/api/work-items" -Body @{
    title    = "high-overdue-$runId"
    priority = "High"
    dueAtUtc = $now.AddHours(-3).ToString("O")
}
$high = $highResponse.Content | ConvertFrom-Json

Assert-Equal -Expected 201 -Actual ([int]$highResponse.StatusCode) -Message "Unexpected create status for the high-priority overdue item"
Assert-Equal -Expected "Open" -Actual $high.status -Message "Unexpected high-priority initial status"

$futureResponse = Invoke-JsonRequest -Method Post -Path "/api/work-items" -Body @{
    title    = "future-complete-$runId"
    priority = "Normal"
    dueAtUtc = $now.AddDays(1).ToString("O")
}
$future = $futureResponse.Content | ConvertFrom-Json

$assignResponse = Invoke-JsonRequest -Method Put -Path "/api/work-items/$($normal.id)/assignee" -Body @{
    assignee = "developer@example.test"
}
$assigned = $assignResponse.Content | ConvertFrom-Json

Assert-Equal -Expected 200 -Actual ([int]$assignResponse.StatusCode) -Message "Unexpected assignee update status"
Assert-Equal -Expected "developer@example.test" -Actual $assigned.assignee -Message "Assignee was not persisted"

$completeResponse = Invoke-JsonRequest -Method Put -Path "/api/work-items/$($future.id)/complete"
$completed = $completeResponse.Content | ConvertFrom-Json

Assert-Equal -Expected 200 -Actual ([int]$completeResponse.StatusCode) -Message "Unexpected completion status"
Assert-Equal -Expected "Completed" -Actual $completed.status -Message "Completed state was not persisted"

Assert-NotFound -Method Put -Path "/api/work-items/$([Guid]::NewGuid())/complete"

$firstProcessResponse = Invoke-JsonRequest -Method Post -Path "/api/work-items/process-overdue"
$firstProcess = $firstProcessResponse.Content | ConvertFrom-Json

Assert-Equal -Expected 200 -Actual ([int]$firstProcessResponse.StatusCode) -Message "Unexpected first overdue-processing status"
Assert-Equal -Expected 2 -Actual $firstProcess.processedCount -Message "The first run should transition two items"
Assert-Equal -Expected 2 -Actual $firstProcess.notificationAttemptCount -Message "The first run should attempt two notifications"
Assert-Equal -Expected 0 -Actual $firstProcess.notificationFailureCount -Message "The first run should have no notification failures"

$secondProcessResponse = Invoke-JsonRequest -Method Post -Path "/api/work-items/process-overdue"
$secondProcess = $secondProcessResponse.Content | ConvertFrom-Json

Assert-Equal -Expected 200 -Actual ([int]$secondProcessResponse.StatusCode) -Message "Unexpected second overdue-processing status"
Assert-Equal -Expected 0 -Actual $secondProcess.processedCount -Message "The second run should not transition item states again"
Assert-Equal -Expected 0 -Actual $secondProcess.notificationAttemptCount -Message "A sent Outbox message must not be dispatched again"
Assert-Equal -Expected 0 -Actual $secondProcess.notificationFailureCount -Message "The second run should have no notification failures"

[pscustomobject]@{
    baseUrl                            = $BaseUrl
    runId                              = $runId
    createdIds                         = @($normal.id, $high.id, $future.id)
    firstProcessedCount                = $firstProcess.processedCount
    firstNotificationAttempts          = $firstProcess.notificationAttemptCount
    secondProcessedCount               = $secondProcess.processedCount
    secondNotificationAttempts         = $secondProcess.notificationAttemptCount
    duplicateNotificationPrevented      = ($secondProcess.notificationAttemptCount -eq 0)
} | ConvertTo-Json -Depth 5
