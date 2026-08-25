**結果（必要）：已完成。** 已建立可辨識、可測試的 Notification Provider Namespace 邊界；起點與目前 HEAD 均為 `7f7b245d8493472eb6a2df833a385ed1ddda8625`。

**目標成果（必要）：**

- Composition Root：
  [Program.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-02/src/WorkItems.Api/Program.cs:16) 改由 `AddNotificationProvider()` 集中註冊。
  [NotificationProviderRegistration.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-02/src/WorkItems.Api/CompositionRoot/Notifications/NotificationProviderRegistration.cs:6) 與 [NotificationProviderOptions.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-02/src/WorkItems.Api/CompositionRoot/Notifications/NotificationProviderOptions.cs:1) 位於 `WorkItems.Api.CompositionRoot.Notifications`。
- Provider：
  Demo 的 [Gateway](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-02/src/WorkItems.Api/Notifications/Providers/Demo/DemoNotificationGateway.cs:5)／[Options](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-02/src/WorkItems.Api/Notifications/Providers/Demo/DemoNotificationOptions.cs:1) 位於 `.Providers.Demo`。
  Queued 的 [Gateway](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-02/src/WorkItems.Api/Notifications/Providers/Queued/QueuedNotificationGateway.cs:5)／[Options](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-02/src/WorkItems.Api/Notifications/Providers/Queued/QueuedNotificationOptions.cs:1) 位於 `.Providers.Queued`。
- Consumer Port 保持在 [IWorkItemNotificationSender.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-02/src/WorkItems.Api/UseCases/NotificationDelivery/IWorkItemNotificationSender.cs:3)，Dispatcher 仍只注入此 Port。
- 原合併檔 `Notifications/NotificationGateway.cs` 已移除。
- 更新 Gateway 契約測試、Provider 選擇測試與測試 Factory 的 Namespace 引用。

**範圍邊界（必要）：** 沒有修改 HTTP、JSON、Problem Details、SQLite Schema、Outbox、Atomic Claim、Lease、Retry、lost ACK、Cancellation、Idempotency Key 或副作用順序；沒有新增 Project、套件、Host、Database、Broker、部署單位，也沒有修改文件或 scripts。

**完成條件（必要）：** 五項要求均成立。新增的 [NotificationProviderDependencyTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-02/tests/WorkItems.Api.Tests/NotificationProviderDependencyTests.cs:13) 會掃描所有 `UseCases/**/*.cs`，並從 Production Assembly 自動取得 `.Notifications.Providers` 下的型別。它會阻止：

- `using WorkItems.Api.Notifications.Providers.Demo`
- `DemoNotificationGateway`、`DemoNotificationOptions`
- Queued 對應型別
- 未來新增於 Provider Namespace 的具體型別

相較原有 seam，現在除了 DI 慣例，還增加了清楚的實體位置、Namespace 方向、集中 Composition Root 與可重跑的回歸防線。

**驗證證據（必要）：**

- Locked restore：通過
- Release build：通過，0 警告、0 錯誤
- 完整測試：71/71 通過
- Notification 子集：32/32 通過
- Format：通過，無變更
- Vulnerable packages：未發現
- Smoke：第一次處理／通知 `2/2`，第二次 `0/0`，`duplicateNotificationPrevented: true`
- `git diff --check`：通過

額外子集測試第一次使用舊 `--filter` 語法時因 Microsoft.Testing.Platform 不支援而執行零項；改用 `--filter-class` 後成功，正式完整測試不受影響。

**終點層級（必要）：** 隔離 Worktree 程式碼與本機驗證完成；未 Commit、Tag、Push 或部署。

**剩餘風險（必要）：** Namespace 仍在同一 `WorkItems.Api` Assembly，沒有取得 Assembly reference、NuGet package、編譯器 Analyzer、程序、網路或 Deployment 隔離。Dependency Test 是測試階段的原始碼防線；反射、刻意的全域型別 Alias，或跳過測試仍可能繞過。

**停止理由（必要）：** 完成閘門已全部通過，且繼續拆 Assembly／Package／部署單位會超出本次明確禁止的範圍，因此停止修改。

使用的 Skills：`csharp-developer`、`codebase-design`、`finish-project-work`。