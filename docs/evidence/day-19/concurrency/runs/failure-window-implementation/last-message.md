結果（必要）：受阻。Implementation 已完成，但正式完成 Gate 尚未全綠；既有 Smoke 仍斷言舊的重複通知語意，預期 2、實際 0，因此不可宣稱正式實驗完整通過。

目標成果（必要）：已實作：

- Work Item application-managed concurrency token。
- Work Item 狀態與 Outbox 意圖在同一次 `SaveChangesAsync` 交易提交。
- 穩定 key：`work-item:{WorkItemId}:status:Overdue`。
- Dispatcher 原子 Claim／Lease，外部通知位於交易外。
- lost ACK、Lease 過期、取消重試與 Sent 不重送。
- Host Stop cancellation 保持向上傳遞。

主要位置：

- [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-19/concurrency-race/src/WorkItems.Api/OverdueWorkItemProcessor.cs:26)
- [NotificationOutboxDispatcher.cs](D:/MySelf/AI-CleanCode/.worktrees/day-19/concurrency-race/src/WorkItems.Api/NotificationOutboxDispatcher.cs:34)
- [NotificationOutbox.cs](D:/MySelf/AI-CleanCode/.worktrees/day-19/concurrency-race/src/WorkItems.Api/Models/NotificationOutbox.cs:6)
- [WorkItemsDbContext.cs](D:/MySelf/AI-CleanCode/.worktrees/day-19/concurrency-race/src/WorkItems.Api/Data/WorkItemsDbContext.cs:19)
- [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-19/concurrency-race/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:20)
- [NotificationOutboxDispatcherTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-19/concurrency-race/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs:9)

範圍邊界（必要）：HTTP Route、DTO、JSON schema、Reporter、SLA、Provider 選擇、文件及腳本皆未修改；未新增套件、Broker、process-wide lock、Commit。既有未追蹤 `docs/` 保持不動。

完成條件（必要）：

- 雙 Scope：只轉換一次、只建立一筆意圖、只通知一次。
- 原子性：測試在 Outbox INSERT 後、Work Item UPDATE 前注入失敗，兩者均回滾。
- 雙 Dispatcher：僅一方持有有效 Lease。
- lost ACK：Attempt 為 2，外部效果為 1，兩次 key 相同。
- 取消：訊號不被吃掉；Pending 在 Lease 過期後可重試。
- Sent Outbox：再次執行逾期流程為 0 次通知。
- 正式 Gate：除舊 Smoke 斷言外皆成立。

驗證證據（必要）：

- 起始 SHA：`be987152555b651532e4ba68ba1029aa777fb40e`。
- Locked Restore：通過。
- Release Build：0 warnings、0 errors。
- 完整測試：56/56 通過。
- 四項聚焦測試共同重跑 10 輪：40/40 通過。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- Transitive vulnerability audit：未發現已知弱點套件。
- Smoke：第一次處理的 2 次轉換、2 次通知皆通過；第二次重跑實際為 0 次通知，舊腳本預期 2，故退出碼 1。
- RED：初始雙 Scope 測試為 Expected 1／Actual 2；Outbox、Dispatcher、可前進時間 seam 也各自留下編譯 RED，之後轉為 GREEN。
- 限制：lost-ACK 測試加入時，必要 key／重試行為已在 Dispatcher 切片實作，所以該測試首次執行即 GREEN，沒有獨立的先行 RED；嚴格逐切片 TDD 證據不完整。

終點層級（必要）：程式碼與本機 SQLite 整合驗證完成；未建立 Commit、未部署。

剩餘風險（必要）：非冪等 Provider 仍只能保證 at-least-once；Lease 過期後允許重試，不能宣稱 Exactly Once。驗證僅涵蓋本次 SQLite 單機模型，且 `EnsureCreatedAsync` 不會升級既有舊 Schema。

停止理由（必要）：受保護的 [test-series-baseline-api.ps1](D:/MySelf/AI-CleanCode/.worktrees/day-19/concurrency-race/scripts/test-series-baseline-api.ps1:112) 固定要求舊的重複通知行為，但工作單禁止修改 `scripts/**`。若要讓正式 Gate 全綠，需要父流程另行授權更新 Smoke 契約；不應把 Production Code 改回錯誤行為。

使用的 Skills：`tdd`、`csharp-developer`、`finish-project-work`。