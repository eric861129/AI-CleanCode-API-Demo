已完成冷讀；未修改檔案，也未執行 Build、Test、Smoke。

1. Gateway 回傳 `false`

流程會繼續處理後續工作項目，也會儲存狀態，最後回傳 HTTP `200 OK`。

- `WorkItemsController.ApplyOverdueStatusesAndAttemptNotificationsAsync`
  - 通知失敗只讓 `NotificationFailureCount` 加一，沒有中斷迴圈：[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L188)
- `WorkItemsController.ProcessOverdue`
  - 所有通知完成後仍執行 `SaveChangesAsync`，再回傳 `Ok(...)`：[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L163)
- 行為測試
  - 兩筆通知失敗、三筆狀態仍全部儲存為 `Overdue`：[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93)

2. Gateway 拋出未知 Exception

後續的資料庫儲存副作用 `SaveChangesAsync` 不會執行，因此先前只改在 EF Change Tracker 裡的狀態不會落盤。經 HTTP Pipeline 呼叫時回傳 `500 Internal Server Error`。

- `ApplyOverdueStatusAndAttemptNotificationAsync`
  - `SendOverdueAsync` 外沒有 `try/catch`，例外直接向上傳遞：[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L222)
- `ProcessOverdue`
  - `SaveChangesAsync` 位於整段通知處理之後，因此例外會使它無法抵達：[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L154)
- `Program`
  - HTTP Pipeline 啟用 `UseExceptionHandler()`：[Program.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Program.cs#L24)
- 行為測試
  - `InvalidOperationException` 得到 `500`，重新讀取資料仍是 `Open`：[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L136)

3. Gateway 拋出 `OperationCanceledException`

取消例外未被攔截或轉換，會沿 `ApplyOverdueStatusAndAttemptNotificationAsync`、批次方法、`ProcessOverdue` 原樣向上傳遞。測試確認例外保留傳入的同一個 `CancellationToken`。

資料不會儲存，因為 `SaveChangesAsync` 尚未執行。Entity 在目前 DbContext 內可能已被改成 `Overdue`，但只是 tracked state；清除 Change Tracker 後從資料庫讀取仍是 `Open`。

- Gateway 契約接收並向下傳遞 Token：[NotificationGateway.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Notifications/NotificationGateway.cs#L25)
- Controller 將 Token 傳給 Gateway：[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L222)
- 行為測試直接驗證例外 Token 與未落盤狀態：[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L157)

4. 已是 `Overdue` 再次執行

仍會再次通知。

- `FindDueIncompleteWorkItemsAsync`
  - 查詢只排除 `Completed`，沒有排除 `Overdue`：[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L169)
- `ApplyOverdueStatusAndAttemptNotificationAsync`
  - 已是 `Overdue` 時不再修改狀態，但仍無條件呼叫 Gateway：[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L211)

統計變化如下：

- `ProcessedCount`：不增加。
- `NotificationAttemptCount`：每次再次通知都增加。
- `NotificationFailureCount`：本次 Gateway 回傳 `false` 才增加。

重跑測試確認第一次與第二次都通知同一 ID；第二次為 `ProcessedCount = 0`、`NotificationAttemptCount = 1`：[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L62)。煙霧腳本也固定第二次仍有重複通知：[test-series-baseline-api.ps1](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/scripts/test-series-baseline-api.ps1#L128)。

5. 實際先後順序

`WorkItemsController.ProcessOverdue` 的順序是：

1. `FindDueIncompleteWorkItemsAsync` 查詢並 materialize 全部到期且未完成的 tracked Entity。
2. 依查詢結果的列舉順序逐筆處理。
3. 每筆先判斷是否需要轉為 `Overdue`。
4. 若需要，先修改 tracked Entity 的 `Status`。
5. 接著呼叫並等待 `INotificationGateway.SendOverdueAsync`。
6. 通知返回後才更新該筆的狀態轉換、嘗試及失敗統計。
7. 全部候選處理完成後建立 `OverdueProcessingResult`。
8. 建立 `ProcessOverdueResponse` DTO。
9. 呼叫一次 `SaveChangesAsync`，集中儲存所有狀態變更。
10. 呼叫 `Ok(processingSummary)` 建立並回傳 HTTP `200` 結果。

主流程證據：[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L151)。測試從另一個 DbContext 在通知期間讀到舊值 `Open`，通知結束後才讀到 `Overdue`：[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L187)。

需注意：查詢沒有 `OrderBy`，因此 Production Code 沒有定義候選項目的資料庫排序；能確定的是失敗 ID 必須跟隨實際 `foreach`／通知嘗試順序。

6. 新增 `failedNotificationWorkItemIds` 的最少 Production symbols

初步至少涉及以下位置與資料流：

- `ProcessOverdueResponse`
  - 公開 Response 契約需要接收並輸出失敗通知的工作項目 ID：[WorkItemContracts.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L36)
- `WorkItemsController.ApplyOverdueStatusesAndAttemptNotificationsAsync`
  - 此處同時持有目前 `workItem.Id`、Gateway 回傳結果與通知嘗試順序，需在回傳 `false` 時收集 ID：[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L180)
- `WorkItemsController.OverdueProcessingResult`
  - 需要把收集結果由批次處理方法帶回入口方法：[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L229)
- `WorkItemsController.ProcessOverdue`
  - 需要將內部處理結果傳入公開 `ProcessOverdueResponse`：[WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/src/WorkItems.Api/WorkItemsController.cs#L151)

現有 `INotificationGateway.SendOverdueAsync` 已提供必要的 `bool`，呼叫端也已持有 ID，因此冷讀結果看不出需要修改 Gateway、`WorkItem` Entity 或 `WorkItemsDbContext`。

目前測試已經要求 `failedNotificationWorkItemIds`，並要求它依實際通知嘗試順序排列：[ProcessOverdueBehaviorTests.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs#L93)。但 Production 的 `ProcessOverdueResponse` 目前仍只有三個統計欄位，兩者現況不一致。

實際讀取的檔案：

- `AGENTS.md`
- `src/WorkItems.Api/WorkItemsController.cs`
- `src/WorkItems.Api/Contracts/WorkItemContracts.cs`
- `src/WorkItems.Api/Notifications/NotificationGateway.cs`
- `src/WorkItems.Api/Data/WorkItemsDbContext.cs`
- `src/WorkItems.Api/Models/WorkItem.cs`
- `src/WorkItems.Api/Program.cs`
- `tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs`
- `tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs`
- `scripts/test-series-baseline-api.ps1` 的 ProcessOverdue 區段

仍不確定之處：

- 無 `OrderBy`，候選項目的資料庫回傳順序沒有明確契約。
- 未知 Exception 的 `500` Response Body 內容未被行為測試固定。
- `OperationCanceledException` 測試固定的是直接呼叫 Controller 時的傳遞行為，沒有固定經 HTTP Pipeline 後的狀態碼。
- Production 與新增欄位的現有測試目前不一致；依指示沒有執行測試確認實際失敗輸出。

使用 Skills：無。