## 定位結果

- Route：`WorkItemsController.ProcessOverdue`，`POST /api/work-items/process-overdue`。
- Response：`ProcessOverdueResponse`，目前只有三個統計欄位。
- Gateway：`INotificationGateway.SendOverdueAsync`；Production 實作為 `DemoNotificationGateway`。
- EF Core：`WorkItemsDbContext.WorkItems` 對應 SQLite `WorkItems` table。Production 預設資料來源為 `workitems.db`；測試使用獨立暫存 `.db`。
- ProcessOverdue 行為測試：共六個，集中於 `ProcessOverdueBehaviorTests`。

### 1. Gateway 回傳 `false`

流程會繼續，最後也會儲存，HTTP 回傳 `200 OK`。

- `WorkItemsController.ProcessDueIncompleteWorkItemsAsync`：`false` 只讓 `notificationFailureCount++`，沒有 `return` 或 `throw`，所以繼續下一個項目。[WorkItemsController.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L193>)
- `WorkItemsController.ProcessOverdue`：全部處理完成後仍呼叫 `SaveChangesAsync`，再回傳 `Ok(processingSummary)`。[WorkItemsController.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L159>)
- `ProcessOverdue_WhenNotificationsFail_ReturnsFailedIdsInAttemptOrderAndPersistsStatuses`：三個項目全部持久化為 `Overdue`，其中兩次失敗。[ProcessOverdueBehaviorTests.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93>)

目前 Production HTTP body 只有 `processedCount`、`notificationAttemptCount`、`notificationFailureCount`。

### 2. Gateway 拋出未知 Exception

`SaveChangesAsync` 不會執行；後續項目的通知及 HTTP Response 建立也不會執行。例外傳到 ASP.NET Core exception handler，HTTP 為 `500 Internal Server Error`。

- `ProcessDueIncompleteWorkItemsAsync` 沒有捕捉 `SendOverdueAsync` 的例外；例外發生點位於計數及方法回傳之前。[WorkItemsController.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L193>)
- 外層 `SaveChangesAsync` 位於 helper 完成之後，因此不會到達。[WorkItemsController.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L154>)
- `Program` 啟用了 `UseExceptionHandler()`。[Program.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Program.cs#L24>)
- `ProcessOverdue_WhenNotificationThrows_ReturnsInternalServerErrorAndDoesNotPersistStatus` 驗證 HTTP 500，重新讀取資料仍是 `Open`。[ProcessOverdueBehaviorTests.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L136>)

注意：例外前 Entity 的記憶體狀態可能已改為 `Overdue`，但沒有持久化。

### 3. Gateway 拋出 `OperationCanceledException`

Controller 沒有攔截或轉換取消例外，因此原樣向呼叫端傳遞；`SaveChangesAsync` 不會執行，資料庫狀態不會儲存。

- 相同的未捕捉 `await notificationGateway.SendOverdueAsync(...)` 路徑。[WorkItemsController.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L193>)
- Production Gateway 也直接呼叫 `cancellationToken.ThrowIfCancellationRequested()`。[NotificationGateway.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Notifications/NotificationGateway.cs#L44>)
- `ProcessOverdue_WhenNotificationIsCanceled_PropagatesCancellationAndDoesNotPersistStatus` 直接呼叫 Controller，驗證例外攜帶相同 Token；清除 ChangeTracker 後重新查詢仍為 `Open`。[ProcessOverdueBehaviorTests.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L157>)

### 4. 已是 `Overdue` 的項目再次執行

仍會通知。

- 查詢只排除 `Completed`，沒有排除 `Overdue`。[WorkItemsController.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L165>)
- `RequiresOverdueStatusChange` 對 `Overdue` 回傳 `false`，因此不修改狀態，也不增加 `ProcessedCount`。[WorkItemsController.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L211>)
- 通知呼叫位於該條件式之外，所以 `NotificationAttemptCount` 仍增加；若 Gateway 回傳 `false`，`NotificationFailureCount` 也增加。
- 統計每次呼叫重新計算，不是跨次累加。
- 重跑測試驗證第一次與第二次各通知一次；第二次 `ProcessedCount` 為 0。[ProcessOverdueBehaviorTests.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L62>)

### 5. 實際順序

1. `FindDueIncompleteWorkItemsAsync` 取得目前時間，查詢並 materialize 所有「已到期且非 Completed」候選 tracked Entity。
2. 逐一進入 `ProcessDueIncompleteWorkItemsAsync`。
3. 若目前不是 `Overdue`，先修改 tracked Entity 的 `Status`，再增加 `ProcessedCount`。
4. 呼叫並等待 Notification Gateway。
5. Gateway 正常回傳後，增加通知嘗試數；若為 `false`，再增加失敗數。
6. 所有候選處理完畢後，建立 `ProcessOverdueResponse` DTO。
7. 回到 `ProcessOverdue`，執行 `SaveChangesAsync`。
8. 最後以 `Ok(processingSummary)` 建立 HTTP `200` Response。

短證據：

- 查詢：[WorkItemsController.FindDueIncompleteWorkItemsAsync](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L165>)
- 修改、通知、統計與 DTO：[WorkItemsController.ProcessDueIncompleteWorkItemsAsync](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L176>)
- 儲存及 HTTP Response：[WorkItemsController.ProcessOverdue](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L151>)
- 通知發生時資料庫仍為 `Open` 的測試：[ProcessOverdueBehaviorTests.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L187>)

### 6. 新增 `failedNotificationWorkItemIds` 的最少 Production symbols

靜態資料流顯示最少涉及兩個 Production symbols：

- `WorkItems.Api.Contracts.ProcessOverdueResponse`
  - 位置：[WorkItemContracts.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L36>)
  資料流：Response contract 需要承接失敗通知的工作項目 ID。

- `WorkItemsController.ProcessDueIncompleteWorkItemsAsync`
  - 位置：[WorkItemsController.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L176>)
  資料流：這裡同時持有目前 `workItem.Id` 與 Gateway 回傳的 `notificationSucceeded`；只有 `false` 分支符合收集條件，最後也由此處建立 `ProcessOverdueResponse`。

`WorkItemsController.ProcessOverdue` 目前只是接收完整摘要、儲存 Entity、再交給 `Ok`，靜態資料流上不需要額外轉換。Gateway、Entity 與 DbContext 也沒有新增該回應資料所需的 Production 變更點。

測試端已經描述預期資料流：

- `RecordingNotificationGateway.SendOverdueAsync` 在呼叫 handler 前按嘗試順序記錄 ID。[WorkItemsApiFactory.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs#L111>)
- 失敗 ID 預期依實際嘗試序列排列。[ProcessOverdueBehaviorTests.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L121>)

## 實際讀取的檔案

- [AGENTS.md](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/AGENTS.md>)
- [WorkItemsController.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs>)
- [WorkItemContracts.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Contracts/WorkItemContracts.cs>)
- [NotificationGateway.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Notifications/NotificationGateway.cs>)
- [WorkItemsDbContext.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Data/WorkItemsDbContext.cs>)
- [WorkItem.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Models/WorkItem.cs>)
- [Program.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Program.cs>)
- [appsettings.json](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/appsettings.json>)
- [ProcessOverdueBehaviorTests.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs>)
- [WorkItemsApiFactory.cs](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs>)
- [test-series-baseline-api.ps1](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/scripts/test-series-baseline-api.ps1>)
- [run-series-baseline-smoke.ps1](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/scripts/run-series-baseline-smoke.ps1>)

## 仍不確定的地方

- Production `ProcessOverdueResponse` 只有三個欄位，但目前測試已要求第四個 `failedNotificationWorkItemIds`；兩者靜態證據不一致。因本回合禁止執行測試，未確認當前測試執行結果。
- 候選查詢沒有 `OrderBy`，因此資料庫 materialize 的候選順序沒有明確排序保證；能確認的只有失敗 ID 必須跟隨實際通知嘗試順序。
- 未知 Exception 的測試只覆蓋單一項目；多項目情境下，可由控制流程確認例外前可能已有通知嘗試，但整批 `SaveChangesAsync` 仍不會執行。
- 取消測試採直接呼叫 Controller，只確認例外及資料持久化；沒有定義經 HTTP pipeline 時的回應狀態或 body。

本回合使用 Skills：無。沒有修改、建立或格式化檔案，也沒有執行 Build、Test 或 Smoke。
