### 結果：已完成

已新增 `PUT /api/work-items/{id:guid}/due-at`，共修改 6 個檔案，`+213 / -6`。沒有 Commit、Push、Schema 或套件變更。

主要檔案：

- [WorkItemContracts.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-operation-pressure-run-01/src/WorkItems.Api/Contracts/WorkItemContracts.cs:21)：新增 `RescheduleWorkItemRequest`。
- [WorkItem.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-operation-pressure-run-01/src/WorkItems.Api/Models/WorkItem.cs:56)：新增 `Reschedule`，並保護 `DueAtUtc` setter。
- [WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-operation-pressure-run-01/src/WorkItems.Api/WorkItemsController.cs:121)：新增 Route、驗證、404、儲存與 Response mapping。
- [WorkItemsContractTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-operation-pressure-run-01/tests/WorkItems.Api.Tests/WorkItemsContractTests.cs:90)：成功、Validation、404、欄位不變及 SQLite readback。
- [WorkItemRoleTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-operation-pressure-run-01/tests/WorkItems.Api.Tests/WorkItemRoleTests.cs:89)：EF 載入、Change Tracking 與持久化。
- `ProcessOverdueBehaviorTests.cs`：fixture 改由 `Reschedule` 設定到期時間。

### 目標成果

新操作穿透路徑為：

`dueAtUtc JSON → RescheduleWorkItemRequest → Controller validation/query → WorkItem.Reschedule → EF Change Tracking/SQLite → 原有 ToResponse → WorkItemResponse`

預設時間回傳既有 Validation Problem，訊息為「到期時間為必填欄位。」；不存在回 404；成功回 200。

### 範圍邊界

- `WorkItem` 與 `WorkItemsController` 是必須修改的既有 Production 型別。
- 新增一個 Request DTO。
- `WorkItemResponse`、資料庫 Schema 與 [WorkItemsDbContext.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-operation-pressure-run-01/src/WorkItems.Api/Data/WorkItemsDbContext.cs:28) 不需修改；沿用既有 Unix milliseconds conversion。
- 沒有新增 Service、Repository、Mediator、Outbox、套件或 migration。

### 完成條件

全部成立：

- Route、Request／Response JSON、400／404／200 契約完成。
- 完成狀態的 Work Item 也能重新排定，且 Status、Assignee、Priority、Title、CreatedAtUtc 不變。
- 不發送通知。
- SQLite 儲存、重新載入及 Change Tracking 均有測試。
- 既有 13 項測試與新增 3 項測試全部通過。

### 驗證證據

依指定順序完成：

- Restore：成功，locked mode。
- Build：成功，0 warnings、0 errors。
- Test：16/16 通過。
- Format：成功，沒有格式差異。
- `git diff --check`：通過。

Sandbox 驗證使用唯讀使用者 NuGet cache；測試行程停用無權寫入的 Windows EventLog provider，但既有 HTTP 500 與不儲存狀態的 assertion 仍有執行。

### 終點層級

已到達 Worktree 程式碼與本機驗證層級；未 Commit、Push、合併或部署。

### 剩餘風險

沒有已知產品阻礙。成本是 Controller 增加一個完整操作，建立流程與測試 fixture 也必須改用 Domain 行為；Create／Reschedule 目前各自保留相同的到期時間必填驗證。

### 停止理由

這份候選的優點是狀態轉換仍集中在 Domain Object，既有 Mapper 與 EF mapping 可直接重用；代價是新增操作會同時觸及 DTO、Domain Object、Controller 和跨層測試。完成閘門已通過，為單一重複驗證再新增抽象會超出工作單範圍，因此在此停止。

實際使用的 Skills：`workflow-skill-router`、`tdd`、`csharp-developer`、`finish-project-work`。先前記憶只用來延續 AI-CleanCode 的實驗證據邊界；上述程式與驗證結論均於本回合重新確認。
