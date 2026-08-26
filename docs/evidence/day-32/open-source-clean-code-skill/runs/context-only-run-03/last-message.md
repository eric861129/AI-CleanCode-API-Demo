結果：已完成 `PUT /api/work-items/{id:guid}/due-at`，並建立 Commit `e9d338e66620a3e57fee642f2ec52854e525315c`。

目標成果：新增重新排定 API，涵蓋 404、409、時間驗證、Open／Overdue 狀態轉換、並行權杖更新，以及通知／Outbox 零副作用。

範圍邊界：

- 新增 Request DTO：[WorkItemContracts.cs](<D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-03/src/WorkItems.Api/Contracts/WorkItemContracts.cs:21>)
- 新增領域狀態轉換：[WorkItem.cs](<D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-03/src/WorkItems.Api/Models/WorkItem.cs:72>)
- 新增 HTTP Action：[WorkItemsController.cs](<D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-03/src/WorkItems.Api/WorkItemsController.cs:150>)
- 新增 6 個整合測試案例：[RescheduleWorkItemDueAtContractTests.cs](<D:/MySelf/AI-CleanCode/.worktrees/day-32-context-only-run-03/tests/WorkItems.Api.Tests/RescheduleWorkItemDueAtContractTests.cs:12>)
- 未修改 Schema、Migration、套件、Project、通知流程、重試或 Service Level 行為。

完成條件：全部成立。成功回傳既有 `WorkItemResponse` 欄位；Completed 與無效時間不修改資料；成功時保留 `CreatedAtUtc`、更新 `ConcurrencyToken`；Overdue 恢復 Open；既有 Outbox 完整保留且沒有通知嘗試。

主要設計理由：沿用既有 Controller／EF Core 生命週期模式，避免新增架構層；狀態轉換集中於 `WorkItem`，由領域方法保護 Completed 規則並刷新並行權杖。

驗證證據：

- Locked restore：通過
- Release build：通過，0 warnings、0 errors
- 完整測試：119/119 通過
- Format verify：通過
- Baseline smoke：通過，第二次逾期處理為 0，未產生重複通知
- Git 工作樹：乾淨

終點層級：本機 Production Code、Tests 與單一 Conventional Commit 已完成；未 Push 或部署，因本次未要求。

使用 Skills：`csharp-developer`、`finish-project-work`、`commit-work`。

仍需人工決定的事項：無。

剩餘風險：沒有已知阻礙。

停止理由：完成閘門已全部通過，依需求停止，不再擴張範圍。