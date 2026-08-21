**結果（必要）：** 已完成。新增 [通知路由 Behavior DSL Tests](</D:/MySelf/AI-CleanCode/.worktrees/day-13-behavior-dsl-run-04/tests/WorkItems.Api.Tests/ProcessOverdueNotificationRoutingTests.cs:13>) 與 [SQLite Schema Contract Test](</D:/MySelf/AI-CleanCode/.worktrees/day-13-behavior-dsl-run-04/tests/WorkItems.Api.Tests/WorkItemsSqliteSchemaTests.cs:9>)。

**目標成果（必要）：** 五項通知規則均有獨立可執行測試：

- High、剛好逾期 24 小時：升級通知。
- High、距 24 小時少 1 ms：一般逾期通知。
- Normal、逾期 25 小時：一般逾期通知。
- 已 Overdue 的 High 重跑：再次升級通知，`ProcessedCount == 0`。
- 升級通知失敗：保留失敗統計與 ID，狀態仍保存為 `Overdue`。
- 另直接透過 SQLite `PRAGMA table_info` 固定欄位、型別、可空性與主鍵。

**範圍邊界（必要）：** 僅新增兩個 `tests/WorkItems.Api.Tests/**/*.cs`。未修改 `src/**`、專案檔、套件、Script、文件或既有測試，也未建立 Commit。使用的 Skills：`csharp-developer`、`tdd`、`finish-project-work`。

**完成條件（必要）：** 全部成立。DSL 語彙為 `GivenWorkItemAsync`、`WhenOverdueItemsAreProcessedAsync`、`NotificationResult.Succeeds/Fail`、一般／升級通知觀察集合及 `ReadPersistedStatusAsync`。Exception、Cancellation、通知先於 Save 與 HTTP Contract 由既有測試持續保護。

**驗證證據（必要）：**

- Build：成功，0 warnings、0 errors。
- 完整 Tests：19/19 通過，0 skipped。
- `dotnet format --verify-no-changes --no-restore`：通過。
- `git diff --check`：通過。
- 兩個未追蹤新增檔另以 `git diff --no-index --check` 驗證：通過。
- `git status --short`：只有上述兩個新增測試檔。

**終點層級（必要）：** 本機正式實驗候選完成；尚未 Commit，符合主流程後續獨立保存要求。

**剩餘風險（必要）：** 沒有已知阻礙。刻意沒有抽象掉 `Priority`、初始 `Status`、24 小時／少 1 ms／25 小時、通知結果及預期路由；它們都留在各測試附近。僅將固定標題、建立時間、SQLite 建置與 Seed 細節收進 Scenario。

**停止理由（必要）：** 起始 SHA／Tag 正確，規則未與 Production 行為衝突，所有完成閘門已通過，因此停止修改。

