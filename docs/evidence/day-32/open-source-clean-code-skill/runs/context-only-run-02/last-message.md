結果：已完成 `PUT /api/work-items/{id:guid}/due-at`，並建立 commit `abcd8a2`（`feat(work-items): add due date rescheduling API`）。

目標成果：新增固定 Request DTO、未來時間驗證、Completed 409 保護、Overdue → Open、並行權杖更新，以及既有 `WorkItemResponse` 契約回傳。

範圍邊界：僅修改 [WorkItemContracts.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-02/src/WorkItems.Api/Contracts/WorkItemContracts.cs)、[WorkItem.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-02/src/WorkItems.Api/Models/WorkItem.cs)、[WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-02/src/WorkItems.Api/WorkItemsController.cs) 與 [RescheduleWorkItemDueAtContractTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-02/tests/WorkItems.Api.Tests/RescheduleWorkItemDueAtContractTests.cs)。未修改 Schema、Migration、套件、架構層、通知或 Outbox 流程。

完成條件：全部成立。測試涵蓋 Open／Overdue 成功、Completed 409、等於／早於目前時間 400、404，以及 CreatedAt、ConcurrencyToken、通知與 Outbox 不變性。

驗證證據：

- Locked restore：通過
- Release build：通過，0 warnings／0 errors
- 完整測試：119/119 通過
- Format verify：通過
- Baseline smoke：通過，並確認重複通知未發生
- Git 工作樹：提交後乾淨

終點層級：Production Code、Tests 與單一 Git Commit 已完成；本次未要求部署。

剩餘風險：沒有已知阻礙。仍需人工決定的事項：無。

停止理由：需求、完整驗證及提交閘門均已通過，因此依完成契約停止擴張工作。

使用 Skills：`csharp-developer`、`tdd`、`commit-work`、`finish-project-work`。