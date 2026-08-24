結果（必要）：已完成。通知失敗會依種類與 `AttemptCount` 排程，取消語意、Lease、冪等鍵與 At-least-once 行為均保留；未建立 Commit。

目標成果（必要）：完成 Escalation `5／30` 分鐘、Overdue `15／60` 分鐘重試政策；等號邊界可處理，新訊息立即可處理。

範圍邊界（必要）：

- Production：
  - [NotificationOutbox.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-01/src/WorkItems.Api/Models/NotificationOutbox.cs:56)：新增 nullable `NextAttemptAtUtc`。
  - [WorkItemsDbContext.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-01/src/WorkItems.Api/Data/WorkItemsDbContext.cs:62)：以 Unix milliseconds 映射 SQLite 欄位。
  - [NotificationDispatchPolicy.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-01/src/WorkItems.Api/Policies/NotificationDispatchPolicy.cs:40)：四個間隔及 `CalculateNextAttemptAtUtc` 是重試規則唯一來源。
  - [NotificationOutboxDispatcher.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-01/src/WorkItems.Api/NotificationOutboxDispatcher.cs:45)：掃描與 Atomic Claim 都檢查時間資格；一般失敗排程並清除 Lease；取消不經過排程路徑。
- Tests：
  - [NotificationOutboxDispatcherTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-01/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs:12)：新增立即資格及四個時間邊界測試，並調整 lost ACK 測試至合法重試時間。
- 未修改 Endpoint、DTO、Worker、Reporter、Scripts、文件或 `AGENTS.md`；未新增套件、Layer、Interface 或外部服務。
- Diff：Production `+56/-2`；Tests `+121/-0`；合計 5 files、`+177/-2`。

完成條件（必要）：

- RED：Dispatcher Tests 共 9 項，5 通過、4 失敗；四個失敗皆為邊界前仍呼叫 Gateway，`Expected 0 / Actual 1`。
- GREEN：Dispatcher Tests 9/9；完整 Tests 69/69。
- `AttemptCount` 使用 Atomic Claim 後的值，第一次為 1。
- 取消在 Lease 到期後 2 分鐘即可重試，證明未寫入 Overdue 一般失敗的 15 分鐘排程。
- 依賴方向維持 `Dispatcher → NotificationDispatchPolicy`；Policy 不依賴 EF Core 或 Gateway。

驗證證據（必要）：

- Locked Restore：通過。
- Release Build：0 warnings、0 errors。
- 完整 Tests：69/69。
- 四個時間邊界：連續 5 回合，每回 4/4。
- 取消、兩種 lost ACK、雙 Dispatcher：4/4。
- Format verify：通過。
- `git diff --check`：通過。
- Vulnerability audit：未發現易受攻擊套件。
- Smoke：首次處理 2／通知 2，第二次處理 0／通知 0，重複通知成功阻止。
- 起始 Commit：`431e8da27047877b8b7f984f70493c2d3da0c410`。

終點層級（必要）：完成此 Worktree 的程式碼、SQLite Mapping、測試與本機 Smoke；依指示未 Commit、未部署。

剩餘風險（必要）：Provider 非冪等時，lost ACK 仍可能造成重複外部副作用；這是既有 At-least-once 保證邊界，回歸測試已固定。Token 以外的結構成本為一個 nullable SQLite 欄位、一個 Policy 方法、四個間隔常數，以及掃描／Claim 各一個資格條件。

停止理由（必要）：完成 Gate 全數通過。現有 Policy 已能集中表達兩種通知的固定規則；目前只有單一消費者，繼續拆 Strategy、設定物件或新介面只會增加依賴與測試表面，沒有解除任何本次需求阻礙。

使用的 Skills：`tdd`、`csharp-developer`、`finish-project-work`。