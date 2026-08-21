- **結果（必要）**：已完成未提交候選。Demo 與 Queued 可透過 `Notification:Provider` 切換，未設定時仍使用 Demo。

- **目標成果（必要）**：[NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/interface-first-solid-run-03/src/WorkItems.Api/Notifications/NotificationGateway.cs:25) 新增一般逾期與升級通知小介面；`INotificationGateway` 組合兩者，Demo／Queued 均可替換。

- **範圍邊界（必要）**：[OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/interface-first-solid-run-03/src/WorkItems.Api/OverdueWorkItemProcessor.cs:13)、[Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/interface-first-solid-run-03/src/WorkItems.Api/Program.cs:22) 及兩個測試檔有修改。未變更 HTTP Contract、Schema、設定 JSON、文件、Script，也未新增套件或架構層。

- **完成條件（必要）**：Provider 契約、取消傳播、`[notify-fail]`、預設 Demo、明確 Demo／Queued 解析及既有逾期行為均成立。測試位於 [NotificationProviderTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/interface-first-solid-run-03/tests/WorkItems.Api.Tests/NotificationProviderTests.cs:13)。

- **驗證證據（必要）**：
  - TDD Red：先後出現缺少 Queued 的 `CS0246`，以及 Queued 設定錯誤解析為 Demo。
  - Release build：0 warnings、0 errors。
  - 完整 Tests：36/36 通過。
  - `dotnet format --verify-no-changes`：通過。
  - `git diff --check`，含未追蹤新測試檔的額外檢查：通過。
  - Baseline smoke：通過，重跑時保留重複通知行為。
  - 五個修改檔均通過嚴格 UTF-8 解碼。

- **終點層級（必要）**：本機程式碼與驗證完成；未 stage、未 Commit、未部署。

- **剩餘風險（必要）**：套件弱點查詢因沙箱無法連線 `api.nuget.org`，以 `NU1900` 結束，因此不能宣稱弱點掃描通過；其餘要求的驗證皆已通過。

- **停止理由（必要）**：工作單完成條件已達成，依要求停在未提交候選，等待主流程獨立驗證與保存。

使用 Skills：`tdd`、`csharp-developer`、`finish-project-work`。

