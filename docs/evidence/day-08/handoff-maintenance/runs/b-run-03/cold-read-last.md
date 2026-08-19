已完成冷讀；未修改、建立或格式化檔案，也未執行 Build、Test、Smoke 或讀取 Git 歷史。

1. Gateway 回傳 `false`

流程會繼續處理下一筆，也會儲存狀態，HTTP 回傳 `200 OK`。

- `WorkItemsController.ProcessDueIncompleteWorkItemsAsync`：`false` 只讓 `notificationFailureCount++`，沒有 `return` 或 `throw`，迴圈繼續。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L193)
- `WorkItemsController.ProcessOverdue`：處理完後仍執行 `SaveChangesAsync`，再回傳 `Ok(processingSummary)`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L154)
- `ProcessOverdue_WhenNotificationsFail_ReturnsFailedIdsInAttemptOrderAndPersistsStatuses`：測試預期三筆都成為 `Overdue`，失敗數為 2。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93)

2. Gateway 拋出未知 Exception

`SaveChangesAsync` 不會執行；Exception 向上傳遞，由全域 Exception Handler 轉成 HTTP `500 Internal Server Error`。

- `ProcessDueIncompleteWorkItemsAsync`：Exception 發生在等待 `SendOverdueAsync`，沒有 catch；該筆後面的嘗試與失敗統計也不會執行。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L193)
- `ProcessOverdue`：唯一的 `SaveChangesAsync` 位於整批通知之後，因此例外會直接跳過它。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L159)
- `Program`：啟用 `UseExceptionHandler()`。[Program.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Program.cs#L24)
- `ProcessOverdue_WhenNotificationThrows_ReturnsInternalServerErrorAndDoesNotPersistStatus`：斷言 HTTP 500，資料庫狀態仍為 `Open`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L136)

若前面已有候選完成通知，那些通知副作用已發生；但由於整批只有最後一次儲存，tracked 狀態不會在這次呼叫中提交。

3. Gateway 拋出 `OperationCanceledException`

Controller 沒有攔截或轉換取消；原本的 `OperationCanceledException` 與其 `CancellationToken` 直接向呼叫端傳遞。`SaveChangesAsync` 不會執行，資料不會儲存。

- `INotificationGateway.SendOverdueAsync` 接受並向下傳遞同一個 token。[NotificationGateway.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Notifications/NotificationGateway.cs#L25)
- `DemoNotificationGateway.SendOverdueAsync` 以 `ThrowIfCancellationRequested()` 傳遞取消。[NotificationGateway.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Notifications/NotificationGateway.cs#L44)
- `ProcessOverdue_WhenNotificationIsCanceled_PropagatesCancellationAndDoesNotPersistStatus`：直接呼叫 Controller，斷言收到相同 token，清除 ChangeTracker 後讀回仍為 `Open`。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L157)

目前測試沒有替這個取消情境固定 HTTP Status Code；它只固定 Controller 層的取消傳遞。

4. 已是 `Overdue` 再次執行

仍會通知。

- `FindDueIncompleteWorkItemsAsync` 只排除 `Completed`，不排除 `Overdue`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L165)
- `RequiresOverdueStatusChange` 對既有 `Overdue` 回傳 `false`，因此不再修改狀態，也不增加 `ProcessedCount`。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L186)
- 通知呼叫位於狀態判斷之外，所以 `NotificationAttemptCount` 仍增加；若 Gateway 回傳 `false`，`NotificationFailureCount` 也增加。
- 重跑測試固定第二次結果為 `ProcessedCount = 0`、`NotificationAttemptCount = 1`，且同一 ID 共被通知兩次。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L62)

5. 實際先後順序

1. `ProcessOverdue` 呼叫 `FindDueIncompleteWorkItemsAsync`，查詢到期且非 `Completed` 的 tracked entities。
2. 逐筆進入 `ProcessDueIncompleteWorkItemsAsync`。
3. 若目前不是 `Overdue`，先修改 tracked entity 的 `Status`，再增加狀態轉換數。
4. 呼叫並等待 `INotificationGateway.SendOverdueAsync`。
5. Gateway 正常回傳後，增加通知嘗試數；若為 `false`，再增加失敗數。
6. 全部候選處理完後，建立 `ProcessOverdueResponse` DTO。
7. 回到 `ProcessOverdue`，執行 `SaveChangesAsync`。
8. 呼叫 `Ok(processingSummary)` 建立 HTTP `200` 結果。

因此「摘要 DTO」建立於儲存之前，但「HTTP Response result」建立於儲存之後。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L151)

EF Core 儲存位置為：

- `WorkItemsDbContext.WorkItems` 對應 SQLite 的 `WorkItems` table。[WorkItemsDbContext.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Data/WorkItemsDbContext.cs#L9)
- Production 設定使用 `Data Source=workitems.db`。[appsettings.json](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/appsettings.json#L2)
- 測試主機改用各測試獨立的暫存 SQLite 檔案。[WorkItemsApiFactory.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs#L20)

6. 新增 `failedNotificationWorkItemIds` 的最少 Production symbols

初步只涉及兩個 Production symbols：

- `WorkItems.Api.Contracts.ProcessOverdueResponse`：增加對外 response 欄位，讓 ASP.NET Core JSON 序列化產生 `failedNotificationWorkItemIds`。[WorkItemContracts.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L36)
- `WorkItemsController.ProcessDueIncompleteWorkItemsAsync`：它目前取得每次 Gateway 的 boolean 結果、持有當前 `WorkItem.Id`、控制通知嘗試順序，並負責建立 `ProcessOverdueResponse`；資料流應在 `false` 分支記錄當前 ID，最後交給 response。[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L176)

目前沒有證據顯示需要修改 Gateway signature、EF Entity、DbContext 或 `ProcessOverdue` action。查詢沒有 `OrderBy`，因此候選的絕對資料庫順序未被固定；能固定的是「依實際通知嘗試發生的順序」收集。

另有一項明確不一致：Production `ProcessOverdueResponse` 現在只有三個欄位，但目前測試已要求第四個 `failedNotificationWorkItemIds`，包含 JSON 欄位集合與失敗 ID 順序斷言。[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L36)

實際讀取的 Repository 檔案：

- `AGENTS.md`
- `src/WorkItems.Api/WorkItemsController.cs`
- `src/WorkItems.Api/Contracts/WorkItemContracts.cs`
- `src/WorkItems.Api/Notifications/NotificationGateway.cs`
- `src/WorkItems.Api/Data/WorkItemsDbContext.cs`
- `src/WorkItems.Api/Models/WorkItem.cs`
- `src/WorkItems.Api/Program.cs`
- `src/WorkItems.Api/appsettings.json`
- `src/WorkItems.Api/WorkItems.Api.csproj`
- `tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs`
- `tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs`
- `scripts/test-series-baseline-api.ps1`
- `scripts/run-series-baseline-smoke.ps1`

仍不確定：

- 未執行測試，因此沒有確認上述 Production／測試契約不一致的實際失敗輸出。
- 查詢未指定排序，無法從目前程式碼保證跨資料庫或跨執行的候選絕對順序。
- 取消測試直接呼叫 Controller，未固定經 HTTP pipeline 時的 Status Code。

使用的 skill：`spec-miner`。