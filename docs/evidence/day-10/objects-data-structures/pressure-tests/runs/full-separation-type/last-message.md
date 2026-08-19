結果（必要）：已完成 Approval Work Item 型別壓力需求；共修改 8 個檔案，`+274 / -7`，未新增套件、架構層或修改 lock file。

目標成果（必要）：`kind` 已完整穿過：

- 契約：[WorkItemContracts.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-type-pressure-run-01/src/WorkItems.Api/Contracts/WorkItemContracts.cs:10) 支援省略／空白預設 Standard，Response 新增 kind。
- Domain：[WorkItem.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-type-pressure-run-01/src/WorkItems.Api/Domain/WorkItem.cs:6) 新增 `WorkItemKind`，並由 `TryComplete()` 封裝 Approval 指派限制。
- EF：[WorkItemEntity.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-type-pressure-run-01/src/WorkItems.Api/Data/WorkItemEntity.cs:21) 與 [WorkItemsDbContext.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-type-pressure-run-01/src/WorkItems.Api/Data/WorkItemsDbContext.cs:23) 使用必要的 SQLite TEXT 欄位保存種類。
- Mapping：[WorkItemMappings.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-type-pressure-run-01/src/WorkItems.Api/Mappings/WorkItemMappings.cs:18) 涵蓋 EF ↔ Domain、tracked entity 同步及 Response。
- Controller：[WorkItemsController.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-type-pressure-run-01/src/WorkItems.Api/WorkItemsController.cs:42) 負責輸入正規化、Validation Problem 與 409 映射。
- 測試：[WorkItemsContractTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-type-pressure-run-01/tests/WorkItems.Api.Tests/WorkItemsContractTests.cs:42) 與 [WorkItemSeparationTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-full-separation-type-pressure-run-01/tests/WorkItems.Api.Tests/WorkItemSeparationTests.cs:121) 涵蓋 HTTP 契約、SQLite 儲存與 Change Tracking。

範圍邊界（必要）：既有 Create 增加 kind 驗證與預設值；Complete 增加 Approval 指派條件。Assign、逾期、通知、儲存順序及 Standard 行為沒有新增分支，只透過既有 Mapper 攜帶 kind。未建立 Service、Repository、Mediator、Outbox、Migration 或額外 Pattern。

完成條件（必要）：

- 省略／空白 → Standard：通過。
- Standard／Approval 不分大小寫：通過；回傳 canonical casing。
- `" Approval "` 等額外修正：400，訊息「種類只接受 Standard 或 Approval。」。
- Approval 未指派完成：409，狀態維持 Open。
- Approval 指派後完成：200／Completed。
- Standard 未指派仍可完成：通過。
- SQLite 儲存、重新載入、EF Change Tracking：通過。
- 既有回歸測試：通過。

驗證證據（必要）：

- Restore：原始環境因離線 NuGet Audit 產生 NU1900；指定本機套件快取並以 `NuGetAudit=false` 執行 locked restore 後成功，lock file 未變更。
- Build：成功，0 warnings、0 errors。
- Test：17/17 通過。sandbox 額外停用無權限的 Windows EventLog 輸出，未修改既有錯誤測試或 Production 行為。
- Format：通過。
- `git diff --check`：通過。

終點層級（必要）：本機 Production Code、契約測試、SQLite EF 整合測試與指定驗證完成；沒有 Commit、Tag、Push 或發佈。

剩餘風險（必要）：沒有已知程式阻礙。此 Repository 使用 `EnsureCreated`，本工作單未要求既有資料庫升級，因此沒有新增 Migration。

停止理由（必要）：這份完整分離候選的優點是 Approval 規則集中在 Domain，EF Model 仍不依賴 Domain enum，資料流也能逐層追蹤；成本是新增一個欄位便需同步修改 6 個 Production 檔案及兩組測試。現有兩種類型只有一項完成規則差異，繼續加入型別階層、策略或 Service 會是預先抽象化，因此在 17 項測試與完成閘門全數通過後停止。

本次實際使用的 Skills：`workflow-skill-router`、`tdd`、`csharp-developer`、`finish-project-work`。Router 的 personal profile 曾誤判為 KCISLK incident 路由，已明確拒絕該不相關結果，未引入事故或部署工作。
