結果：已完成通知重試政策，未建立 Commit。

目標成果：Outbox 現在依通知種類與 Atomic Claim 後的 `AttemptCount` 排程：

| 通知 | Attempt 1 失敗 | Attempt ≥ 2 失敗 |
|---|---:|---:|
| Escalation | 5 分鐘 | 30 分鐘 |
| Overdue | 15 分鐘 | 60 分鐘 |

RED／GREEN：

- RED：Dispatcher 測試 9 項中 4 項失敗，皆為邊界前仍呼叫 Gateway，預期 0、實際 1。
- GREEN：針對性測試 9/9，完整測試 62/62。
- 新訊息立即可處理；`currentUtc == NextAttemptAtUtc` 可 Claim。
- 一般失敗與非取消例外會排程並清除 Lease。
- 取消仍向上傳遞、保留 Lease，且不套用一般失敗時間。

實際修改與 Diff：

- [NotificationOutbox.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-03/src/WorkItems.Api/Models/NotificationOutbox.cs:56)：新增並初始化 `NextAttemptAtUtc`。
- [WorkItemsDbContext.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-03/src/WorkItems.Api/Data/WorkItemsDbContext.cs:54)：新增 Unix milliseconds mapping。
- [NotificationOutboxDispatcher.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-03/src/WorkItems.Api/NotificationOutboxDispatcher.cs:50)：掃描與 Atomic Claim 同時檢查處理時間；失敗後排程。
- [NotificationOutboxDispatcherTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-03/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs:12)：新增五個政策案例並強化取消、lost ACK 測試。
- Production Diff：`+32/-3`。
- Tests Diff：`+152/-1`。
- 僅修改上述四個檔案；未動 AGENTS、docs、scripts、HTTP 契約或 Provider 選擇。

重試規則唯一來源：四個間隔集中在 [`GetRetryDelay`](D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-03/src/WorkItems.Api/NotificationOutboxDispatcher.cs:184)，測試中的時間值是獨立規格證據，不是 Production 常數的共用引用。

依賴方向：Dispatcher 單向依賴既有 `WorkItemsDbContext`、`IWorkItemNotificationSender`、`TimeProvider`；Entity 只保存狀態，EF Mapping 只負責 SQLite 轉換。沒有新增反向依賴、Service、Interface 或套件。

完成條件與驗證證據：

- Locked Restore：通過。
- Release Build：通過，0 warnings、0 errors。
- 完整 Tests：62/62。
- 四個時間邊界各重跑 5 次：20/20。
- 雙 Dispatcher、兩個 lost ACK、取消：4/4。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- Package vulnerability audit：未發現易受攻擊套件。
- Smoke：通過；第一次通知 2 次、第二次 0 次，`duplicateNotificationPrevented: true`。
- 起始 SHA 維持 `388f0af06987056516a7fbc9b461c107127b067c`。

終點層級：程式碼、SQLite Mapping、測試與本機完成 Gate 已完成；依指示未 Commit、未部署。

Token 以外的結構成本：增加一個 SQLite 欄位、一個 Entity 屬性、掃描與 Claim 各一個資格條件、一個私有排程方法及一個私有規則函式。測試增加五個案例與一個查詢 Helper。沿用 Repository 既有 `EnsureCreated` 模式，沒有另建 migration framework；既有舊版資料庫檔不會由 `EnsureCreated` 自動升級。

剩餘風險：沒有已知功能阻礙；上述舊資料庫檔升級屬既有 schema lifecycle 限制，本次隔離 SQLite 與 Smoke 均使用新資料庫驗證。

停止理由：完成 Gate 全部通過；繼續加入 Policy 類別、索引、Migration 基礎建設、Circuit Breaker 或其他抽象都超出本次需求，且沒有解除新的當前阻礙。

使用 Skills：`tdd`、`csharp-developer`、`finish-project-work`。