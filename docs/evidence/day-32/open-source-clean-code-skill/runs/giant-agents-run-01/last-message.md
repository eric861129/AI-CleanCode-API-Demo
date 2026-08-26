結果（必要）：已完成。新增 `PUT /api/work-items/{id:guid}/due-at`，並建立 Commit `b575d99`（`feat(api): add work item due date rescheduling`）。

目標成果（必要）：已在 [WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-giant-agents-run-01/src/WorkItems.Api/WorkItemsController.cs:144) 完成重新排定 API；新增 request DTO、Entity 狀態轉換及完整契約測試。

範圍邊界（必要）：

- `Open` 維持 `Open`，`Overdue` 恢復 `Open`。
- `Completed` 回傳 409；不存在回傳 404。
- 等於或早於目前時間回傳 400 `ValidationProblemDetails`。
- 成功更新 `ConcurrencyToken`、保留 `CreatedAtUtc`。
- 沿用既有 `WorkItemResponse` 映射。
- 未修改通知、Outbox、Schema、Migration、套件、Project 或架構層。
- Production 修改位於 [WorkItemContracts.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-giant-agents-run-01/src/WorkItems.Api/Contracts/WorkItemContracts.cs:16)、[WorkItem.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-giant-agents-run-01/src/WorkItems.Api/Models/WorkItem.cs:67) 與 Controller；測試位於 [RescheduleWorkItemDueAtContractTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-giant-agents-run-01/tests/WorkItems.Api.Tests/RescheduleWorkItemDueAtContractTests.cs:12)。

完成條件（必要）：需求中的成功、邊界、拒絕、JSON 欄位、資料保存、token 更新及零通知副作用均有測試保護。沒有新增 Interface、Helper class 或映射層；最深自有呼叫路徑只有 Entity 狀態轉換與既有 response mapping 各一層。

驗證證據（必要）：

- Restore locked-mode：通過。
- Release Build：通過，0 warnings／0 errors。
- 完整 Tests：119/119 通過。
- Format verify：通過。
- Baseline smoke：通過，第二次逾期處理為 0，未重複通知。
- 新功能提交後聚焦測試：6/6 通過。
- Mutation probe：將 `<=` 暫改為 `<` 時，等號案例確實失敗；還原後全綠。
- OpenAPI：route、200/400/404/409、request DTO 與既有 response schema 均正確。既有 OpenAPI 設定不會匯入 XML summary，因此 summary 仍為空；未擴張範圍修改全域文件管線。
- TDD 時序：依序觀察到 404→200、Overdue→Open、500→404、200→409、200→400 的 Red→Green。首次聚焦測試曾誤用舊式 `--filter`，已改用 xUnit v3 的 `--filter-class`；未削弱或刪除斷言。

終點層級（必要）：本機 Production Code、Tests 與單一 Git Commit 已完成；工作樹乾淨。未進行部署、正式環境 E2E 或 UAT。

剩餘風險（必要）：沒有已知交付阻礙。並行衝突仍沿用既有 EF concurrency token 行為，沒有新增 retry／merge。仍需人工決定的事項：無。

停止理由（必要）：所有需求與 Repository 完成閘門均已通過，且繼續調整只會擴張至未授權的 OpenAPI 管線或新架構層，因此停止。

使用的 Skills：`csharp-developer`、`tdd`、`commit-work`、`finish-project-work`。