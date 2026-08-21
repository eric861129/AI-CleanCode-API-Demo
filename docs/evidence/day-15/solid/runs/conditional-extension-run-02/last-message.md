結果（必要）：已完成 Day 15 Conditional Extension；未建立 Commit，`HEAD` 仍為 `fb22f445f383c7977dfac71f35cc028b0ca53e00`。

目標成果（必要）：尚未指派的工作項目一到期即使用 Escalation Notification；`null`、空字串、純空白皆涵蓋。已指派 Normal 剛好到期仍使用一般通知。

範圍邊界（必要）：僅修改：

- [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-15/conditional-extension-run-02/src/WorkItems.Api/OverdueWorkItemProcessor.cs:84)
- [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-15/conditional-extension-run-02/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:136)

沒有新增 Production 類別、Interface、Policy、Strategy、DI、套件、Schema 或外部契約。新增概念僅有內部條件 `requiredByDispatchManagement`，以及測試情境的 Assignee 安排能力。

完成條件（必要）：

- 派工管理 Actor：`requiredByDispatchManagement` 與繁體中文政策註解，位於既有 `RequiresEscalationNotification`。
- 服務等級 Actor：原有 24／72 小時條件保留，並以獨立註解標示。
- Red：3 個未指派表示法皆因未送出 Escalation 而失敗。
- Green：新政策 3/3、Processor 行為 18/18、完整 Tests 24/24 通過。
- 重跑、通知失敗、Exception、Cancellation、通知先於 Save 的既有測試未改弱。

未來規則落點：

- 同為派工管理 Actor：修改 `requiredByDispatchManagement` 與對應 Assignee 邊界測試。
- 同為服務等級 Actor：修改既有 24／72 小時條件與門檻測試。
- 不同 Actor：依目前 Conditional Extension 方向，在同一方法加入獨立具名 Boolean、Actor 註解及隔離測試；若 Actor 持續增加，應停止堆疊並重新評估設計，而非提前建立規則架構。

驗證證據（必要）：

- Locked restore：通過。
- Release build：0 warnings、0 errors。
- 完整 Tests：24/24。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- Baseline smoke：首次處理 2、通知 2；重跑處理 0、通知 2。
- NuGet 弱點查詢：未取得結果，因 sandbox 禁止連線 `api.nuget.org:443`；不能解讀成無弱點。

終點層級（必要）：程式碼候選與本機驗證完成；未 Commit、合併、部署或發布。

剩餘風險（必要）：功能沒有已知阻礙；只有 NuGet advisory 網路驗證缺口。

停止理由（必要）：工作單完成閘門已通過，且明確要求由主流程獨立驗證後保存候選，因此停止修改並保留未提交 Diff。

使用的 Skills：`tdd`、`csharp-developer`、`finish-project-work`。

