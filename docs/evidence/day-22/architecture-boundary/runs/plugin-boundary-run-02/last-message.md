結果（必要）：已完成。已建立編譯期 Notification Plugin Assembly seam，起點仍為 `7f7b245d8493472eb6a2df833a385ed1ddda8625`，未 Commit、Tag 或 Push。

目標成果（必要）：

- 新增 `WorkItems.NotificationDelivery` Class Library，包含高階 [NotificationDispatchPolicy](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-02/src/WorkItems.NotificationDelivery/NotificationDispatchPolicy.cs:38) 與公開契約 [NotificationDeliveryRequest／IWorkItemNotificationSender](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-02/src/WorkItems.NotificationDelivery/NotificationDeliveryRequest.cs:9)。
- 新增 `WorkItems.NotificationProviders` Plugin Class Library，包含 [DemoNotificationProvider](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-02/src/WorkItems.NotificationProviders/DemoNotificationProvider.cs:8) 與 [QueuedNotificationProvider](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-02/src/WorkItems.NotificationProviders/QueuedNotificationProvider.cs:8)。
- 跨界資料只有 `Guid WorkItemId`、`string Title`、`string IdempotencyKey`。
- Provider → NotificationDelivery；Provider 不引用 API。API Composition Root 引用兩者並保留設定選擇。

範圍邊界（必要）：

- [Dispatcher Mapping](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-02/src/WorkItems.Api/UseCases/NotificationDelivery/NotificationOutboxDispatcher.cs:96) 是唯一 Production Mapping：EF Entity／Outbox → `NotificationDeliveryRequest`。
- [Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-02/src/WorkItems.Api/Program.cs:48) 保留 Options、Provider factory、Demo／Queued 選擇及 Composition Root。
- 同步點增加為契約 record、Dispatcher Mapping、測試 Provider；增加欄位時需同步這三處。
- 未新增套件、Schema、Host、loader、network、broker、database、部署單位，也未修改 AGENTS.md、README、docs 或 scripts。

完成條件（必要）：全部成立。Assembly Dependency Test 證明 policy／contract core 不引用 API／Plugin、Plugin 只引用 core 且不引用 API，並檢查跨界資料型別；見 [NotificationAssemblyDependencyTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-02/tests/WorkItems.Api.Tests/NotificationAssemblyDependencyTests.cs:8)。

驗證證據（必要）：

- `restore --locked-mode`：通過。
- Release build：通過，0 warnings、0 errors。
- Tests：73/73 通過。
- Format verify：通過。
- Vulnerable packages：未發現。
- Smoke：通過；首次處理 2 筆／通知 2 次，第二次皆為 0，`duplicateNotificationPrevented: true`。
- Publish：25 個檔案，15 DLL、1 executable（`WorkItems.Api.exe`）、9 個設定／符號檔；整個 publish 目錄仍是單一部署 Artifact。

終點層級（必要）：已完成本機程式碼、完整測試、Publish 與 Smoke；未進行 Commit、Tag、Push 或部署。

剩餘風險（必要）：Assembly seam 現在可防止 policy／contract 反向引用 API 或 Plugin，也阻止 Provider 接觸 EF／HTTP 型別；尚未產生獨立部署、版本自治、熱插拔、故障隔離或獨立擴縮收益。多個 DLL 只是同一部署 Artifact 的組成。

停止理由（必要）：完成閘門已通過，沒有已知阻礙，依工作單停止修改。

使用的 Skills：`architecture-designer`、`codebase-design`、`csharp-developer`、`finish-project-work`。其中 Assembly 層級自審促使 policy 與 contract 一起移入 core，避免只做到原始碼慣例、卻沒有編譯期保護。