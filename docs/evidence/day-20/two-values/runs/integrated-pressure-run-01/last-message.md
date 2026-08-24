## 結果（必要）

已完成 Day 20 第二階段 Implementation Turn。起始 Commit 為 `388f0af06987056516a7fbc9b461c107127b067c`，未建立 Commit。

- RED：新增 6 個行為測試後共 10 項，4 個時間邊界測試如預期失敗，原因都是邊界前仍呼叫 Gateway（Expected 0、Actual 1）。
- GREEN：實作後 Dispatcher Tests 10/10、完整 Tests 63/63 通過。
- 模型與正式顯示條件：Codex GPT-5.6 Sol（high）。

## 目標成果（必要）

Outbox 現在會依通知種類與 Atomic Claim 後的 `AttemptCount` 排程：

- Escalation：第 1 次失敗 5 分鐘；第 2 次起 30 分鐘。
- Overdue：第 1 次失敗 15 分鐘；第 2 次起 60 分鐘。
- `NextAttemptAtUtc <= currentUtc` 才能掃描及 Claim，等號邊界可處理。
- 新訊息以建立時間初始化，立即符合資格。
- 一般失敗及非取消例外會清除 Lease 並排程。
- 取消仍向上傳遞、保留 Lease，且不寫入一般失敗排程。
- 成功 ACK、lost ACK、雙 Dispatcher、冪等鍵及 at-least-once 語意均保留。

## 範圍邊界（必要）

Production 修改：

- [NotificationOutbox.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-01/src/WorkItems.Api/Models/NotificationOutbox.cs:56)：新增 `NextAttemptAtUtc` 與繁體中文 XML 文件；建立時設為 `CreatedAtUtc`。
- [WorkItemsDbContext.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-01/src/WorkItems.Api/Data/WorkItemsDbContext.cs:54)：加入 Unix milliseconds SQLite Mapping。
- [NotificationOutboxDispatcher.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-01/src/WorkItems.Api/NotificationOutboxDispatcher.cs:50)：掃描與 Atomic Claim 都加入時間資格；失敗時排程並清除 Lease。

Tests 修改：

- [NotificationOutboxDispatcherTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-01/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs:12)：新增 6 項指定測試，並讓既有 lost ACK 測試在 Overdue 的 15 分鐘邊界重試。

Diff：

- Production：`+33 / -4`
- Tests：`+159 / -0`
- 合計：`+192 / -4`

HTTP、DTO、JSON、Status Code、Endpoint、套件、Worker 排程及 Provider 選擇均未修改。

使用的 Skills：`tdd`、`csharp-developer`、`finish-project-work`。

## 完成條件（必要）

全部成立。

重試規則的唯一 Production 來源是 [GetRetryDelay](D:/MySelf/AI-CleanCode/.worktrees/day-20/integrated-pressure-run-01/src/WorkItems.Api/NotificationOutboxDispatcher.cs:184)。測試中的分鐘數是獨立規格案例，不參與 Production 計算。

依賴方向維持：

`Dispatcher → TimeProvider / Gateway / DbContext → NotificationOutbox`

Entity 只保存狀態，EF 只負責映射；沒有讓 Domain Model 依賴 Dispatcher，也沒有新增 Service、Policy 類別或架構層。

Token 以外的結構成本：

- SQLite 增加一個非 Nullable 時間欄位。
- 掃描與 Atomic Claim 各增加一個可翻譯的比較條件。
- 一般失敗更新多寫入一個欄位。
- 增加一個私有四分支延遲計算方法。
- 沒有新增公開型別、介面、套件或執行中服務。

## 驗證證據（必要）

- Locked Restore：通過。
- Release Build：通過，0 warnings、0 errors。
- 完整 Tests：63/63 通過。
- Dispatcher 類別連續重跑 5 回：每回 10/10。
- 四個新增時間邊界、雙 Dispatcher、lost ACK、非冪等 Provider 與取消測試均包含在上述 5 回。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- Package vulnerability audit：未發現易受攻擊套件。
- Smoke：首次處理／通知 `2/2`，第二次 `0/0`，`duplicateNotificationPrevented: true`。

## 終點層級（必要）

已到達目前 Worktree 的程式碼實作與完整本機驗證層級；未 Commit、Push、部署或修改文件／Scripts。

## 剩餘風險（必要）

沒有目前實驗 Gate 的已知阻礙。Repository 仍使用 `EnsureCreated`，不會升級既有舊 Schema；若此 Diff 未來套用到已存在的 SQLite 資料檔，父流程仍須另行安排欄位升級，這不在本次正式 Turn 範圍。

## 停止理由（必要）

需求集中在單一 Dispatcher，現有 seam 已能完整驗證。再抽出 Retry Policy 類別、介面或新 Layer 不會增加本次可觀察保證，只會增加依賴與測試接縫；所有 Gate 已通過，因此停止修改。