結果（必要）：已完成 `PUT /api/work-items/{id:guid}/due-at`。支援成功更新、預設值驗證與 404，並保留其他欄位及通知行為。

目標成果（必要）：

`dueAtUtc JSON → RescheduleWorkItemRequest → Controller → WorkItem.Reschedule → EF Change Tracking／SQLite → ToResponse → WorkItemResponse`

- 新 DTO：[WorkItemContracts.cs](D:\MySelf\AI-CleanCode\.worktrees\day-10-vague-oo-operation-pressure-run-01\src\WorkItems.Api\Contracts\WorkItemContracts.cs:21)
- Domain 行為：[WorkItem.cs](D:\MySelf\AI-CleanCode\.worktrees\day-10-vague-oo-operation-pressure-run-01\src\WorkItems.Api\Models\WorkItem.cs:122)
- API Endpoint：[WorkItemsController.cs](D:\MySelf\AI-CleanCode\.worktrees\day-10-vague-oo-operation-pressure-run-01\src\WorkItems.Api\WorkItemsController.cs:123)
- 契約測試：[WorkItemsContractTests.cs](D:\MySelf\AI-CleanCode\.worktrees\day-10-vague-oo-operation-pressure-run-01\tests\WorkItems.Api.Tests\WorkItemsContractTests.cs:87)
- EF／Change Tracking 測試：[WorkItemPersistenceTests.cs](D:\MySelf\AI-CleanCode\.worktrees\day-10-vague-oo-operation-pressure-run-01\tests\WorkItems.Api.Tests\WorkItemPersistenceTests.cs:52)

範圍邊界（必要）：

- 修改 5 個檔案：`142 insertions(+), 1 deletion(-)`。
- 既有型別中只修改 `WorkItem` 與 `WorkItemsController`。
- 新增 `RescheduleWorkItemRequest`。
- `WorkItemResponse`、`WorkItemsDbContext`、SQLite Schema、既有 `ToResponse` mapping 均不需修改。
- `DueAtUtc` 已有 Unix milliseconds conversion，直接沿用並由整合測試驗證。
- 未新增 Service、Repository、Mediator、套件或其他架構層；未 commit、push 或部署。
- 起始 SHA：`ee3b2322a183de0e4e077a5d7142b9b90ccd26e1`。

完成條件（必要）：

- 成功回傳 HTTP 200 與既有 Response JSON 欄位。
- 預設時間回傳既有 Validation Problem，錯誤鍵為 `DueAtUtc`，訊息為「到期時間為必填欄位。」
- 不存在的 ID 回傳 HTTP 404。
- HTTP 測試證明 Completed 項目仍可重新排定，且 Status、Assignee、Priority、CreatedAtUtc 不變、通知為零。
- EF 測試證明 Overdue 項目可重新排定、`DueAtUtc` 被標記為 Modified，儲存後能由 SQLite 重新載入。

驗證證據（必要）：

- Restore：成功。
- Release Build：成功，0 warning、0 error。
- Test：13/13 通過。
- Format：成功，無格式變更。
- `git diff --check`：通過。
- 5 個修改檔案皆通過嚴格 UTF-8 解碼。
- 沙箱最初因無權寫入 Windows Event Log 導致一項既有例外測試失敗；最終測試程序以 `Logging__EventLog__LogLevel__Default=None` 停用該 provider 後全綠，未修改 Production Code 或測試基礎設施。

終點層級（必要）：本機 Production Code、契約測試、EF SQLite 整合測試與指定驗證完成；未進入 commit、CI、部署或 UAT。

剩餘風險（必要）：沒有已知功能阻礙。這份候選的優點是 Domain Object 已持有行為，EF 又能直接追蹤，因此新增操作只需小幅穿過既有結構。成本是 Controller 再增加一組 validation／query／save 協調流程，而且外部驗證與 Domain invariant 各自保留一道檢查；操作繼續增加時，Controller 責任會持續膨脹。

停止理由（必要）：工作單完成閘門已通過。此時再抽 Service、Repository 或獨立 Mapper 並非 Reschedule 所需，且會改變候選原有 Model 分工。實際使用的 Skills：`workflow-skill-router`、`csharp-developer`、`finish-project-work`；Router 的 workspace profile 因信任根限制改採 local-control／fallback，未影響程式交付。
