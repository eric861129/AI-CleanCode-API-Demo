**結果（必要）**：已完成。RED 為 9 項中 4 項邊界測試失敗；實作後 GREEN 為 9/9，完整測試 69/69。

**目標成果（必要）**：Outbox 現依通知種類與 Atomic Claim 後的 `AttemptCount` 排定重試；未到時間不會掃描、Claim 或呼叫 Gateway，等號邊界可處理。取消仍向上傳遞並保留 Lease。

**範圍邊界（必要）**：

- [NotificationOutbox.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-03/src/WorkItems.Api/Models/NotificationOutbox.cs:41)：新增 `NextAttemptAtUtc`，新訊息以建立時間作為立即處理時間。
- [WorkItemsDbContext.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-03/src/WorkItems.Api/Data/WorkItemsDbContext.cs:54)：以 Unix milliseconds 映射 SQLite 欄位。
- [NotificationDispatchPolicy.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-03/src/WorkItems.Api/Policies/NotificationDispatchPolicy.cs:71)：四種重試間隔的唯一來源。
- [NotificationOutboxDispatcher.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-03/src/WorkItems.Api/NotificationOutboxDispatcher.cs:50)：掃描與 Atomic Claim 都加入時間資格；一般失敗排程並清除 Lease。
- [NotificationOutboxDispatcherTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-03/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs:12)：新增四個時間邊界與立即處理測試，強化取消、lost ACK 與冪等測試。

未修改 HTTP 契約、Controller、DTO、Worker 排程、Provider 選擇、文件或 Scripts；未新增套件、Endpoint、架構層或 Commit。

**完成條件（必要）**：

- Escalation：第一次 5 分鐘、後續 30 分鐘。
- Overdue：第一次 15 分鐘、後續 60 分鐘。
- 新訊息立即可處理，`currentUtc == NextAttemptAtUtc` 可 Claim。
- 一般失敗及非取消例外排程重試；成功仍為 `Sent`。
- 取消保留 Lease、保持原 `NextAttemptAtUtc` 並向上傳遞。
- 依賴方向維持 `Dispatcher → Policy`；Policy 不依賴 EF、Gateway 或時間基礎設施，Entity 也不依賴 Policy。

**驗證證據（必要）**：

- Locked Restore：通過。
- Release Build：0 warnings、0 errors。
- 完整 Tests：69/69。
- Dispatcher 9 項測試連續重跑 5 回：全部通過，涵蓋四個邊界、雙 Dispatcher、兩種 lost ACK 與取消。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- Package vulnerability audit：未發現易受攻擊套件。
- Smoke：首次處理／通知各 2，第二次各 0，`duplicateNotificationPrevented = true`。

Production Diff：4 個檔案，`+57/-6`。Tests Diff：2 個檔案，`+127/-2`。總計 6 個檔案，`+184/-8`。

**終點層級（必要）**：程式碼與本機完整驗證完成；未建立 Commit、部署或修改實體環境資料。

**剩餘風險（必要）**：Repository 使用 `EnsureCreated` 且沒有既有 migration 流程；全新 SQLite Schema 已驗證，但舊版實體 `workitems.db` 若需保留資料，部署前仍需獨立安排欄位升級。

**停止理由（必要）**：完成 Gate 已全部通過。Token 以外的結構成本限於一個 SQLite 欄位、一個 Entity 屬性、四個政策常數、一個計算方法、兩個查詢條件及失敗時的一次欄位寫入；沒有理由再加入 Service、Repository、Outbox 模式延伸或其他抽象。

使用的 Skills：`tdd`、`csharp-developer`、`finish-project-work`。