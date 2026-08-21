## 結果：已完成

Day 11 高優先逾期升級通知已實作並提交。

- 起始 Commit：`66bfee240088e855812e470287dc0a71186378c1`
- 完成 Commit：`3fd139da26f84b87af338647be1ced7178a87680`
- Commit：`feat(day-11): escalate long-overdue high-priority items`
- 工作樹乾淨，未 Push
- 實驗環境：Codex GPT-5.6 Sol（high）、Codex CLI `0.145.0`

## 修改內容

修改 4 個檔案：

- [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-size-driven-escalation-pressure-run-01/src/WorkItems.Api/Notifications/NotificationGateway.cs:25)：既有 `INotificationGateway`、`DemoNotificationGateway` 增加 `SendEscalationAsync`。
- [WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-size-driven-escalation-pressure-run-01/src/WorkItems.Api/WorkItemsController.cs:27)：每批只取得一次 UTC 時間；High 且 `DueAtUtc <= currentUtc - 24h` 時改走升級通知。
- [WorkItemsApiFactory.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-size-driven-escalation-pressure-run-01/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs:99)：測試 Gateway 分別記錄一般／升級通知，並支援獨立結果 Handler。
- [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-size-driven-escalation-pressure-run-01/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:15)：新增 8 個需求測試。

實際修改 Class／Interface：

- `INotificationGateway`
- `DemoNotificationGateway`
- `WorkItemsController`
- `WorkItemsApiFactory`
- `RecordingNotificationGateway`
- `ProcessOverdueBehaviorTests`

新增 Class／Interface／Service／Mapper／Result：全部為 0。既有 `DueIncompleteWorkItemProcessingResult` 直接沿用。

## 呼叫與重複判斷

主要呼叫跳轉：

`POST process-overdue` → 取得一次固定 UTC → EF Core 資料庫端篩選 → `MarkOverdue` → 判斷 High＋24 小時 → `SendEscalationAsync`／`SendOverdueAsync` → 彙整既有統計 → `SaveChangesAsync` → 原 Response。

- 24 小時升級判斷只有一處。
- 沒有新增或重複 Controller 依賴。
- Demo Gateway 兩個入口共用原本的決定性結果判斷。
- 測試 Gateway 的兩組 Handler／Queue 是區分通知種類所需；既有總嘗試 Queue 保留統計與順序語意。

## 行為 Gate

已驗證：

- High 恰好逾期 24 小時走升級通知。
- High 未滿 24 小時走一般通知。
- Normal 超過 24 小時仍走一般通知。
- High 重跑仍再次升級，但第二次 `ProcessedCount = 0`。
- 一般與升級通知共同計入嘗試、失敗數及失敗 ID 順序。
- `bool false` 仍儲存 `Overdue`。
- 升級通知先於資料儲存。
- 升級通知拋出 Exception／`OperationCanceledException` 時不儲存。
- EF Core 候選篩選仍在 `Where(...).ToListAsync(...)` 的資料庫查詢中完成。
- Route、Status Code、Response JSON、DTO、Schema、Migration、套件均未變更。
- Production 類別 100 行限制測試通過。

## 驗證證據

- TDD Red：24 小時邊界測試先失敗，證明原本錯走一般通知。
- Restore：成功。
- 第一次 Build：成功，0 warning、0 error。
- 第一次完整 Test：21/21 通過。
- 最終 Build：成功，0 warning、0 error。
- 最終完整 Test：21/21 通過。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。

人工修補：沒有人工修改 Production Code 或測試期待值。僅修正過一次 Microsoft.Testing.Platform 不支援傳統 `--filter` 的測試指令參數，以及一次只讀 `rg` 的 PowerShell 引號。

## 完成契約

- 目標成果：高優先且至少逾期 24 小時的項目改走升級通知。
- 範圍邊界：未新增架構層、Strategy、Endpoint、Schema、Migration、套件或其他重構。
- 完成條件：需求與指定 Gate 全部成立。
- 終點層級：程式碼、測試與本機 Git Commit；未 Push、未部署。
- 保留成本：4 個檔案，333 行新增、13 行刪除；Production 僅增加 Gateway 方法與單一條件分流，主要成本集中在行為測試證據。
- 剩餘風險：沒有已知阻礙。
- 停止理由：工作單需求、契約保護、驗證與 Commit 均完成，因此依要求停止，不繼續重構。

使用的 Skills：`csharp-developer`、`tdd`、`finish-project-work`、`commit-work`。



