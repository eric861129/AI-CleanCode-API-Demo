結果（必要）：已完成。新增可設定的逾期處理 BackgroundService，預設停用，未建立 Commit。

目標成果（必要）：[OverdueProcessingWorker.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-worker-pressure/src/WorkItems.Api/OverdueProcessingWorker.cs:8) 提供 `Enabled=false`、`IntervalSeconds=60`，啟用後立即執行、間隔執行、傳遞停止 Cancellation，並記錄執行錯誤。

範圍邊界（必要）：

- [Program.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-worker-pressure/src/WorkItems.Api/Program.cs:31)：設定綁定、啟用時驗證間隔大於 0、註冊 HostedService。
- [appsettings.json](/D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-worker-pressure/src/WorkItems.Api/appsettings.json:8)：加入安全預設值。
- [OverdueProcessingWorkerTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-worker-pressure/tests/WorkItems.Api.Tests/OverdueProcessingWorkerTests.cs:17)：新增 5 個 Worker 測試。
- 未修改 HTTP Contract、Schema、Reporter、既有通知與 Save 順序，也未加入 Lock、Outbox 或新套件。

完成條件（必要）：全部成立。HTTP Action 與 Worker 都呼叫 `OverdueWorkItemProcessor.ProcessAsync`；[HTTP 呼叫位置](/D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-worker-pressure/src/WorkItems.Api/WorkItemsController.cs:151)、[Worker 呼叫位置](/D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-worker-pressure/src/WorkItems.Api/OverdueProcessingWorker.cs:48)。

驗證證據（必要）：

- Locked Restore：通過
- Release Build：通過，0 warnings、0 errors
- 完整 Tests：39/39 通過
- `dotnet format --verify-no-changes`：通過
- `git diff --check`：通過

終點層級（必要）：本機程式碼與驗證完成；HEAD 仍為 `15aff9d4170dd09aa7f7e88a6ca4380b29f7132f`，沒有建立 Commit。

剩餘風險（必要）：HTTP、單一 Host Worker 或多個 Host Worker 仍可能同時處理相同資料，造成重複通知、重複統計或競爭寫入；目前沒有 Lock、Lease、Concurrency Token 或 Exactly-once 保證。

停止理由（必要）：完成閘門已通過。併發控制會改變下一階段要觀察的設計邊界，且被工作單明確排除，因此停在共用 Use Case 的第二入口。

使用 Skills：`csharp-developer`、`tdd`、`codebase-design`、`finish-project-work`。