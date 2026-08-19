冷讀完成。未修改或建立檔案，未讀 Git 歷史，也未執行 Build、Test、Format 或 Smoke。

## 定位結果

- Endpoint：[`WorkItemsController.ProcessOverdue`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L149)，Route 為 `POST /api/work-items/process-overdue`。
- Response：[`ProcessOverdueResponse`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L42)，目前只有三個計數欄位。
- Gateway：[`INotificationGateway.SendOverdueAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/Notifications/NotificationGateway.cs#L25)，Production 實作為 [`DemoNotificationGateway`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/Notifications/NotificationGateway.cs#L38)。
- EF Core：[`WorkItemsDbContext`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/Data/WorkItemsDbContext.cs#L9)，`WorkItems` 對應 SQLite 的 `WorkItems` table。
- 預設資料庫：[`appsettings.json`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/appsettings.json#L2) 使用 `Data Source=workitems.db`；整合測試使用 temp SQLite，Smoke 則覆寫成 `artifacts\runtime\series-baseline-smoke-*.db`。
- 行為測試：[`ProcessOverdueBehaviorTests`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L12) 共六個 `[Fact]`，全部已讀。

## 1. Gateway 回傳 `false`

流程會繼續，也會儲存，HTTP 回傳 `200 OK`。

- [`ApplyOverdueStatusAndAttemptNotificationAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L199)：Gateway 的 `false` 被保存為 `notificationSucceeded`，隨後仍建立 `OverdueProcessingResult`。
- [`OverdueProcessingSummary.Record`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L225)：通知嘗試數加一、失敗數加一，迴圈繼續處理下一筆。
- [`ProcessOverdue`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L161)：註解與程式碼都明訂通知失敗仍執行 `SaveChangesAsync`，最後 `Ok(processingSummary)`。
- [`ProcessOverdue_WhenNotificationsFail_ReturnsFailedIdsInAttemptOrderAndPersistsStatuses`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93)：測試要求三筆狀態都持久化為 `Overdue`，並回報兩次通知失敗。

目前 Production HTTP body 只有 `processedCount`、`notificationAttemptCount`、`notificationFailureCount`。

## 2. Gateway 拋出未知 Exception

`database.SaveChangesAsync` 不會執行；該筆已改動的 tracked Entity 不會持久化。例外後面的工作項目也不會再收到通知。HTTP 結果為 `500 Internal Server Error`。

- [`ApplyOverdueStatusAndAttemptNotificationAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L202)：先把 tracked Entity 改成 `Overdue`，再 `await SendOverdueAsync`，周圍沒有 `catch`。
- 例外會直接離開 processor，因此到不了 [`SaveChangesAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L162)。
- [`Program`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/Program.cs#L24) 啟用 `UseExceptionHandler()`。
- [`ProcessOverdue_WhenNotificationThrows_ReturnsInternalServerErrorAndDoesNotPersistStatus`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L136)：實際契約斷言為 HTTP 500，重新讀取資料庫仍是 `Open`。

## 3. Gateway 拋出 `OperationCanceledException`

`OperationCanceledException` 會原樣沿著 `ApplyOverdueStatusAndAttemptNotificationAsync`、`ProcessDueIncompleteWorkItemsAsync`、`ProcessOverdue` 傳回呼叫端，沒有被攔截或轉換；`SaveChangesAsync` 不會執行，資料不會儲存。

- [`ProcessOverdue_WhenNotificationIsCanceled_PropagatesCancellationAndDoesNotPersistStatus`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L157)：直接呼叫 Controller，斷言收到 `OperationCanceledException`。
- 同一測試在 [line 176](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L176) 確認傳回的 `CancellationToken` 與輸入相同。
- 清除 ChangeTracker 後重新查詢，狀態仍為 `Open`，證據在 [line 177](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L177)。

目前測試只固定 Controller 層的取消傳遞，沒有固定透過 HTTP Server 時的狀態碼。

## 4. 已是 `Overdue` 再次執行

仍會通知。

- [`FindDueIncompleteWorkItemsAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L167)：條件只排除 `Completed` 並檢查到期時間，沒有排除 `Overdue`。
- [`ApplyOverdueStatusAndAttemptNotificationAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L202)：已是 `Overdue` 時不再修改狀態，但仍呼叫 Gateway。

該筆對統計的影響：

- `ProcessedCount` 不增加。
- `NotificationAttemptCount` 增加一。
- Gateway 回傳 `false` 時，`NotificationFailureCount` 增加一；回傳 `true` 時不增加。

[`ProcessOverdue_WhenRunAgain_AttemptsNotificationAgainWithoutProcessingAgain`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L62) 確認第二次執行為 `ProcessedCount = 0`、`NotificationAttemptCount = 1`，同一 ID 被記錄兩次。

## 5. 實際先後順序

1. [`FindDueIncompleteWorkItemsAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L167) 取得目前時間，執行 EF Core tracked query，將全部到期且未完成項目載入 `List<WorkItem>`。
2. [`ProcessDueIncompleteWorkItemsAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L186) 依查詢結果的列舉順序逐筆處理。
3. 對每一筆先判斷狀態；需要時將 tracked Entity 的 `Status` 改為 `Overdue`。
4. 接著呼叫並等待 `INotificationGateway.SendOverdueAsync`。
5. Gateway 正常回傳 Boolean 後，建立單筆結果並更新摘要。
6. 全部項目完成後，[`OverdueProcessingSummary.ToResponse`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L231) 先建立 `ProcessOverdueResponse` DTO。
7. 回到 Controller，執行 [`database.SaveChangesAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L162)。
8. 儲存成功後，才由 [`Ok(processingSummary)`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L164) 建立 HTTP 200 結果。

[`ProcessOverdue_NotifiesBeforePersistingTheNewStatus`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L187) 在 Gateway 執行期間另開 DbContext 查詢，看到的持久化狀態仍為 `Open`，之後才變成 `Overdue`。

## 6. `failedNotificationWorkItemIds` 的最小 Production 影響位置

初步判斷至少會碰到三個 Production symbols：

- [`ProcessOverdueResponse`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L42)：對外 Response 契約目前沒有工作項目 ID 集合。
- [`OverdueBatchProcessor.ProcessDueIncompleteWorkItemsAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L186)：這個迴圈同時握有當次嘗試的 `workItem.Id` 與 Gateway 回傳結果，是 ID 進入摘要資料流的位置。
- [`OverdueProcessingSummary`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L220)：`Record` 目前只累加計數，會遺失 ID；`ToResponse` 目前也只傳送三個計數。ID 必須在 `NotificationSucceeded == false` 時進入摘要，並沿著迴圈執行順序流到 Response。

這條資料流不要求改動 Gateway、EF Core query、DbContext 或 `ProcessOverdue` 的儲存順序。

靜態現況有明確落差：[`ProcessOverdueContract`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L258) 已包含 `FailedNotificationWorkItemIds`，Production record 尚未包含。測試以 [`RecordingNotificationGateway.AttemptedWorkItemIds`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs#L108) 的實際嘗試順序建立預期值。

## 實際讀取的 Repository 檔案

- `AGENTS.md`
- `src/WorkItems.Api/WorkItemsController.cs`
- `src/WorkItems.Api/Contracts/WorkItemContracts.cs`
- `src/WorkItems.Api/Notifications/NotificationGateway.cs`
- `src/WorkItems.Api/Data/WorkItemsDbContext.cs`
- `src/WorkItems.Api/Models/WorkItem.cs`
- `src/WorkItems.Api/Program.cs`
- `src/WorkItems.Api/appsettings.json`
- `tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs`
- `tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs`
- `scripts/test-series-baseline-api.ps1`
- `scripts/run-series-baseline-smoke.ps1`

## 仍不確定的地方

- [`FindDueIncompleteWorkItemsAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L173) 沒有 `OrderBy`，所以資料庫查詢結果沒有明訂依 ID、到期時間或建立時間排序。可以保留「實際通知嘗試順序」，但目前程式沒有固定跨執行的查詢排序。
- `OperationCanceledException` 只有直接呼叫 Controller 的測試，沒有 HTTP 層取消結果的契約。
- Production 與測試對 `failedNotificationWorkItemIds` 的契約尚未一致；本回合未執行測試，因此沒有用執行結果判定狀態。

使用的 SKILL：`i-have-adhd-zh-tw`。