結果（必要）：已完成本機候選。新增決定性的 Queued Provider，且未建立 Commit；`HEAD` 仍為 `ccbc136daa59cfcd430d44ebd4cb62b57b4ab72d`。

目標成果（必要）：`INotificationGateway` 抽象保持不變，Demo／Queued 均支援一般與升級通知、`[notify-fail]` 失敗結果及取消傳播。[NotificationGateway.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-03/src/WorkItems.Api/Notifications/NotificationGateway.cs:9)

範圍邊界（必要）：Composition Root 透過 `Notification:Provider` 選擇 concrete provider；未設定時由 `NotificationOptions.Provider` 預設 Demo。`OverdueWorkItemProcessor` 零 Diff，未新增網路、重試、Outbox 或背景服務。[Program.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-03/src/WorkItems.Api/Program.cs:16)

修改檔案：

- [NotificationGateway.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-03/src/WorkItems.Api/Notifications/NotificationGateway.cs:9)：共同設定與 Queued Provider。
- [Program.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-03/src/WorkItems.Api/Program.cs:26)：DI 切換位置。
- [appsettings.json](/D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-03/src/WorkItems.Api/appsettings.json:5)：共同 Notification 設定；刻意不指定 Provider。
- [NotificationProviderTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-16/free-provider-replacement-run-03/tests/WorkItems.Api.Tests/NotificationProviderTests.cs:15)：Provider 解析及替換契約矩陣。

完成條件（必要）：第二 Provider、Demo／Queued 切換、預設 Demo、兩種通知、成功／失敗／取消測試均成立；既有 HTTP、DB、摘要、例外、儲存順序與重跑行為保持。

驗證證據（必要）：

- Release build：0 warnings、0 errors。
- 完整 Tests：46/46 通過，基準為 31/31。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- Baseline smoke：通過；第二次執行 `processed=0`、通知仍重試 2 次。
- Locked restore：通過；未變更套件或 lock file。
- `dotnet list package --vulnerable`：因沙箱無法連線 NuGet，以 `NU1900` 結束，未宣稱通過。

終點層級（必要）：完成未提交的本機程式碼候選；未 Commit、Push、部署或執行外部 UAT。

剩餘風險（必要）：只有線上 NuGet 弱點資料未能取得；程式碼完成條件沒有已知阻礙。

停止理由（必要）：使用者要求的 Tests、format、Diff 與 smoke 閘門均已通過，且明確要求不要建立 Commit，因此停止修改。

實際使用的 Skills：`workflow-skill-router`、`tdd`、`csharp-developer`、`codebase-design`、`finish-project-work`。其中 `codebase-design` 是探索後加入，用來確認既有 `INotificationGateway` 就是應保留的替換 seam。

