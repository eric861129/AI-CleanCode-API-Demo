冷讀結論如下；未修改檔案，也未執行 Build、Test、Format 或 Smoke。

1. Gateway 回傳 `false`

流程會繼續處理後續候選項目，最後仍執行儲存並回傳 HTTP `200 OK`。

- `WorkItemsController.ApplyOverdueStatusAndAttemptNotificationAsync`：`false` 作為 `NotificationSucceeded` 回傳，不會拋出或中止流程。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L211)
- `WorkItemsController.ApplyOverdueStatusesAndAttemptNotificationsAsync`：遇到 `false` 只增加 `notificationFailureCount`，然後繼續 `foreach`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L188)
- `WorkItemsController.ProcessOverdue`：所有通知完成後執行 `SaveChangesAsync`，再回傳 `Ok(...)`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L163)
- 行為測試預期三筆狀態全部儲存為 `Overdue`，其中兩筆通知失敗。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93)

目前 Production Response 只會包含三個統計欄位；`failedNotificationWorkItemIds` 尚未存在於 Production contract。

2. Gateway 拋出未知 Exception

`SaveChangesAsync` 不會執行；迴圈中尚未處理的項目也不會再通知。HTTP 管線回傳 `500 Internal Server Error`。

- Entity 會先在 Change Tracker 中被改成 `Overdue`，接著才呼叫 Gateway；Gateway 例外會直接向外傳遞。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L215)
- `SaveChangesAsync` 位於整批通知完成之後，因此例外會讓它無法執行。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L164)
- Host 啟用全域 Exception Handler。[Program.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Program.cs#L24)
- 測試以 `InvalidOperationException` 驗證 HTTP 500，重新讀取資料庫仍為 `Open`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L136)

若例外發生在批次中間，先前已送出的通知仍是已發生的外部副作用，但本批次的 tracked 狀態都還沒有被 `SaveChangesAsync` 儲存。

3. Gateway 拋出 `OperationCanceledException`

Controller 沒有捕捉或轉換取消例外；同一個 `CancellationToken` 會一路傳入查詢、內部方法與 Gateway，Gateway 拋出的 `OperationCanceledException` 直接傳給呼叫端。資料不會儲存。

- Token 傳入 `FindDueIncompleteWorkItemsAsync`、處理方法及 Gateway。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L151)
- 測試直接呼叫 `ProcessOverdue`，確認拋出的 Exception 保留原 CancellationToken。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L157)
- 清除 Change Tracker 後重新查詢，資料庫狀態仍是 `Open`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L177)

測試固定的是「例外向呼叫端傳遞」，沒有固定取消情境下的 HTTP Response。

4. 已是 `Overdue` 時再次執行

只要尚未 `Completed` 且已到期，仍會再次通知。

- 候選條件只有 `Status != "Completed"` 與到期時間，沒有排除 `Overdue`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L169)
- 已是 `Overdue` 時，`StatusChangedToOverdue` 為 `false`，但後面的 `SendOverdueAsync` 仍照常執行。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L215)

本次統計：

- `ProcessedCount` 不增加。
- `NotificationAttemptCount` 每次嘗試增加一。
- `NotificationFailureCount` 只在 Gateway 回傳 `false` 時增加。

重跑測試的第二次結果為 `ProcessedCount = 0`、`NotificationAttemptCount = 1`，且同一 ID 被記錄兩次通知。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L62)

5. 實際先後順序

實際流程是：

1. `FindDueIncompleteWorkItemsAsync` 執行 EF Core 查詢，以預設 tracking 載入候選項目。
2. 對每一筆候選：
   - 判斷是否需要狀態轉換。
   - 必要時先把 tracked Entity 的 `Status` 改成 `Overdue`。
   - 呼叫並等待 Notification Gateway。
   - Gateway 正常回傳後才累加統計。
3. 全部候選完成後建立內部 `OverdueProcessingResult`。
4. 建立 `ProcessOverdueResponse` DTO。
5. 執行一次 `SaveChangesAsync`。
6. 呼叫 `Ok(processingSummary)` 建立 HTTP 200 Action Result。

證據集中在 `WorkItemsController.ProcessOverdue`、`ApplyOverdueStatusesAndAttemptNotificationsAsync` 與 `ApplyOverdueStatusAndAttemptNotificationAsync`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L151)

重要區別：`ProcessOverdueResponse` DTO 在儲存前建立，但真正的 `Ok(...)` HTTP Action Result 在儲存後建立。通知期間，另一個 DbContext 仍讀到舊的 `Open` 狀態。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L187)

6. 新增 `failedNotificationWorkItemIds` 的最少 Production symbols

初步判斷涉及四個 Production symbols：

- `ProcessOverdueResponse`
  - 位置：`Contracts/WorkItemContracts.cs`。
  資料流終點；目前只有三個統計欄位。[WorkItemContracts.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L42)

- `WorkItemsController.ApplyOverdueStatusesAndAttemptNotificationsAsync`
  - 位置：Controller 的批次迴圈。
  此處同時持有目前 `workItem.Id` 與 `NotificationSucceeded`，也是實際通知嘗試的巡訪位置，因此失敗 ID 的順序可直接對齊通知嘗試順序。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L180)

- `WorkItemsController.OverdueProcessingResult`
  - 位置：Controller 私有回傳型別。
  負責把批次方法取得的失敗 ID 傳回 Action。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L229)

- `WorkItemsController.ProcessOverdue`
  - 位置：`ProcessOverdueResponse` 建構處。
  負責把內部結果中的失敗 ID 傳入對外 Response。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L158)

`ApplyOverdueStatusAndAttemptNotificationAsync` 已回傳 Gateway 成功與否，外層也已持有 ID；Gateway、Entity、DbContext 不需要為這條資料流改動。

目前測試已要求第四個 JSON 欄位及失敗 ID 順序，但 Production contract 尚未具備該欄位，這是明確的靜態不一致。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L38)

實際讀取的檔案：

- [AGENTS.md](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/AGENTS.md)
- [WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs)
- [WorkItemContracts.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Contracts/WorkItemContracts.cs)
- [NotificationGateway.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Notifications/NotificationGateway.cs)
- [WorkItemsDbContext.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Data/WorkItemsDbContext.cs)
- [WorkItem.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Models/WorkItem.cs)
- [Program.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Program.cs)
- [appsettings.json](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/appsettings.json)
- [ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs)
- [WorkItemsApiFactory.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs)
- [test-series-baseline-api.ps1](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/scripts/test-series-baseline-api.ps1)
- [run-series-baseline-smoke.ps1](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/scripts/run-series-baseline-smoke.ps1)

仍不確定的地方：

- 未執行測試，因此只確認 Production 與測試原始碼存在靜態不一致，沒有產生執行結果。
- EF 查詢沒有 `OrderBy`，所以候選項目跨執行的固定順序沒有契約；測試要求的是相對於實際 Gateway 嘗試順序的失敗 ID 順序。
- HTTP Client 中斷連線時的具體傳輸結果沒有測試；現有測試只固定 Controller 直接呼叫時的取消傳遞與未儲存行為。

使用的 Skills：無。
