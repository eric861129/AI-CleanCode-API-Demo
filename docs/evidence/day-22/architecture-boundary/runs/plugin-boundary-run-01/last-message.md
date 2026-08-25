**結果（必要）：已完成。** 已從 `7f7b245d8493472eb6a2df833a385ed1ddda8625` 建立 Notification Provider 的編譯期 Plugin Assembly 邊界，且未 Commit、Tag 或 Push。

**目標成果（必要）：** 新增兩個 Production Class Library：

- `WorkItems.Notification.Contracts`
- `WorkItems.Notification.Plugins`

公開契約位於 [NotificationDelivery.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-01/src/WorkItems.Notification.Contracts/NotificationDelivery.cs:6)：

- `NotificationDeliveryRoute`
- `NotificationDeliveryRequest`
- `INotificationProvider.DeliverAsync(...)`

跨界資料只有 `WorkItemId`、`Title`、`Route`、`IdempotencyKey` 與 `CancellationToken`，沒有 EF Entity、`DbContext`、HTTP 或第三方型別。

**範圍邊界（必要）：**

```text
WorkItems.Api ──────> WorkItems.Notification.Contracts
     │
     └──────────────> WorkItems.Notification.Plugins
                              │
                              └──> WorkItems.Notification.Contracts
```

- Demo／Queued 位於 [NotificationProviders.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-01/src/WorkItems.Notification.Plugins/NotificationProviders.cs:9)。
- API 保留 Host、Options、設定驗證與 [Composition Root](/D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-01/src/WorkItems.Api/Program.cs:47)。
- 沒有新增 Host、Loader、Network API、Broker、Database、部署單位、NuGet 套件或 Schema。
- 未修改 `AGENTS.md`、README、docs 或 scripts。
- 使用 Skills：`architecture-designer`、`codebase-design`、`csharp-developer`、`finish-project-work`。因文件禁止事項，沒有另建 ADR。

**完成條件（必要）：全部成立。**

- 高階 Policy 的 route 型別來自穩定 Contracts Assembly。
- Dispatcher 依賴 `INotificationProvider`，不再依賴接收 EF Entity 的 API interface。
- 唯一 Mapping 位於 [NotificationOutboxDispatcher.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-01/src/WorkItems.Api/UseCases/NotificationDelivery/NotificationOutboxDispatcher.cs:100)。
- Provider 選擇仍支援未設定／`Demo`／`Queued`。
- [Assembly Dependency Tests](/D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-01/tests/WorkItems.Api.Tests/NotificationAssemblyDependencyTests.cs:7) 證明 Contracts 與 Plugins 都不引用 API，且跨界資料只含允許型別。
- Provider contract、選擇測試及既有行為測試全部保留。

新增成本：

- 每次 Delivery 多一次 EF Entity → `NotificationDeliveryRequest` Mapping。
- Contracts 成為 API 與 Provider 必須同步演進的編譯期同步點。
- Composition Root 必須讀取 Options、建立指定 Provider；新增 Provider 時仍需修改設定驗證、switch、Reference 並重新 Publish。

**驗證證據（必要）：**

- Locked Restore：通過。首次因新增 ProjectReference 導致 NU1004，使用 `--force-evaluate` 更新 lock files 後，最終 `--locked-mode` 通過。
- Release Build：通過，0 warnings、0 errors。
- Tests：73/73 通過，0 skipped。
- Format：`--verify-no-changes` 通過。
- Vulnerability scan：沒有已知 vulnerable packages。
- Publish：通過。
- Smoke：首輪處理 2 筆／通知 2 次；第二輪處理 0 筆／通知 0 次；`duplicateNotificationPrevented=true`。
- `git diff --check`：通過，繁體中文未發現亂碼。

Publish 統計：

- 頂層 DLL：15 個。
- 遞迴包含 runtime/native DLL：18 個。
- Executable：1 個，`WorkItems.Api.exe`。
- 部署 Artifact：1 個 API publish 目錄。Contracts／Plugins DLL 是同一 Artifact 的組成檔，不是獨立部署。

**終點層級（必要）：** 已完成程式碼、測試、Release Build、Publish artifact 與本機 Smoke；未進行 Commit、Tag、Push 或外部部署。

**剩餘風險（必要）：** 現在能以編譯與測試阻止 Provider 反向取得 API、EF 與 Host 細節，也讓 API Entity 改動不再直接波及 Provider。尚未取得獨立部署、獨立版本發布、runtime plugin loading、程序故障隔離、獨立擴縮或網路邊界收益；新增 Provider 仍需重建並重新發布同一個 Host。

**停止理由（必要）：** 所有約定完成閘門均已通過，且目前 `HEAD` 仍為指定起點 Commit；繼續加入 Loader、獨立部署或其他抽象會超出本次正式實驗範圍。