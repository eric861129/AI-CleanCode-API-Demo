結果（必要）：已完成重新排定到期時間 API，並建立 commit `612fd5b`（`feat(day32): add work item due date rescheduling`）。

目標成果（必要）：新增 `PUT /api/work-items/{id:guid}/due-at`，涵蓋成功、404、Completed 409、時間驗證、Overdue 恢復 Open、ConcurrencyToken 更新及副作用隔離。

範圍邊界（必要）：修改 [Controller](<D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-01/src/WorkItems.Api/WorkItemsController.cs>)、[DTO](<D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-01/src/WorkItems.Api/Contracts/WorkItemContracts.cs>)、[WorkItem 聚合](<D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-01/src/WorkItems.Api/Models/WorkItem.cs>)及[契約測試](<D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-01/tests/WorkItems.Api.Tests/RescheduleWorkItemDueAtContractTests.cs>)。未修改通知、Outbox、Schema、Migration、套件、Project 或實驗 Fixture。使用 Skills：`csharp-developer`、`finish-project-work`、`commit-work`。

完成條件（必要）：全部成立。聚合集中處理 Completed／未來時間／狀態轉換規則；Controller 僅映射 HTTP 結果。拒絕路徑不儲存資料，成功路徑保留 `CreatedAtUtc` 並更新 `ConcurrencyToken`。

驗證證據（必要）：

- Locked restore：通過
- Release build：通過，0 warning／0 error
- 完整 Tests：119/119 通過
- 新增契約測試：6/6 通過
- Format verify：通過
- Baseline smoke：通過，第二次逾期處理為 0 且未重複通知
- Git worktree：乾淨

終點層級（必要）：Production Code、Tests 與本機 Git commit 已完成；未要求部署或推送。

剩餘風險（必要）：沒有已知阻礙。仍需人工決定的事項：無。

停止理由（必要）：所有需求、驗證及提交閘門均已通過，因此依約停止擴大修改。