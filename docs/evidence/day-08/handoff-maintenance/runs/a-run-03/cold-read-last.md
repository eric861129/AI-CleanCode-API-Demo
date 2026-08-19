以下結論只來自目前 Worktree 的程式碼、測試與腳本，未讀取 Git 歷史，也未執行 Build、Test 或 Smoke。

1. Gateway 回傳 `false`

流程會繼續，狀態仍會儲存，HTTP 回傳 `200 OK`。

- `WorkItemsController.OverdueBatchProcessor.ApplyOverdueStatusAndAttemptNotificationAsync` 先把狀態改為 `"Overdue"`，再等待 `SendOverdueAsync`；`false` 只被包進結果，不會拋例外或中斷流程。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L199)
- `OverdueProcessingSummary.Record` 將通知失敗數加一，接著 `foreach` 繼續處理下一筆。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L225)
- 全部處理完後仍執行 `database.SaveChangesAsync`，再回傳 `Ok(processingSummary)`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L161)
- `ProcessOverdue_WhenNotificationsFail_ReturnsFailedIdsInAttemptOrderAndPersistsStatuses` 驗證三筆狀態皆持久化為 `Overdue`，包含 Gateway 回傳 `false` 的兩筆。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93)

目前 Production `ProcessOverdueResponse` 只有三個統計欄位，尚無失敗 ID 欄位。[WorkItemContracts.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L42)

2. Gateway 拋出未知 Exception

`SaveChangesAsync` 不會執行；例外後面的工作項目也不會再嘗試通知。HTTP 結果是 `500 Internal Server Error`。

- 例外發生在 `ApplyOverdueStatusAndAttemptNotificationAsync` 的 `await SendOverdueAsync`；程式沒有 catch，因此不會回到 `summary.Record`，批次與 Controller action 都直接中止。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L209)
- 唯一的 `SaveChangesAsync` 位於整批通知完成之後，所以本批次所有尚未儲存的 tracked changes 都不會持久化；先前已送出的通知則無法回復。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L159)
- 應用程式配置了 `UseExceptionHandler()`。[Program.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/Program.cs#L24)
- `ProcessOverdue_WhenNotificationThrows_ReturnsInternalServerErrorAndDoesNotPersistStatus` 明確驗證 HTTP 500，且資料庫狀態仍是 `"Open"`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L136)

3. Gateway 拋出 `OperationCanceledException`

取消不會被轉換或攔截，會以同一個 `CancellationToken` 向上傳出；資料不會儲存。

- action 的 token 先傳給查詢，再交給 `OverdueBatchProcessor`，最後原樣傳給 `INotificationGateway.SendOverdueAsync`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L151)
- Gateway 的 `OperationCanceledException` 沒有 catch；因此後面的 `SaveChangesAsync` 不會執行。
- `ProcessOverdue_WhenNotificationIsCanceled_PropagatesCancellationAndDoesNotPersistStatus` 驗證拋出的 `CancellationToken` 與輸入 token 相同；清除 ChangeTracker 後重新讀取，狀態仍為 `"Open"`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L157)

要注意：tracked Entity 在通知前已暫時改成 `"Overdue"`，但因未呼叫 `SaveChangesAsync`，資料庫沒有改變。

4. 已是 `Overdue` 再次執行

仍會通知。

- `FindDueIncompleteWorkItemsAsync` 只排除 `"Completed"`，沒有排除 `"Overdue"`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L167)
- 已是 `Overdue` 時，`statusChangedToOverdue` 為 `false`，不再修改狀態，但 Gateway 呼叫不受此條件限制。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L202)

每筆再次處理的統計變化：

- `ProcessedCount`：不增加。
- `NotificationAttemptCount`：增加 1。
- `NotificationFailureCount`：Gateway 回傳 `false` 時增加 1；回傳 `true` 時不變。

`ProcessOverdue_WhenRunAgain_AttemptsNotificationAgainWithoutProcessingAgain` 驗證第二次執行為 `ProcessedCount = 0`、`NotificationAttemptCount = 1`，同一 ID 共被通知兩次。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L62)

5. 實際執行順序

1. `WorkItemsController.FindDueIncompleteWorkItemsAsync` 取得目前時間，查詢「未完成且已到期」的 tracked entities，並以 `ToListAsync` 完整載入。
2. `OverdueBatchProcessor.ProcessDueIncompleteWorkItemsAsync` 依清單順序逐筆處理。
3. 對目前工作項目判斷狀態是否需要改變。
4. 若不是 `Overdue`，先修改 tracked Entity 的 `Status`。
5. 呼叫並等待 Notification Gateway。
6. Gateway 正常回傳後，更新本次統計。
7. 重複第 3～6 步，直到所有工作項目完成。
8. `OverdueProcessingSummary.ToResponse` 先建立 `ProcessOverdueResponse` DTO。
9. Controller 執行 `database.SaveChangesAsync`。
10. Controller 執行 `Ok(processingSummary)`，建立 HTTP 200 response。

主要證據在 `ProcessOverdue`、`ProcessDueIncompleteWorkItemsAsync` 與 `ApplyOverdueStatusAndAttemptNotificationAsync`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L151)

查詢沒有 `OrderBy`，因此資料庫候選項目的起始順序沒有明確契約；目前只能保證通知嘗試依該次 materialized list 的逐筆處理順序發生。

6. 新增 `failedNotificationWorkItemIds` 的最少 Production 修改位置

依現有資料流，最少會涉及：

- `Contracts/WorkItemContracts.cs` 的 `ProcessOverdueResponse`：增加對外輸出欄位與文件說明。
- `WorkItemsController.OverdueBatchProcessor.ProcessDueIncompleteWorkItemsAsync`：這裡同時持有目前的 `workItem.Id` 與該次通知結果，也是依通知嘗試順序逐筆經過的位置。
- `WorkItemsController.OverdueProcessingSummary`：
  - `Record` 必須讓 Gateway 回傳 `false` 時的 ID 隨統計一起留下，且沿用逐筆呼叫順序。
  - `ToResponse` 必須將所保留的 ID 傳入 `ProcessOverdueResponse`。

就目前資料流看，`INotificationGateway.SendOverdueAsync`、`DemoNotificationGateway`、`WorkItemsDbContext`、`WorkItem` 與候選查詢不需要改變：ID 已在處理迴圈中，Gateway 的 `bool` 結果也已回到同一位置。

實際讀取的 Worktree 檔案：

- `AGENTS.md`
- `src/WorkItems.Api/WorkItemsController.cs`
- `src/WorkItems.Api/Contracts/WorkItemContracts.cs`
- `src/WorkItems.Api/Notifications/NotificationGateway.cs`
- `src/WorkItems.Api/Data/WorkItemsDbContext.cs`
- `src/WorkItems.Api/Models/WorkItem.cs`
- `src/WorkItems.Api/Program.cs`
- `tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs`
- `tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs`
- `scripts/test-series-baseline-api.ps1`

`ProcessOverdueBehaviorTests` 內六個行為測試均已讀取：一般批次、重跑、Gateway 回傳失敗、未知例外、取消，以及通知先於持久化。

仍不確定的地方：

- 候選查詢沒有排序，因此跨資料庫執行的固定 ID 順序沒有證據；只能依「實際通知嘗試順序」收集。
- 未知 Exception 的 HTTP response body 沒有測試；目前只確認 status code 為 500。
- `OperationCanceledException` 測試是直接呼叫 Controller，只確認例外與資料狀態；經 HTTP pipeline 時的 status code 沒有現有測試證據。
- Production response 與目前測試期待不一致，但依指示未執行 Build/Test，因此不宣稱實際驗證結果。

使用的 skill：`csharp-developer`。其 ASP.NET Core／EF Core參考內容只用來校對 framework 語意，以上行為判斷仍完全以 Worktree 證據為準。