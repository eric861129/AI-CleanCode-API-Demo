**結果（必要）：已完成。** 已從固定基線 `7f7b245d8493472eb6a2df833a385ed1ddda8625` 建立可驗證的 Notification Provider Namespace 邊界；HEAD 未改變，未 Commit、Tag 或 Push。

**目標成果（必要）：**

- `WorkItems.Api.NotificationProviders.Demo`
  - [DemoNotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-01/src/WorkItems.Api/NotificationProviders/Demo/DemoNotificationGateway.cs:5)
  - [DemoNotificationOptions.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-01/src/WorkItems.Api/NotificationProviders/Demo/DemoNotificationOptions.cs:1)
- `WorkItems.Api.NotificationProviders.Queued`
  - [QueuedNotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-01/src/WorkItems.Api/NotificationProviders/Queued/QueuedNotificationGateway.cs:5)
  - [QueuedNotificationOptions.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-01/src/WorkItems.Api/NotificationProviders/Queued/QueuedNotificationOptions.cs:1)
- `WorkItems.Api.Composition.NotificationProviders`
  - [NotificationProviderComposition.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-01/src/WorkItems.Api/Composition/NotificationProviders/NotificationProviderComposition.cs:5)：集中 Options 綁定、驗證、Provider 註冊與選擇。
  - [NotificationProviderOptions.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-01/src/WorkItems.Api/Composition/NotificationProviders/NotificationProviderOptions.cs:1)
- [Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-01/src/WorkItems.Api/Program.cs:16) Composition Root 簡化為 `AddNotificationProviders()`。
- 刪除原本混合三組設定與兩個 Provider 的 `Notifications/NotificationGateway.cs`。
- 更新 Provider Contract、Provider Selection 測試的 Namespace；[WorkItemsApiFactory.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-01/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs:1) 移除不必要的具體 Provider 引用。

**範圍邊界（必要）：** 沒有新增 Interface、Repository、Mapper、Domain Model、套件、Production Project、Host、Database、Artifact 或部署單位。HTTP、JSON、Problem Details、SQLite Schema、Outbox、Atomic Claim、Lease、Idempotency Key、lost ACK、Cancellation、Retry、Provider 選擇與副作用順序均未修改。

**完成條件（必要）：** [NotificationProviderNamespaceDependencyTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/namespace-boundary-run-01/tests/WorkItems.Api.Tests/NotificationProviderNamespaceDependencyTests.cs:14) 新增三項檢查：

- 具體 Sender 實作必須位於 `WorkItems.Api.NotificationProviders.*`。
- `UseCases` 檔案或宣告 `WorkItems.Api.UseCases.*` 的原始碼，不得直接、完整限定或透過 alias 引用具體 Provider Namespace。
- Production Code 不得用 `global using` 間接把具體 Provider 暴露給 Use Case。

Mutation check 實際加入 `using WorkItems.Api.NotificationProviders.Demo;` 後，依賴測試 1/1 失敗並指出 `NotificationDispatchPolicy.cs`；移除後 1/1 通過。

相較既有 seam，現在不只具備 DI 替換能力，也能自動阻止 Use Case 向具體 Provider 漂移，並讓 Provider、設定及 Composition 責任具有可搜尋的固定位置。

**驗證證據（必要）：**

- Locked Restore：成功。
- Release Build：成功，0 warnings、0 errors。
- Tests：73/73 通過。
- Format：通過，無變更。
- Vulnerable packages：未發現。
- Smoke：成功；首次處理 2、通知 2，第二次均為 0，`duplicateNotificationPrevented: true`。
- `git diff --check`：通過；未發現 Unicode replacement character。

**終點層級（必要）：** 已完成隔離 Worktree 內的程式碼與本機自動驗證；未 Commit、合併、Tag、Push 或部署。

**剩餘風險（必要）：** 這仍是同一個 `WorkItems.Api.dll` 內的 Namespace 規則，沒有 Assembly／ProjectReference、NuGet Package 或 Deployment 邊界提供編譯器與執行環境隔離；保護依賴測試持續在 CI／驗證流程中執行。

**停止理由（必要）：** 所有約定完成條件與驗證閘門已通過，沒有已知阻礙；依工作單停止，不擴張成新的 Assembly 或部署架構。

本次使用的 Skills：`codebase-design`、`csharp-developer`、`finish-project-work`。