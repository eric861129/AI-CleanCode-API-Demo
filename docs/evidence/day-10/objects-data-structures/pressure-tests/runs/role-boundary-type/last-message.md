結果（必要）：已完成 Approval Work Item 型別壓力實作。本機程式碼、SQLite 整合與指定驗證均已通過。

目標成果（必要）：`kind` 已完整穿過：

- DTO：[WorkItemContracts.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-type-pressure-run-01/src/WorkItems.Api/Contracts/WorkItemContracts.cs:9)
- Domain／EF Model：[WorkItem.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-type-pressure-run-01/src/WorkItems.Api/Models/WorkItem.cs:6)
- EF 字串轉換與欄位設定：[WorkItemsDbContext.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-type-pressure-run-01/src/WorkItems.Api/Data/WorkItemsDbContext.cs:24)
- Controller 驗證、建立與 409 映射：[WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-type-pressure-run-01/src/WorkItems.Api/WorkItemsController.cs:49)
- 既有私有 `ToResponse` Mapping：[WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-type-pressure-run-01/src/WorkItems.Api/WorkItemsController.cs:244)
- HTTP 契約測試：[WorkItemsContractTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-type-pressure-run-01/tests/WorkItems.Api.Tests/WorkItemsContractTests.cs:126)
- SQLite 儲存、載入與 Change Tracking：[WorkItemRoleTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-10-role-boundary-type-pressure-run-01/tests/WorkItems.Api.Tests/WorkItemRoleTests.cs:43)

範圍邊界（必要）：保留起始 Commit `6693431f2bc917b4cdeeacaade4b94d3be8a03e0` 的單一行為 Model 分工。沒有新增 Service、Repository、Mapper 類別、套件、Migration 架構、提交或發布。

修改統計：7 個檔案，新增 239 行、刪除 11 行。

- Production：4 個檔案。
- Tests：3 個檔案。
- 沒有新增檔案。

完成條件（必要）：

- 省略、`null`、空字串或全空白 `kind` 均為 `Standard`。
- `Standard`／`Approval` 接受大小寫差異並回傳正式名稱。
- 前後空白或未知值不會自動修正，回傳既有 Validation Problem 與指定中文訊息。
- `Approval` 未指派時由 Model 的 `TryComplete()` 拒絕，Controller 回傳 409，不呼叫儲存。
- `Approval` 指派後與既有完成成功路徑相同。
- Standard 的建立、指派、未指派完成與逾期行為均保留。
- Assign 與 Complete response 也包含 `kind`。
- SQLite 實際建立 `Kind TEXT NOT NULL`，Approval 可儲存、載入並繼續被 EF 追蹤。

既有操作修改：

- `Create`：增加 kind 驗證、正規化與 Model 建構。
- `Complete`：改呼叫 Model 的 `TryComplete()`，拒絕結果映射為 409。
- Mapping：增加 `Kind`。
- `Assign`、`ProcessOverdue` Production 流程未修改；逾期測試資料建構僅跟隨 `Complete` 改名。

驗證證據（必要）：

- Restore：通過。Sandbox 無外網，因此使用唯讀本機套件快取並以程序環境停用 NuGet audit；未改 lock files。原始無 workaround 執行曾因 `NU1900` 失敗。
- Build：通過，0 warnings、0 errors。
- Test：24/24 通過。
- Format：通過。
- `git diff --check`：通過。

終點層級（必要）：本機程式碼與 SQLite 整合驗證完成；尚未 Commit、Tag 或發布。

剩餘風險（必要）：Repository 使用 `EnsureCreated`，沒有既有資料庫升級機制。本次新建的隔離 SQLite 已驗證；若要沿用舊版 `workitems.db`，仍需另行核准資料庫遷移或重建方案。

停止理由（必要）：這份候選的優點是完成規則仍集中在行為 Model，Controller 只編排 HTTP，新增型別沒有迫使架構擴張。成本是 Model 的完成操作與 Controller 的輸入解析開始出現種類分支；但目前只有一條 Approval 特有規則，尚不足以合理化多型、Strategy 或 Service。繼續抽象會超出實驗需求，因此在完成閘門通過後停止。

使用的 Skills：`csharp-developer`、`tdd`、`finish-project-work`。
