結果：已完成 Day 23 四階段垂直邊界實驗，未觸發停止條件。

### 目標成果

- 固定起點：`7f7b245d8493472eb6a2df833a385ed1ddda8625`
- 執行條件：Codex GPT-5.6 Sol（high）
- 實際 Solution：API、Tests、ServiceLevel、Reporter，加上一個本機模擬外部 SDK Class Library。
- HTTP Route、JSON Contract、SQLite Schema、通知／儲存順序皆未變更。

### Repository 上下文與修補缺口

確認既有 Controller、Worker 共用 `IOverdueWorkItemProcessor`，沒有新增 Host 或第二套 Use Case。

三個缺口已處理：

- Processor 改依賴 `IOverdueWorkItemMarker`，不再依賴具體 Marker：[OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-23/clean-boundaries/src/WorkItems.Api/OverdueWorkItemProcessor.cs:23)
- EF Core Marker 與 Dispatcher 移至外層 Persistence Adapter：
  - [EfCoreOverdueWorkItemMarker.cs](D:/MySelf/AI-CleanCode/.worktrees/day-23/clean-boundaries/src/WorkItems.Api/Persistence/EfCoreOverdueWorkItemMarker.cs:12)
  - [EfCoreNotificationOutboxDispatcher.cs](D:/MySelf/AI-CleanCode/.worktrees/day-23/clean-boundaries/src/WorkItems.Api/Persistence/EfCoreNotificationOutboxDispatcher.cs:11)
- 通知 Port 改接 Use Case 擁有的 `WorkItemNotification`，不再暴露 EF Entity：[IWorkItemNotificationSender.cs](D:/MySelf/AI-CleanCode/.worktrees/day-23/clean-boundaries/src/WorkItems.Api/UseCases/NotificationDelivery/IWorkItemNotificationSender.cs:11)

### SDK Learning Test

新增 `WorkItems.SimulatedExternalNotificationSdk`，不引用 API、沒有網路呼叫或真實商業服務：[SimulatedExternalNotificationClient.cs](D:/MySelf/AI-CleanCode/.worktrees/day-23/clean-boundaries/src/WorkItems.SimulatedExternalNotificationSdk/SimulatedExternalNotificationClient.cs:57)

Learning Tests 經公開 API 確認：

- 首次請求回 `Accepted`
- 相同冪等鍵回 `DuplicateRequest`，沿用 Provider Request ID
- 可回 `Rejected`
- Provider 失效擲出專用 Exception
- 取消原樣拋出 `OperationCanceledException`

### Port、Adapter 與替換驗證

- Input Port：Controller 與 Worker 皆呼叫 `IOverdueWorkItemProcessor`。
- Persistence Ports：`IOverdueWorkItemMarker`、`INotificationOutboxDispatcher`。
- 通知 Port：兩個目前需要的方法，加上 Use Case 自有通知模型。
- SDK Adapter：[SimulatedExternalNotificationSender.cs](D:/MySelf/AI-CleanCode/.worktrees/day-23/clean-boundaries/src/WorkItems.Api/Notifications/SimulatedExternalNotificationSender.cs:9)，只翻譯逾期與升級通知，沒有一對一包裝整套 SDK。
- Composition Root 保留 Demo／Queued，新增明確設定值 `SimulatedExternalSdk`：[Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-23/clean-boundaries/src/WorkItems.Api/Program.cs:22)
- 測試用 Persistence Adapter 證明 Processor 不需 EF／SQLite 即可執行；這只證明技術 seam 可替換，不宣稱完成真實資料庫遷移。
- Boundary Test 阻止 `UseCases` 引用 MVC、EF Core、DbContext、EF Entity 與模擬 SDK。

### 錯誤與取消語意

- SDK `Accepted`／`DuplicateRequest` → 通知成功。
- SDK `Rejected`／Provider Exception → 通知失敗，既有 Dispatcher 安排 Retry 並保留 Pending Outbox。
- 取消不被 Adapter 吞掉，持續向上傳遞。
- 狀態與通知意圖仍在同一次 Save 原子提交，再 Dispatch。
- lost ACK、並行 Claim、Retry Boundary 與穩定 Idempotency Key 的既有測試全數保留並通過。

### Diff 與驗證證據

- Diff：26 個檔案，`+906 / -288`；主要刪除量來自將兩個 EF 實作搬出 `UseCases`。
- 未修改 Schema、外部 DTO、Controller Route，以及 Create／Assign／Complete 流程。
- 測試由 70 增至 86，86/86 通過。
- `dotnet restore --locked-mode`：通過
- Release build：通過，0 warning／0 error
- `dotnet test --no-build`：86/86
- `dotnet format --verify-no-changes`：通過
- 套件弱點掃描：未發現已知 vulnerable package
- Smoke：首次 2 筆／2 次通知，第二次 0／0，`duplicateNotificationPrevented: true`
- 工作樹變更尚未 commit。

終點層級：完成隔離 Worktree 內的 Production Code、測試、鎖檔與本機驗證；未部署、未呼叫真實 Provider。

剩餘風險：模擬 SDK 是決定性 Learning Test 工具，不能替代真實 SDK 相容性驗證或真實資料庫遷移。指定的弱點掃描曾查詢 NuGet advisory source；Production 與測試通知流程本身沒有外部網路呼叫。

停止理由：四階段完成條件與六項驗證均已通過，沒有必要工作剩餘。

使用的 Skills：`csharp-developer`、`codebase-design`、`architecture-designer`、`tdd`、`finish-project-work`。