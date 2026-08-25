**結果（必要）：已完成。** 新增預設停用的排程 Worker，未建立 Commit。

**目標成果（必要）：** [OverdueProcessingWorker.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-18/continuous-worker-pressure/src/WorkItems.Api/OverdueProcessingWorker.cs:8) 啟用後立即執行，再依間隔重複執行；失敗記錄 Error Log，Host Cancellation 不會被攔截。

**範圍邊界（必要）：** HTTP 與 Worker 共用 [IOverdueWorkItemProcessor.ProcessAsync](/D:/MySelf/AI-CleanCode/.worktrees/day-18/continuous-worker-pressure/src/WorkItems.Api/OverdueWorkItemProcessor.cs:13)，既有查詢、判斷、通知、統計及儲存流程沒有複製或改序。未修改 HTTP Contract、Schema、Reporter、文件或腳本。使用 Skills：`csharp-developer`、`codebase-design`、`finish-project-work`。

**完成條件（必要）：** `OverdueProcessing` 設定、預設 `Enabled=false`、`IntervalSeconds=60`、啟用時正數驗證及 DI 註冊均已完成於 [Program.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-18/continuous-worker-pressure/src/WorkItems.Api/Program.cs:37)。[Worker Tests](/D:/MySelf/AI-CleanCode/.worktrees/day-18/continuous-worker-pressure/tests/WorkItems.Api.Tests/OverdueProcessingWorkerTests.cs:10) 證明立即呼叫、Cancellation 傳遞與預設停用。

**驗證證據（必要）：**

- Locked Restore：通過
- Release Build：通過，0 warnings、0 errors
- 完整 Tests：50/50 通過
- `dotnet format --verify-no-changes --no-restore`：通過
- `git diff --check`：通過

**終點層級（必要）：** 程式碼與本機驗證完成；未 Commit、合併或部署。

**剩餘風險（必要）：** HTTP、單一 Worker 或多個 Host Worker 可能同時選取相同資料，造成重複通知、統計重疊或 Save 競爭；目前沒有跨程序協調或 exactly-once 保證。

**停止理由（必要）：** 完成閘門已通過。Lock、Lease、Transaction、Outbox 與 Idempotency 明列不在本次範圍，加入它們會改變實驗要觀察的下一個設計壓力。