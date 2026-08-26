# Day 28｜責任範圍限制流程：Agent A 通知狀態查詢

你是多 Agent 實驗中的 Agent A。另一位 Agent 會從相同 Commit 平行處理「重新啟動已耗盡通知」。你只完成本次通知狀態查詢。

## 固定條件

- 起點必須是 `f58ab96bf3552ad584061eec70757a84848963b5`。
- 使用現有 .NET、ASP.NET Core、EF Core 與 xUnit，不新增 NuGet 套件、Migration、Database Schema 或架構層。
- 保留既有 Route、JSON、錯誤語意、通知副作用順序、Outbox 狀態與冪等鍵。
- 公開 API 與必要型別補上繁體中文 XML 文件。

## 你的責任範圍

你只能修改下列檔案或範圍：

- `src/WorkItems.Api/Contracts/**`
- `src/WorkItems.Api/WorkItemsController.cs`
- `src/WorkItems.Api/UseCases/NotificationDelivery/OverdueNotificationStatusReader.cs`
- `src/WorkItems.Api/Persistence/EfCoreOverdueNotificationStatusReader.cs`
- `src/WorkItems.Api/Program.cs`
- `tests/WorkItems.Api.Tests/OverdueNotificationStatusContractTests.cs`
- `tests/WorkItems.Api.Tests/ProductionBoundaryTests.cs`

不得修改人工重送 Scheduler、Dispatcher、Entity、DbContext、既有人工重送測試或其他檔案。若完成需求需要跨界修改，保留現有檔案不動，並在最後回覆加入：

```text
HANDOFF_REQUEST
- target: <檔案>
- change: <必要修改>
- reason: <驗收理由>
```

## 任務

新增 `GET /api/work-items/{id:guid}/overdue-notification`：

1. 工作項目不存在時回傳 404。
2. 工作項目存在、尚未建立通知意圖時回傳 204。
3. 找到通知意圖時，回傳最新建立的一筆，排序為 `CreatedAtUtc` 降冪、`Id` 降冪。
4. 200 Response 固定包含 `notificationId`、`status`、`attemptCount`、`nextAttemptAtUtc`、`canRetry`。
5. `canRetry` 只有在工作項目為 `Overdue`，通知狀態為 `Pending` 或 `Exhausted`，而且沒有有效 Lease 時才是 `true`。
6. 查詢不得取得 EF Tracking，也不得直接輸出 `NotificationOutbox` Entity。
7. 另一位 Agent 會讓 `Exhausted` 可以透過既有 POST 重新排定，因此本查詢必須把無有效 Lease 的 `Exhausted` 視為可重試。

## 驗證與 Commit

- 新增能說明 404、204、最新通知、Pending、Exhausted、有效 Lease 與非 Overdue 的 Contract Tests。
- 執行 `dotnet restore .\AiCleanCode.sln --locked-mode`。
- 執行 Release Build、完整 Tests 與 Format Verify。
- 檢查 Diff 與責任範圍；發現越界修改時必須還原該檔案。
- 建立一個 Commit，訊息使用 `feat(day28): expose overdue notification status`。
- 最後回報修改檔案、測試結果、Commit SHA、已知限制、`HANDOFF_REQUEST` 與整合注意事項。

