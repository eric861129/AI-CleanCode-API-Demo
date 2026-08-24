結果（必要）：已完成通知重試政策，未建立 Commit。RED／GREEN、回歸與全部 Gate 均有實際通過證據。

目標成果（必要）：

- Escalation：第一次失敗等待 5 分鐘，後續等待 30 分鐘。
- Overdue：第一次失敗等待 15 分鐘，後續等待 60 分鐘。
- `NextAttemptAtUtc` 等號邊界可 Claim；未到時間不掃描、不 Claim、不呼叫 Gateway。
- 新訊息立即可處理。
- 一般失敗清除 Lease 並排程；取消保留 Lease、原排程與相同冪等鍵。
- 成功 ACK、雙 Dispatcher、lost ACK 與 At-least-once 語意保持不變。

範圍邊界（必要）：

- Production：+54／-4 行，共 4 個檔案。
- Tests：+130／-0 行，共 1 個檔案。
- 未修改 HTTP 契約、Worker 排程、Provider 選擇、文件、Scripts、套件或架構層。
- 未建立 Commit。

實際修改位置：

- [NotificationDispatchPolicy.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-02/src/WorkItems.Api/Policies/NotificationDispatchPolicy.cs:41)：四個重試間隔與 `CalculateNextAttemptAtUtc`，為重試規則唯一來源。
- [NotificationOutbox.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-02/src/WorkItems.Api/Models/NotificationOutbox.cs:56)：新增 `NextAttemptAtUtc`；建立時等於 `CreatedAtUtc`。
- [WorkItemsDbContext.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-02/src/WorkItems.Api/Data/WorkItemsDbContext.cs:62)：SQLite Unix milliseconds mapping。
- [NotificationOutboxDispatcher.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-02/src/WorkItems.Api/NotificationOutboxDispatcher.cs:46)：掃描與 Atomic Claim 都檢查時間；一般失敗清 Lease 並更新排程。
- [NotificationOutboxDispatcherTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-pressure-run-02/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs:12)：四種邊界、新訊息及取消語意測試。

完成條件（必要）：

- RED：指定 6 項測試中，4 項延遲政策失敗，皆為「期望 0 次、實際呼叫 1 次」；新訊息與取消既有語意通過。
- GREEN：指定測試 6/6；完整測試 69/69。
- 取消測試確認 `AttemptCount == 1`、Lease 保留，且 `NextAttemptAtUtc` 未被一般失敗排程改寫。
- EF Core 實際產出的 SQL 包含 `NextAttemptAtUtc <= currentUtc`，證明查詢可翻譯。

依賴方向：

`NotificationOutboxDispatcher → NotificationDispatchPolicy`。Policy 不依賴 EF Core、Gateway 或時間來源；Dispatcher 提供時間並負責基礎設施更新。Model 不反向依賴 Policy，沒有新增 Interface 或 Layer。

驗證證據（必要）：

- Locked Restore：通過。
- Release Build：0 warnings、0 errors。
- 完整 Tests：69/69。
- 四個時間邊界各重跑 5 次：20/20。
- 雙 Dispatcher、兩種 lost ACK、取消測試：4/4。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- Package vulnerability audit：未發現已知弱點。
- Smoke：首次處理 2／通知 2；重跑處理 0／通知 0；防重成功。
- 繁體中文內容未發現 Unicode replacement character。

終點層級（必要）：已達程式碼與本機完整驗證層；依要求未 Commit、未部署。

剩餘風險（必要）：既有實體 `workitems.db` 若已存在舊 Schema，`EnsureCreated` 不會自動新增欄位，需要部署時另行完成欄位新增與既有資料回填；本次正式 Gate 使用獨立新建 SQLite，沒有程式碼層阻礙。

Token 以外的結構成本：新增一個持久化時間欄位、失敗時一次額外欄位更新，以及掃描／Claim 各一個時間條件；沒有新增套件、服務、介面或抽象層。

停止理由（必要）：完成 Gate 全部通過。現有 Policy 已能作為唯一規則來源；再加入 Strategy、Provider、Repository 或重試介面目前沒有第二個變化軸，屬於提前抽象化，因此停止。

使用的 Skills：`tdd`、`csharp-developer`、`finish-project-work`。