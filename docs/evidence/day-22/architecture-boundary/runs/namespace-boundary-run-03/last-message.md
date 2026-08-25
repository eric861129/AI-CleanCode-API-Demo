**結果（必要）：已完成。** 已在單一 `WorkItems.Api` Project 內建立 Notification Provider Namespace 邊界，未 Commit、Tag 或 Push；HEAD 仍是 `7f7b245d8493472eb6a2df833a385ed1ddda8625`。

**目標成果（必要）：**

- Consumer Port 保留於 [IWorkItemNotificationSender.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-03/src/WorkItems.Api/UseCases/NotificationDelivery/IWorkItemNotificationSender.cs:8)。
- `NotificationDispatchPolicy` 不引用 Provider；`NotificationOutboxDispatcher` 仍只依賴 `IWorkItemNotificationSender`。
- Demo Provider 與設定移至 `WorkItems.Api.NotificationProviders.Demo`：
  [Gateway](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-03/src/WorkItems.Api/NotificationProviders/Demo/DemoNotificationGateway.cs:5)、
  [Options](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-03/src/WorkItems.Api/NotificationProviders/Demo/DemoNotificationOptions.cs:1)。
- Queued Provider 與設定移至 `WorkItems.Api.NotificationProviders.Queued`：
  [Gateway](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-03/src/WorkItems.Api/NotificationProviders/Queued/QueuedNotificationGateway.cs:5)、
  [Options](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-03/src/WorkItems.Api/NotificationProviders/Queued/QueuedNotificationOptions.cs:1)。
- 共用選擇設定位於 [NotificationOptions.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-03/src/WorkItems.Api/NotificationProviders/NotificationOptions.cs:1)。
- Provider 設定、驗證、具體型別註冊與選擇集中於 [NotificationProviderCompositionRoot.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-03/src/WorkItems.Api/CompositionRoot/NotificationProviderCompositionRoot.cs:12)，[Program.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-03/src/WorkItems.Api/Program.cs:16) 只呼叫註冊入口。

**範圍邊界（必要）：** 更新 Provider contract／selection 測試的 Namespace，移除 `WorkItemsApiFactory` 的舊 using，加入 [NotificationProviderDependencyTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-03/tests/WorkItems.Api.Tests/NotificationProviderDependencyTests.cs:10)。未修改 Solution、csproj、Schema、HTTP／JSON／Problem Details、scripts、文件或其他 Production Project；未新增 Interface、套件、Host、Database 或部署單位。

使用的 Skills：`codebase-design`、`csharp-developer`、`finish-project-work`。

**完成條件（必要）：** Dependency Test 會阻止：

- `UseCases/NotificationDelivery` 直接、完整或相對引用 `NotificationProviders`。
- Production Project 透過其他檔案的 `global using` 將具體 Provider 偷渡進 Use Case。

相較原 seam，現在除了 DI 使用 Consumer Port，還具有可辨認的 Provider／Composition Root 位置及可重跑的依賴方向防線。

**驗證證據（必要）：**

- Locked restore：通過。
- Release build：通過，0 warnings、0 errors。
- Tests：71/71 通過。
- Format：通過，無變更。
- Vulnerable packages：未發現。
- Smoke：通過；首次處理／通知皆為 2，第二次皆為 0，`duplicateNotificationPrevented: true`。
- `git diff --check`：通過。
- 聚焦測試：16/16 通過。第一次使用舊式 `--filter` 因 MTP 不支援而執行零項、exit 5；改用 `--filter-class` 後通過，原因已確認。

**終點層級（必要）：** 完成未提交的本機 Production Code 與自動測試。Notification 仍由同一 `WorkItems.Api.dll`、Host、SQLite Database、Artifact 與部署單位執行。

**剩餘風險（必要）：** Namespace 不是 Assembly 安全邊界；尚未取得獨立 Assembly reference、Package dependency、編譯專案邊界、程序隔離、獨立版本、Artifact 或 Deployment 保護。測試是 source-level 防線，不涵蓋 reflection、dynamic 或生成程式碼。

**停止理由（必要）：** 完成閘門與全部規定驗證均已通過，沒有已知阻礙；依工作單禁止擴張範圍，因此停止修改。