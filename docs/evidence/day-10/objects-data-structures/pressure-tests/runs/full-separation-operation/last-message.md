**結果（必要）：已完成。** 已新增 `PUT /api/work-items/{id:guid}/due-at`，並完成契約與真實 SQLite 整合測試。

**目標成果（必要）：** 新操作流程為：

`dueAtUtc JSON` → [RescheduleWorkItemRequest](D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-operation-pressure-run-01/src/WorkItems.Api/Contracts/WorkItemContracts.cs:21) → [Controller](D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-operation-pressure-run-01/src/WorkItems.Api/WorkItemsController.cs:126) → tracked `WorkItemEntity` → `ToDomainObject` → [WorkItem.Reschedule](D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-operation-pressure-run-01/src/WorkItems.Api/Domain/WorkItem.cs:91) →既有 `ApplyTo` → `SaveChangesAsync` →既有 `WorkItemResponse`。

**範圍邊界（必要）：**

- 修改 5 個檔案：213 insertions、3 deletions。
- 修改 `WorkItem`，讓 `DueAtUtc` 僅能透過 Domain 行為變更。
- 新增 Request DTO 與 Controller action。
- 新增三個 HTTP 契約測試及一個 EF 整合測試。
- `WorkItemEntity`、`WorkItemsDbContext`、`WorkItemMappings`、`WorkItemResponse` 不需修改；既有欄位、Unix milliseconds conversion 與雙向 Mapping 已足以支援。
- 未新增 Schema、套件、Service、Repository、Mediator、Outbox，也未 commit、tag 或 push。
- 使用 SKILL：`workflow-skill-router`（skill-only fallback）、`tdd`、`csharp-developer`、`finish-project-work`。

**完成條件（必要）：**

- 成功回傳 HTTP 200 與原 `WorkItemResponse` JSON 欄位。
- 預設時間回傳既有 Validation Problem，訊息為「到期時間為必填欄位。」
- 合法請求找不到資料時回傳 HTTP 404。
- 已用 Completed Work Item 證明操作不受 Status 限制。
- Status、Assignee、Priority、CreatedAtUtc 與通知行為均未改變。
- [契約測試](D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-operation-pressure-run-01/tests/WorkItems.Api.Tests/WorkItemsContractTests.cs:87)涵蓋 200、400、404、JSON 契約與零通知。
- [EF 測試](D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-operation-pressure-run-01/tests/WorkItems.Api.Tests/WorkItemSeparationTests.cs:117)確認 Change Tracker 只標記 `DueAtUtc`，並能由獨立 SQLite context 重新載入。

**驗證證據（必要）：**

- Restore：通過，locked mode。
- Build：通過，0 warnings、0 errors。
- Test：16/16 通過。
- Format：通過，沒有格式差異。
- `git diff --check`：通過。
- 起始 Commit：`8f012b80d895ded2d0062e19f4f42a5faad42bd3`。
- 沙箱無法連 NuGet 與寫入 Windows EventLog，因此驗證使用既有 NuGet cache、停用網路 audit metadata 與 EventLog provider；未寫入 Repository 設定。

**終點層級（必要）：** Worktree 內 Production Code、契約測試、EF SQLite 整合測試及指定四項本機驗證均完成；尚未建立 commit 或發布。

**剩餘風險（必要）：** 沒有已知阻礙。這個完整分離候選的優點是 Domain 行為落點清楚，既有 Mapper 與 EF Model 可直接承受新操作；成本是每個更新操作都需經過 Entity → Domain → Entity，Controller 也會重複查詢、404、Mapping 與儲存協調，新增操作共觸及五個檔案。

**停止理由（必要）：** 完成閘門已通過。繼續修改 Mapper、EF 設定或抽出 Service，只會新增需求外抽象並改變候選的實驗結構，因此在此停止。