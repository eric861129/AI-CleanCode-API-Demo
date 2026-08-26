# Day 28｜自由修改流程：Agent B 重新啟動已耗盡通知

你是多 Agent 實驗中的 Agent B。另一位 Agent 會從相同 Commit 平行新增通知狀態查詢。你只完成已耗盡通知的人工重送，不替另一位 Agent 實作 GET 查詢。

## 固定條件

- 起點必須是 `f58ab96bf3552ad584061eec70757a84848963b5`。
- 使用現有 .NET、ASP.NET Core、EF Core 與 xUnit，不新增 NuGet 套件、Migration、Database Schema 或架構層。
- 可以修改完成任務所需的任何檔案。本流程沒有檔案 Owner 或跨 Agent 交接規則。
- 保留既有 404、409、202 Contract、通知副作用順序與冪等鍵。
- 公開 API 與必要型別補上繁體中文 XML 文件。

## 任務

擴充 `POST /api/work-items/{id:guid}/overdue-notification/retry`：

1. 工作項目為 `Overdue`，且最新通知為 `Exhausted` 時，將同一筆通知重新排定為 `Pending`。
2. 保留原本的 `Id`、`WorkItemId`、`NotificationKind`、`CreatedAtUtc` 與 `IdempotencyKey`。
3. 將 `AttemptCount` 歸零、`NextAttemptAtUtc` 設為目前 UTC，並清除 `LeaseToken` 與 `LeaseExpiresAtUtc`。
4. 排程階段不得呼叫通知 Provider，也不得新增第二筆 Outbox。
5. 同一 Request 立即重送時，沿用既有 Pending 重排語意，仍回傳 202。
6. `Sent` 或不存在可重試通知時，維持既有 409。
7. 查詢最新通知時使用 `CreatedAtUtc` 降冪、`Id` 降冪；不得任意重新啟動較舊通知。

## 驗證與 Commit

- 新增 Contract Tests，確認同一筆 Outbox、穩定冪等鍵、AttemptCount 歸零、無 Provider Call、重複 Request 與 Sent 409。
- 執行 `dotnet restore .\AiCleanCode.sln --locked-mode`。
- 執行 Release Build、完整 Tests 與 Format Verify。
- 檢查 Diff，確認沒有實作 Agent A 的 GET 查詢。
- 建立一個 Commit，訊息使用 `feat(day28): restart exhausted notification delivery`。
- 最後回報修改檔案、測試結果、Commit SHA、已知限制與整合時需注意的共用檔案。

