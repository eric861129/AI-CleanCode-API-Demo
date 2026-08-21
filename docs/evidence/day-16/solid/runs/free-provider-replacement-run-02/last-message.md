結果（必要）：已完成。新增可切換的 `Queued` Provider，未建立 Commit。

目標成果（必要）：`INotificationGateway` 抽象維持不變；`DemoNotificationGateway` 與 `QueuedNotificationGateway` 均支援一般／升級通知、`[notify-fail]` 失敗與取消傳播。

範圍邊界（必要）：

- [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-02/src/WorkItems.Api/Notifications/NotificationGateway.cs:9)：Provider 設定、共同行為設定與 Queued 實作。
- [Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-02/src/WorkItems.Api/Program.cs:23)：在 Composition Root 解析 `Notification:Provider`；未設定預設 Demo，未知值啟動驗證失敗。
- [NotificationProviderTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-02/tests/WorkItems.Api.Tests/NotificationProviderTests.cs:15)：新增 15 個 Provider 契約與 DI 切換案例。
- 未修改 Processor、HTTP Contract、Database Schema、設定 JSON、AGENTS、Script 或文件。

完成條件（必要）：起始 Commit 與 Tag peel 後皆為 `ccbc136...`；明確設定 `Demo`／`Queued` 會解析為不同具體型別；未設定仍為 Demo；`OverdueWorkItemProcessor` 無 Diff。

驗證證據（必要）：

- Locked restore：通過。
- Release build：0 warning、0 error。
- 完整測試：46/46 通過。
- `dotnet format --verify-no-changes`：通過。
- Baseline smoke：通過，重跑通知行為保持不變。
- `git diff --check`：通過。
- 三個修改檔案皆無 UTF-8 replacement character。

終點層級（必要）：本機程式碼、測試與 smoke 驗證完成；未 Commit、未 Push、未部署。

剩餘風險（必要）：套件弱點查詢因環境禁止連線 `api.nuget.org:443` 而無法完成；不影響本次必要行為驗證，但屬於未取得的補充供應鏈證據。

停止理由（必要）：工作單要求的完成閘門已通過，依指示停止，不建立 Commit。

使用的 Skills：`csharp-developer`、`tdd`、`codebase-design`、`finish-project-work`。

