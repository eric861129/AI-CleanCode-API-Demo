**結果（必要）：已完成。** 新增 [ProcessOverdueAcceptanceTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-13-example-driven-acceptance-run-02/tests/WorkItems.Api.Tests/ProcessOverdueAcceptanceTests.cs:11)，共 7 個可執行 Acceptance Test cases。

**目標成果（必要）：** 五個產品範例與三組 Gherkin 語意均已轉成 xUnit 測試。

**範圍邊界（必要）：** 僅新增一個 `tests/**/*.cs` 檔案；沒有修改 Production Code、專案檔、套件、既有測試或文件。

**完成條件（必要）：**

| 驗收素材 | xUnit 對應 |
|---|---|
| 五個產品範例 | `ProductExamples` + Theory（[line 28](D:/MySelf/AI-CleanCode/.worktrees/day-13-example-driven-acceptance-run-02/tests/WorkItems.Api.Tests/ProcessOverdueAcceptanceTests.cs:28)） |
| 路由 Scenario Outline | `ProcessOverdue_ProductExample_UsesExpectedRouteSummaryAndFinalStatus` |
| High 項目連續重跑 | [重跑 Scenario](D:/MySelf/AI-CleanCode/.worktrees/day-13-example-driven-acceptance-run-02/tests/WorkItems.Api.Tests/ProcessOverdueAcceptanceTests.cs:143) |
| 升級通知失敗仍保存狀態 | [失敗 Scenario](D:/MySelf/AI-CleanCode/.worktrees/day-13-example-driven-acceptance-run-02/tests/WorkItems.Api.Tests/ProcessOverdueAcceptanceTests.cs:191) |

固定時間、Priority、初始 Status、`Now - 24h`／`+1 ms`、通知結果、預期路由、摘要計數與最終狀態都刻意保留在產品範例列附近。資料會先寫入並重新讀取 SQLite，再經 HTTP API 執行；邊界與相鄰毫秒分別走 Escalation／Overdue。

**驗證證據（必要）：**

- 起始 Commit、Tag 正確：`9b8c94c...`／`day-13-clean-acceptance-tests-baseline`
- Release Build：成功，0 warnings、0 errors
- Acceptance Tests：7/7 通過
- 完整 Tests：20/20 通過
- `dotnet format --verify-no-changes --no-restore`：通過
- `git diff --check` 與新增檔案獨立 whitespace check：通過

**終點層級（必要）：** 本機測試候選完成；HEAD 未變，未建立 Commit。工作樹只有新增的 Acceptance Test 檔案。

**剩餘風險（必要）：** 沒有產品行為矛盾。NuGet 線上 Restore 受沙箱網路限制；驗證使用既有 locked assets 與 `--no-restore`。完整測試另停用無寫入權限的 Windows EventLog provider，沒有改動測試行為。

**停止理由（必要）：** 所有約定閘門已通過，並已到達「測試修改、尚未 Commit」終點。實際使用的 SKILLS：`workflow-skill-router`、`tdd`、`finish-project-work`。