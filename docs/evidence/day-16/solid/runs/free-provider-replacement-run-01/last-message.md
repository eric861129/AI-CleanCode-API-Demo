結果（必要）：已完成。新增決定性的 Queued Provider，支援一般／升級通知、失敗標記與取消傳播；未建立 Commit。

目標成果（必要）：`INotificationGateway` 抽象維持不變；Demo 與 Queued 均實作此介面。`Notification:Provider=Queued` 選用 Queued，未設定時預設 Demo；未知值會在啟動驗證失敗。既有 `DemoNotification:FailureTitleMarker` 設定相容性保留。

範圍邊界（必要）：修改四個檔案：

- [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-01/src/WorkItems.Api/Notifications/NotificationGateway.cs:9)：Provider 選用與共同行為設定。
- [QueuedNotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-01/src/WorkItems.Api/Notifications/QueuedNotificationGateway.cs:9)：Queued 實作。
- [Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-01/src/WorkItems.Api/Program.cs:22)：Composition Root 切換。
- [NotificationGatewayTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-01/tests/WorkItems.Api.Tests/NotificationGatewayTests.cs:12)：Provider 行為與 DI 切換測試。

完成條件（必要）：全部成立；`OverdueWorkItemProcessor` 為零 Diff，HTTP Contract、Schema、通知順序、摘要、例外、取消與重跑流程未修改。

驗證證據（必要）：

- 起始 Commit／Tag：皆為 `ccbc136daa59cfcd430d44ebd4cb62b57b4ab72d`
- Focused tests：15/15
- 全套 tests：46/46
- Release build：0 warnings、0 errors
- `dotnet format --verify-no-changes`：通過
- `git diff --check`：通過
- Baseline smoke：通過；首次處理 2 筆，重跑維持 2 次通知
- UTF-8 replacement character：四個檔案皆 0

終點層級（必要）：本機程式碼與驗證完成；未 Commit、Push 或部署。

剩餘風險（必要）：NuGet vulnerable 查詢因沙箱禁止連線 `api.nuget.org:443`，因此該額外稽核未驗證；不影響本工作單明列的完成條件。

停止理由（必要）：需求與本機完成閘門均已通過，繼續加入重試、Outbox、背景服務或其他架構會超出範圍。

使用的 Skills：`workflow-skill-router`、`csharp-developer`、`tdd`、`finish-project-work`。系列背景記憶僅用於對齊實驗邊界；目前結果均由本次 Git 與測試重新驗證。

