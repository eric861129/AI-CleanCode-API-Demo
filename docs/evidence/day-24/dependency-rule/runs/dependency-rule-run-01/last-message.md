結果（必要）：已完成 Dependency Rule 假綠燈重現、紅燈驗證與真正綠燈修正。

目標成果（必要）：`OverdueWorkItemProcessor`、Use Case Port 與跨邊界資料均受 Architecture Test 保護。

範圍邊界（必要）：未改 HTTP／JSON／SQLite Schema／Outbox／Retry／Cancellation／lost ACK／Claim／Idempotency 語意，未新增套件、Migration、Assembly 或部署 Artifact。

完成條件（必要）：三階段證據與六項完整 Gate 全部成立。

驗證證據（必要）：Release Build 0 warnings／0 errors、88/88 tests passed、Format 通過、無已知 vulnerable package、Smoke 通過。

終點層級（必要）：隔離 Worktree 內程式碼與本機驗證完成；未 Commit、未 Tag、未部署。

剩餘風險（必要）：沒有已知阻礙；Source／Namespace Test 的固有限制如下。

停止理由（必要）：工作單完成閘門已通過，繼續拆分 Assembly 或新增架構只會超出本次範圍。

## 三階段證據

| 階段 | 修改 | 實際輸出 |
|---|---|---|
| 假綠燈 | 暫時讓 Processor 建構式直接接收 `WorkItemsDbContext`，不修改既有 Architecture Test | Build 成功；Production Boundary Tests 2/2 passed。證實原測試只掃 `UseCases` 目錄，漏掉根目錄協調器 |
| 紅燈 | 將協調器移入 `WorkItems.Api.UseCases.OverdueProcessing`，補強 Namespace／Source 規則，暫時保留 DbContext | Build 成功；Architecture Tests 2 passed、1 failed。訊息明確列出 `WorkItems.Api.Data` 與 `WorkItemsDbContext` 違規 |
| 真正綠燈 | 移除 DbContext，Processor 只保留兩個 Port；新增 Use Case 自有摘要，Controller 映射 HTTP DTO | 階段測試 Architecture 3/3、Processor 1/1、Controller 1/1 passed；最終完整測試 88/88 passed |

第一次使用舊 VSTest `--filter` 時，xUnit v3 Runner 明確回報未知選項且執行 0 項測試；該次沒有被當成假綠燈證據。正式證據改用 `--filter-class` 並設定最低預期測試數。

## 最終依賴方向

執行時控制流：

```text
Controller／Background Worker
  → IOverdueWorkItemProcessor
  → OverdueWorkItemProcessor
  → IOverdueWorkItemMarker
  → EfCoreOverdueWorkItemMarker → WorkItemsDbContext
  → INotificationOutboxDispatcher
  → EfCoreNotificationOutboxDispatcher
  → IWorkItemNotificationSender → Notification Adapter／SDK
```

原始碼依賴方向：

```text
Delivery／Composition Root ───────→ Use Cases
Persistence Adapter ─────────────→ Use Case Ports／Policies
Notification Adapter ────────────→ Notification Sender Port
Use Cases ───────────────────────→ BCL 與其他 Use Case 型別
Use Cases ──不依賴───────────────→ EF Core／DbContext／Entity／SDK／HTTP DTO
```

外層 Adapter 能在執行時被呼叫，是因為 [Program.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-24/dependency-rule/src/WorkItems.Api/Program.cs:70) 將 Port 綁定到具體 Adapter。執行時的動態派送不要求高階政策在原始碼中引用具體類別。

跨邊界資料 `OverdueProcessingSummary`、`NotificationDispatchSummary`、`WorkItemNotification` 均由 Use Case 擁有，只包含 `Guid`、字串、數值、`DateTimeOffset` 與陣列等 BCL 型別，沒有 ASP.NET、EF Core、Entity、DbContext 或 SDK 型別。[協調器與摘要](/D:/MySelf/AI-CleanCode/.worktrees/day-24/dependency-rule/src/WorkItems.Api/UseCases/OverdueProcessing/OverdueWorkItemProcessor.cs:13)；HTTP DTO 僅在 [Controller 映射](/D:/MySelf/AI-CleanCode/.worktrees/day-24/dependency-rule/src/WorkItems.Api/WorkItemsController.cs:149)。

## Architecture Test 的能力與盲點

[ProductionBoundaryTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-24/dependency-rule/tests/WorkItems.Api.Tests/ProductionBoundaryTests.cs:12) 現在能證明：

- 已列出的協調器、Port、政策與跨界資料位於 Use Case Namespace。
- Use Case Production Source 沒有指定的外層技術引用。
- 掃描結果不允許是空集合。
- 獨立的 Service Level 政策 Assembly 沒有外層 Project／Package Reference。
- 模擬 SDK 不反向引用 API。

它不能證明所有產品行為正確，也不能完整理解 C# 語意、執行時反射、動態載入或尚未加入保護清單的新高階型別；字串掃描也可能產生誤判。因此仍需 Characterization Tests、完整整合測試與人工審查。

小型單一 Assembly、型別不多且邊界穩定時，Source／Namespace Test 成本較低且足夠。當高階政策持續增加、多人維護、違規反覆發生、手動型別清單難以維護，或需要由編譯器強制 Project Reference 方向時，才值得升級成獨立 Assembly。

## 修改檔案

- 移動並調整：[OverdueWorkItemProcessor.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-24/dependency-rule/src/WorkItems.Api/UseCases/OverdueProcessing/OverdueWorkItemProcessor.cs:1)
- Composition Root、Controller、Worker：`Program.cs`、`WorkItemsController.cs`、`OverdueProcessingWorker.cs`
- 測試：`ProductionBoundaryTests.cs`、`InputBoundaryTests.cs`、`OverdueProcessingWorkerTests.cs`、`OverdueWorkItemProcessorBoundaryTests.cs`、`ProcessOverdueBehaviorTests.cs`

Contracts、Data、Models、Persistence Adapter、Notifications Adapter 與 `.csproj` 沒有 Diff。

## 完整 Gate

- `dotnet restore --locked-mode`：通過
- Release Build：通過，0 warnings／0 errors
- Tests：88 passed、0 failed、0 skipped
- `dotnet format --verify-no-changes`：通過
- Vulnerability Scan：未發現易受攻擊套件
- Smoke：第一次處理／通知 `2/2`、第二次 `0/0`、`duplicateNotificationPrevented: true`
- `git diff --check`：通過
- HEAD：`3630a0adcd0de17c70b5740948dbb2b49f26dc47`
- 工具：Codex CLI `0.145.0`、.NET SDK `10.0.300`、Git `2.53.0.windows.3`

本次沒有新增 Repository、Service、額外 Port、Clean Architecture 四層 Project、Outbox 機制、微服務、套件或部署 Artifact。使用的 Skills：`architecture-designer`、`codebase-design`、`tdd`、`finish-project-work`。