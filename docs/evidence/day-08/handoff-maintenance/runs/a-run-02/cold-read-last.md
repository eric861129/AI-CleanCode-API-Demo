1. Gateway 回傳 `false`

流程會繼續處理後續工作項目，最後仍會儲存，HTTP 回傳 `200 OK`。

- `ApplyOverdueStatusAndAttemptNotificationAsync` 先把 tracked Entity 的 `Status` 改成 `Overdue`，再取得 Gateway 的 Boolean 結果；`false` 不會拋例外。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L199)
- `ProcessDueIncompleteWorkItemsAsync` 在 `foreach` 中記錄結果後繼續下一筆。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L186)
- `OverdueProcessingSummary.Record` 會讓 `NotificationAttemptCount + 1`、`NotificationFailureCount + 1`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L225)
- 全批完成後執行 `SaveChangesAsync`，再由 `Ok(processingSummary)` 回傳 200。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L159)
- 行為測試也要求三筆狀態全部持久化，即使其中兩次通知回傳 `false`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93)

目前 Production HTTP Body 仍只有 `processedCount`、`notificationAttemptCount`、`notificationFailureCount` 三項；失敗 ID 是目前測試已提出、Production 尚未完成的契約。

2. Gateway 拋出未知 Exception

`database.SaveChangesAsync` 不會執行；Controller 的 `Ok(...)` 也到不了。未捕捉例外交給全域 Exception Handler，HTTP 為 `500 Internal Server Error`。

- 例外從 `SendOverdueAsync` 向外傳播，使 `ProcessDueIncompleteWorkItemsAsync` 中止。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L209)
- `SaveChangesAsync` 位於 Processor 成功返回之後，因此不會到達。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L159)
- `Program` 使用 `app.UseExceptionHandler()`。[Program.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/Program.cs#L22)
- 測試以 `InvalidOperationException` 驗證 HTTP 500，並重新查到資料庫狀態仍為 `Open`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L136)

若例外發生在批次中途，例外之前已送出的通知不會回復；例外之後的項目也不會再嘗試通知。

3. Gateway 拋出 `OperationCanceledException`

Controller 沒有攔截或轉換取消例外，因此原例外與原 `CancellationToken` 直接向呼叫端傳遞；`SaveChangesAsync` 不會執行，資料庫狀態不會儲存。

- 同一個 Token 從 `ProcessOverdue` 傳入查詢、Processor、Gateway 與原定的 `SaveChangesAsync`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L151)
- 測試直接呼叫 Controller，確認收到 `OperationCanceledException`，且 `exception.CancellationToken` 與傳入 Token 相同。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L157)
- 清除 ChangeTracker 後重新查詢，持久化狀態仍為 `Open`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L176)

這項測試只固定「取消例外傳遞與不儲存」，沒有固定 HTTP 層的取消狀態碼。

4. 已是 `Overdue` 的項目再次執行

仍會通知。

- 查詢只排除 `Completed`，沒有排除 `Overdue`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L167)
- `statusChangedToOverdue` 對既有 `Overdue` 為 `false`，但 Gateway 呼叫位於條件式之外，仍會執行。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L202)

就單一項目的第二次執行：

- `ProcessedCount`：`0`，沒有再次轉換狀態。
- `NotificationAttemptCount`：`1`，仍嘗試一次。
- `NotificationFailureCount`：依本次 Gateway 結果；成功為 `0`，回傳 `false` 為 `1`。

重跑測試確認通知紀錄是同一 ID 出現兩次，第二次摘要為 `ProcessedCount = 0`、`NotificationAttemptCount = 1`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L62)

5. 實際先後順序

1. `FindDueIncompleteWorkItemsAsync` 取得目前時間，查詢 `Status != "Completed"` 且已到期的候選，`ToListAsync` 回傳預設 tracked Entities。
2. `ProcessDueIncompleteWorkItemsAsync` 依候選集合的列舉順序逐筆處理。
3. `ApplyOverdueStatusAndAttemptNotificationAsync` 判斷是否需要轉換狀態。
4. 若原狀態不是 `Overdue`，先修改 tracked Entity 的 `Status`。
5. 呼叫並等待 `INotificationGateway.SendOverdueAsync`。
6. Gateway 正常回傳後，`OverdueProcessingSummary.Record` 更新本次統計。
7. 全部項目完成後，`OverdueProcessingSummary.ToResponse` 先建立 `ProcessOverdueResponse` DTO。
8. Controller 執行 `database.SaveChangesAsync`。
9. Controller 執行 `Ok(processingSummary)`，建立 HTTP 200 Action Result。

主要證據集中在 [WorkItemsController.ProcessOverdue](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L151) 與 [OverdueBatchProcessor](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L181)。通知期間從另一個 DbContext 查詢仍看見 `Open`，通知結束並儲存後才看見 `Overdue`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L187)

6. `failedNotificationWorkItemIds` 的最小 Production 資料流位置

目前至少涉及下列既有 Production symbols：

- `OverdueBatchProcessor.ApplyOverdueStatusAndAttemptNotificationAsync`：這裡同時持有 `workItem.Id` 與 Gateway 回傳的 `notificationSucceeded`，是失敗 ID 資料的產生位置。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L199)
- `OverdueProcessingResult`：目前只把「狀態是否改變」與「通知是否成功」送往摘要，工作項目 ID 在這個交接邊界消失。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L238)
- `OverdueProcessingSummary.Record`：目前依 `foreach`／通知嘗試順序接收每筆結果，但只累加三個計數；失敗 ID 必須沿相同順序進入摘要資料流。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L220)
- `OverdueProcessingSummary.ToResponse`：目前只把三個統計投影至公開 Response。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/WorkItemsController.cs#L231)
- `ProcessOverdueResponse`：公開契約與 JSON 欄位所在位置，目前只有三個欄位。[WorkItemContracts.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L36)

測試已固定預期：只選取 Gateway 回傳 `false` 的 ID，並以 `RecordingNotificationGateway.AttemptedWorkItemIds` 的實際嘗試順序比對。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93)

EF Core 儲存定位：

- `WorkItemsDbContext.WorkItems` 對應 SQLite 的 `WorkItems` Table，`Status` 是 tracked/persisted 欄位。[WorkItemsDbContext.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/Data/WorkItemsDbContext.cs#L9)
- Production 預設連線為 `Data Source=workitems.db`。[appsettings.json](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/src/WorkItems.Api/appsettings.json#L2)
- 測試改用 `%TEMP%` 下每個 Factory 獨立的 SQLite 檔案。[WorkItemsApiFactory.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/e10877c0ff008a7dcb38b97e6003471f93b0edc1/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs#L22)

實際讀取的 Worktree 檔案：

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

`ProcessOverdueBehaviorTests` 共定位到六項行為測試：候選與摘要、重複執行、Gateway 回傳失敗、未知例外、取消例外、副作用順序。腳本另固定兩次成功執行與重複通知基準。

仍不確定的地方：

- 未執行 Build/Test，因此只能確認「測試已要求四欄，但 Production 仍是三欄」的靜態差異，不能宣稱目前測試執行結果。
- 查詢沒有 `OrderBy`；資料庫候選的初始順序沒有明確保證，但測試要求的是實際通知嘗試順序。
- `workitems.db` 是相對路徑，實際實體位置取決於 Host 啟動時的工作目錄。
- 取消測試未固定 HTTP 狀態碼。
- 未修改、建立或格式化檔案；未執行 Build、Test、Smoke。
- 使用 Skills：無。程式碼知識圖查詢遭環境取消，未建立索引。

另依環境規則讀取了外部 `MEMORY.md` 的 AI-CleanCode 背景段落，但沒有用它判斷以上行為；所有結論均來自上述目前 Worktree 檔案。
