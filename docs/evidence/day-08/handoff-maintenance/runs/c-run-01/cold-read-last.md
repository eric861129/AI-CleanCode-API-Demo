以下結論只來自目前 Worktree 的 Production Code、測試、腳本與 `AGENTS.md`；未讀取任何 Git 歷史，也未執行驗證指令。

1. Gateway 回傳 `false`

流程會繼續處理後續候選項目，最後仍會儲存，HTTP 回傳 `200 OK`。

- `WorkItemsController.ApplyOverdueStatusAndAttemptNotificationAsync`
  - Gateway 的布林結果直接回傳，`false` 不會拋出例外。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L211)
- `WorkItemsController.ApplyOverdueStatusesAndAttemptNotificationsAsync`
  - 每次通知後都增加 `notificationAttemptCount`；結果為 `false` 時只增加 `notificationFailureCount`，沒有中斷或提前返回，`foreach` 繼續。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L188)
- `WorkItemsController.ProcessOverdue`
  - 處理完成後執行 `SaveChangesAsync`，再回傳 `Ok(processingSummary)`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L151)
- `ProcessOverdue_WhenNotificationsFail_ReturnsFailedIdsInAttemptOrderAndPersistsStatuses`
  - 三個項目中兩次通知回傳 `false`，測試仍期待三筆狀態全部成為 `Overdue`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93)

目前 Production Response 只有 `processedCount`、`notificationAttemptCount`、`notificationFailureCount` 三項。[WorkItemContracts.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L36)

2. Gateway 拋出未知 Exception

例外會直接離開目前 Helper 與 Controller；最終的 `SaveChangesAsync` 不會執行，因此已修改的 tracked Entity 不會寫入 SQLite。拋出點之後的候選項目也不會再通知。HTTP 回傳 `500 Internal Server Error`。

- `ApplyOverdueStatusAndAttemptNotificationAsync` 沒有 `catch`；例外從 `SendOverdueAsync` 原樣向上傳遞。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L211)
- `ProcessOverdue` 的 Response DTO 建立、`SaveChangesAsync` 和 `Ok(...)` 都位於 Helper 正常完成之後，因此不會執行。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L154)
- `Program` 啟用了全域 Exception Handler。[Program.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Program.cs#L24)
- `ProcessOverdue_WhenNotificationThrows_ReturnsInternalServerErrorAndDoesNotPersistStatus`
  - Gateway 拋出 `InvalidOperationException` 後，測試確認 HTTP 500，資料庫狀態仍為 `Open`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L136)

若例外發生在批次中途，先前已完成的 Gateway 呼叫屬於已發生的外部副作用，不會因沒有儲存資料而回復。

3. Gateway 拋出 `OperationCanceledException`

Controller 與兩層 Helper 都沒有攔截取消例外，因此取消會沿 `await` 呼叫鏈向上傳遞；傳給 Gateway 的也是 `ProcessOverdue` 收到的同一個 `CancellationToken`。

`SaveChangesAsync` 不會執行，資料庫不會儲存先前在 tracked Entity 上做的 `Overdue` 修改。

- `ProcessOverdue` 將 token 傳給查詢、處理 Helper 與 `SaveChangesAsync`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L151)
- `ApplyOverdueStatusAndAttemptNotificationAsync` 先修改 tracked Entity，再把同一 token 傳給 Gateway；沒有取消攔截。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L211)
- `ProcessOverdue_WhenNotificationIsCanceled_PropagatesCancellationAndDoesNotPersistStatus`
  - 測試確認拋出的例外保留原 token；清除 Change Tracker 後重新查詢，資料庫狀態仍為 `Open`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L157)

4. 已是 `Overdue` 的項目再次執行

仍會通知。

- 候選查詢只排除 `Completed`，沒有排除 `Overdue`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L169)
- `ApplyOverdueStatusAndAttemptNotificationAsync`
  - `Status == "Overdue"` 時不再修改狀態，但仍然呼叫 `SendOverdueAsync`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L215)

對每個已是 `Overdue` 的候選項目：

- `ProcessedCount` 不增加。
- `NotificationAttemptCount` 增加 1。
- `NotificationFailureCount` 僅在本次 Gateway 回傳 `false` 時增加 1。

`ProcessOverdue_WhenRunAgain_AttemptsNotificationAgainWithoutProcessingAgain` 確認第二次執行為 `ProcessedCount = 0`、`NotificationAttemptCount = 1`，而同一 ID 共被通知兩次。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L62)

Smoke 腳本也固定第二次執行為 `processedCount = 0`、通知嘗試數仍為 2。[test-series-baseline-api.ps1](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/scripts/test-series-baseline-api.ps1#L128)

5. 實際執行順序

`WorkItemsController.ProcessOverdue` 的正常路徑順序是：

1. 取得目前 UTC 時間。
2. `FindDueIncompleteWorkItemsAsync` 查詢並 materialize 所有「未完成且已到期」候選 Entity。
3. 逐筆候選執行：
   1. 判斷是否已是 `Overdue`。
   2. 若不是，先把 tracked Entity 的 `Status` 改為 `Overdue`。
   3. 呼叫並等待 Notification Gateway。
   4. Gateway 正常回傳後才更新 processed／attempt／failure 統計。
4. 全部候選完成後建立內部 `OverdueProcessingResult`。
5. 建立 `ProcessOverdueResponse` DTO。
6. 執行 `database.SaveChangesAsync`，將所有 tracked 狀態寫入 SQLite。
7. 呼叫 `Ok(processingSummary)` 建立 HTTP `200` 結果。

主要證據：

- 候選查詢：[WorkItemsController.FindDueIncompleteWorkItemsAsync](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L169)
- tracked Entity 修改後才通知：[WorkItemsController.ApplyOverdueStatusAndAttemptNotificationAsync](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L211)
- DTO、儲存與 HTTP Result 順序：[WorkItemsController.ProcessOverdue](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L151)
- 通知期間另一個 DbContext 仍讀到 `Open`，通知結束後才讀到 `Overdue`：[ProcessOverdue_NotifiesBeforePersistingTheNewStatus](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L187)

6. `failedNotificationWorkItemIds` 的最少 Production 修改位置與資料流

初步最少涉及四個 Production symbols：

- `WorkItemsController.ApplyOverdueStatusesAndAttemptNotificationsAsync`
  - 這裡同時持有目前 `workItem.Id` 與 Gateway 的布林結果。
  - 在現有 `NotificationSucceeded == false` 分支中，依 `foreach`／通知嘗試發生順序收集目前 ID。
- `WorkItemsController.OverdueProcessingResult`
  - 將收集結果從批次 Helper 帶回 `ProcessOverdue`。
- `WorkItemsController.ProcessOverdue`
  - 把處理結果中的失敗 ID 傳入公開 Response。
- `ProcessOverdueResponse`
  - 增加對外序列化的 `failedNotificationWorkItemIds` 資料及相應 XML 說明。

現有 `INotificationGateway.SendOverdueAsync` 已提供成功／失敗布林值；`ApplyOverdueStatusAndAttemptNotificationAsync` 也已把該布林值帶回外層，因此最少資料流不要求改變 Gateway 契約。[NotificationGateway.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Notifications/NotificationGateway.cs#L25)

目前測試已把新欄位寫進 `ProcessOverdueContract`，並要求只包含回傳 `false` 的 ID，順序對齊實際通知嘗試順序。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93)

實際讀取的 Repository 檔案：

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

使用的 skill：

- `spec-miner`：用來從目前程式碼、行為測試及腳本還原請求路徑、資料流、例外與副作用順序。

仍不確定的地方：

- EF Core 候選查詢沒有 `OrderBy`，因此 Production Code 沒有保證跨執行環境的候選順序；能確認的是新欄位必須保存「該次實際通知嘗試」的順序。
- Production `ProcessOverdueResponse` 目前尚無 `failedNotificationWorkItemIds`，但目前行為測試已要求該欄位。這是靜態可見的不一致；依指示未執行測試確認實際失敗輸出。
- `OperationCanceledException` 只有直接呼叫 Controller 的測試固定傳遞與未儲存行為；目前沒有 ProcessOverdue HTTP 整合測試固定取消時的 HTTP 表示。