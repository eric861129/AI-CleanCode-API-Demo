結果（必要）：已完成通知重試政策，未建立 Commit。起始 SHA 為 `388f0af06987056516a7fbc9b461c107127b067c`。

目標成果（必要）：通知失敗後依種類與 `AttemptCount` 排程；未到時間不可掃描或 Claim，等號邊界可處理；取消維持 Lease 並向上傳遞。

範圍邊界（必要）：

- [NotificationOutbox.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-02/src/WorkItems.Api/Models/NotificationOutbox.cs:41)：新增 `NextAttemptAtUtc`，新訊息以建立時間初始化。
- [WorkItemsDbContext.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-02/src/WorkItems.Api/Data/WorkItemsDbContext.cs:54)：以 Unix milliseconds 儲存新欄位。
- [NotificationOutboxDispatcher.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-02/src/WorkItems.Api/NotificationOutboxDispatcher.cs:50)：掃描與 Atomic Claim 都檢查時間；一般失敗清除 Lease 並排程。
- [NotificationOutboxDispatcherTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-02/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs:12)：新增立即處理、四個時間邊界及取消語意測試。
- 未修改 Endpoint、DTO、JSON、Status Code、docs、scripts 或排程規則。

完成條件（必要）：

- RED：Dispatcher 測試 9 項中 4 項時間政策失敗，邊界前實際嘗試數為 1、預期為 0。
- GREEN：Dispatcher 9/9；完整測試 62/62。
- Production 重試規則唯一來源為 `NotificationOutboxDispatcher.GetRetryDelay`：Escalation 5／30 分鐘，Overdue 15／60 分鐘。
- 依賴方向維持 Dispatcher → `WorkItemsDbContext`／Outbox Entity／Gateway Interface／`TimeProvider`，沒有新增反向依賴或架構層。
- Production Diff：`+34/-3`；Tests Diff：`+114/-2`；共 4 個檔案、`+148/-5`。

驗證證據（必要）：

- Locked Restore：通過。
- Release Build：0 warnings、0 errors。
- 完整 Tests：62/62。
- 四個時間邊界測試：各重跑 5 次，20/20。
- 雙 Dispatcher、兩個 lost ACK、取消：4/4。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- Package audit：未發現易受攻擊套件。
- Smoke：第一次處理 2／通知 2；第二次處理 0／通知 0；重複通知防止成立。

終點層級（必要）：完成 Worktree 內 Production Code、Tests 與本機 Gate；未 Commit、未部署。

剩餘風險（必要）：Repository 仍使用 `EnsureCreatedAsync`，不會自動升級既有舊 SQLite 檔案；本次驗證涵蓋新建立的測試與 Smoke 資料庫。非冪等 Provider 仍只有 at-least-once 保證，符合既定範圍。

停止理由（必要）：需求與全部 Gate 已完成。結構成本只有一個持久化時間欄位、兩個可翻譯查詢條件及一次失敗更新；沒有理由再加入 Policy 類別、介面、Repository、Migration 架構或其他抽象。

使用 Skills：`tdd`、`csharp-developer`、`finish-project-work`。