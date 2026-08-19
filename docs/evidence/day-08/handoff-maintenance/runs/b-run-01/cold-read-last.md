本回合只完成冷讀；未修改、建立或格式化檔案，也未執行 Build、Test、Smoke 或讀取 Git 歷史。

## 1. Gateway 回傳 `false`

流程會繼續處理後續工作項目，最後仍會儲存狀態並回傳 HTTP `200 OK`。

短證據：

- `WorkItemsController.ProcessDueIncompleteWorkItemsAsync`
  - `SendOverdueAsync` 回傳後先增加 `notificationAttemptCount`。
  - `false` 只會增加 `notificationFailureCount`，沒有 `break`、`return` 或例外。
  - [WorkItemsController.cs:184](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L184)
- `WorkItemsController.ProcessOverdue`
  - 整批處理完成後執行 `database.SaveChangesAsync`，再 `Ok(processingSummary)`。
  - [WorkItemsController.cs:154](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L154)
- `ProcessOverdue_WhenNotificationsFail_ReturnsFailedIdsInAttemptOrderAndPersistsStatuses`
  - 測試安排「失敗、成功、失敗」，期待三次嘗試且三筆狀態均持久化為 `Overdue`。
  - [ProcessOverdueBehaviorTests.cs:93](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93)

目前 Production Response 只會包含三個統計欄位；測試期待的失敗 ID 欄位尚未存在。

## 2. Gateway 拋出未知 Exception

`SaveChangesAsync` 不會執行；拋出點之後的候選通知、摘要建立及 `Ok(...)` 也不會執行。HTTP 結果為 `500 Internal Server Error`。

短證據：

- `ProcessDueIncompleteWorkItemsAsync`
  - 狀態先在 tracked Entity 上改為 `Overdue`，接著直接 `await SendOverdueAsync`，沒有例外處理。
  - [WorkItemsController.cs:184](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L184)
- `ProcessOverdue`
  - `SaveChangesAsync` 位於 helper 成功返回之後，因此 Gateway 例外會直接略過它。
  - [WorkItemsController.cs:155](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L155)
- `Program`
  - ASP.NET Core 啟用 `UseExceptionHandler()`。
  - [Program.cs:24](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Program.cs#L24)
- `ProcessOverdue_WhenNotificationThrows_ReturnsInternalServerErrorAndDoesNotPersistStatus`
  - 明確斷言 HTTP 500，重新讀取資料庫仍為 `Open`。
  - [ProcessOverdueBehaviorTests.cs:136](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L136)

先前已成功送出的外部通知不會回復，但這次尚未呼叫 `SaveChangesAsync`，所以 tracked Entity 的狀態變更不會持久化。

## 3. Gateway 拋出 `OperationCanceledException`

Controller 沒有攔截或轉換取消例外；`OperationCanceledException` 直接傳回呼叫端，並保留原本的 `CancellationToken`。資料不會儲存。

短證據：

- `ProcessDueIncompleteWorkItemsAsync`
  - 將同一個 `cancellationToken` 傳入 `SendOverdueAsync`，周圍沒有 `catch`。
  - [WorkItemsController.cs:193](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L193)
- `ProcessOverdue`
  - 例外發生於 `SaveChangesAsync` 之前。
  - [WorkItemsController.cs:155](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L155)
- `ProcessOverdue_WhenNotificationIsCanceled_PropagatesCancellationAndDoesNotPersistStatus`
  - 直接呼叫 Controller，斷言拋出 `OperationCanceledException`、Token 相同，清除 ChangeTracker 後資料庫狀態仍為 `Open`。
  - [ProcessOverdueBehaviorTests.cs:157](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L157)

此測試驗證的是例外傳遞，沒有定義一個 HTTP Status Code。

## 4. 已為 `Overdue` 時再次執行

仍會再次通知。

統計變化如下：

- `ProcessedCount` 不增加，因為狀態不需要再次轉換。
- `NotificationAttemptCount` 增加。
- `NotificationFailureCount` 只有在這次 Gateway 回傳 `false` 時增加。

短證據：

- `FindDueIncompleteWorkItemsAsync`
  - 查詢只排除 `Completed`；沒有排除 `Overdue`。
  - [WorkItemsController.cs:165](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L165)
- `RequiresOverdueStatusChange`
  - 已為 `Overdue` 時回傳 `false`。
  - [WorkItemsController.cs:211](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L211)
- `ProcessOverdue_WhenRunAgain_AttemptsNotificationAgainWithoutProcessingAgain`
  - 第二次執行期待 `ProcessedCount = 0`、`NotificationAttemptCount = 1`，同一 ID 共被記錄兩次。
  - [ProcessOverdueBehaviorTests.cs:62](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L62)
- Smoke 腳本也固定第二次執行仍有重複通知。
  - [test-series-baseline-api.ps1:128](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/scripts/test-series-baseline-api.ps1#L128)

## 5. 實際先後順序

實際順序是：

1. `FindDueIncompleteWorkItemsAsync` 查詢到期且非 `Completed` 的 tracked Entities。
2. 進入 `ProcessDueIncompleteWorkItemsAsync`。
3. 對每一筆候選：
   1. 如有需要，先把 tracked Entity 的 `Status` 改為 `Overdue`。
   2. 增加狀態轉換統計。
   3. 呼叫並等待通知 Gateway。
   4. Gateway 正常返回後，增加通知嘗試統計。
   5. 若回傳 `false`，增加通知失敗統計。
4. 下一筆候選重複上述步驟，因此「修改 Entity／通知」是逐筆交錯執行。
5. 所有候選完成後，建立 `ProcessOverdueResponse` 資料物件。
6. 回到 `ProcessOverdue`，執行 `SaveChangesAsync`。
7. 建立並回傳 `Ok(processingSummary)` HTTP 結果。

主要證據：

- 查詢：[WorkItemsController.cs:165](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L165)
- 逐筆修改與通知：[WorkItemsController.cs:184](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L184)
- 摘要資料物件建立：[WorkItemsController.cs:205](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L205)
- 儲存與 HTTP `Ok`：[WorkItemsController.cs:159](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L159)
- 測試在通知 callback 中重新查詢資料庫，當時仍讀到 `Open`：[ProcessOverdueBehaviorTests.cs:187](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L187)

## 6. 新增 `failedNotificationWorkItemIds` 的最小 Production 範圍

初步判斷最少涉及兩個 Production symbols：

- `ProcessOverdueResponse`
  - 位置：[WorkItemContracts.cs:36](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L36)
  - 資料流：接收並對外序列化失敗通知的工作項目 ID；相應契約文件也需同步描述。

- `WorkItemsController.ProcessDueIncompleteWorkItemsAsync`
  - 位置：[WorkItemsController.cs:176](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/WorkItemsController.cs#L176)
  - 資料流：在既有逐筆通知流程中，只於 `SendOverdueAsync` 正常回傳 `false` 時收集當前 `workItem.Id`；收集順序跟隨實際通知嘗試順序，最後交給 `ProcessOverdueResponse`。

`ProcessOverdue`、`INotificationGateway`、`DemoNotificationGateway`、DbContext 與 Entity 的現有資料流不需要因此改變。

## 靜態不一致與不確定處

- Production 的 `ProcessOverdueResponse` 目前只有三個欄位：
  - [WorkItemContracts.cs:42](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L42)
- 行為測試已要求第四個 JSON 欄位及失敗 ID：
  - [ProcessOverdueBehaviorTests.cs:38](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L38)
  - [ProcessOverdueBehaviorTests.cs:121](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/a217a3fcf39528b4c977099f6bd8dd3f12301687/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L121)

因此，依靜態閱讀，這些測試期待與目前 Production contract 不一致；本回合依指示未執行測試。

另外，EF Core 查詢沒有 `OrderBy`，所以候選項目本身沒有明文保證的資料庫排序。測試是以 Gateway 實際記錄的嘗試順序推導期待的失敗 ID 順序。

## 實際讀取的檔案

- `AGENTS.md`
- `src/WorkItems.Api/WorkItemsController.cs`
- `src/WorkItems.Api/Contracts/WorkItemContracts.cs`
- `src/WorkItems.Api/Notifications/NotificationGateway.cs`
- `src/WorkItems.Api/Data/WorkItemsDbContext.cs`
- `src/WorkItems.Api/Models/WorkItem.cs`
- `src/WorkItems.Api/Program.cs`
- `tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs`
- `tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs`
- `tests/WorkItems.Api.Tests/WorkItemsContractTests.cs`
- `scripts/test-series-baseline-api.ps1`
- `scripts/run-series-baseline-smoke.ps1`

ProcessOverdue 行為測試共讀到六個；沒有發現其他 ProcessOverdue 測試檔案。

使用的 Skill：無。程式碼知識圖查詢未能取得結果，因此依 Repository 指示退回只讀文字搜尋與原始碼閱讀。