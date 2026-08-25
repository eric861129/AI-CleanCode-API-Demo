# Day 23 整潔邊界實驗結果

## 結論

本次接受以 Repository 上下文為起點的垂直邊界方案。它沒有新增第二套 Use Case 或第二個 Host，而是修補三個已存在的缺口：Processor 對具體 Persistence Class 的依賴、`UseCases` 內的 EF Core 實作，以及通知 Port 對 EF Entity 的依賴。

這份結果證明目前的逾期 Use Case 可以在不認識 MVC、EF Core、`DbContext`、EF Entity 與第三方 SDK 型別的情況下執行。它沒有證明真實資料庫已完成替換，也沒有呼叫真實商業通知服務。

## 固定條件

- 起點：`day-22-architecture-boundary^{}`／`7f7b245d8493472eb6a2df833a385ed1ddda8625`
- 模型：`gpt-5.6-sol`
- Reasoning Effort：`high`
- Codex CLI：`0.145.0`
- 單一隔離 Git Worktree
- 不修改 HTTP Contract、SQLite Schema、Outbox、通知／儲存順序、Retry、Cancellation、lost ACK 與 Idempotency Key 語意
- 不使用外部帳號、網路通知 Provider 或真實商業 SDK

## Repository 上下文掃描

起點的 Controller 與 Worker 已經共用 `IOverdueWorkItemProcessor`，因此不需要新建 Host 或第二套流程。真正的缺口位於核心與外部技術的接縫。

起點的 `UseCases` Production Source 有六處直接的技術引用：

```text
IWorkItemNotificationSender.cs：using WorkItems.Api.Models
NotificationOutboxDispatcher.cs：using Microsoft.EntityFrameworkCore
NotificationOutboxDispatcher.cs：WorkItemsDbContext
OverdueWorkItemMarker.cs：using Microsoft.EntityFrameworkCore
OverdueWorkItemMarker.cs：using WorkItems.Api.Models
OverdueWorkItemMarker.cs：WorkItemsDbContext
```

接受版本重新掃描後，以上五類禁止項目皆為零：

```text
Microsoft.AspNetCore
Microsoft.EntityFrameworkCore
WorkItemsDbContext
WorkItems.Api.Models／EF Entity WorkItem
WorkItems.SimulatedExternalNotificationSdk
```

`ProductionBoundaryTests` 將這份規則固定成可重跑的測試，避免未來修改又讓外部型別流回 `UseCases`。

## 四階段結果

### 1. Input Boundary

- `WorkItemsController` 與 `OverdueProcessingWorker` 維持共用 `IOverdueWorkItemProcessor`。
- 新增測試證明 HTTP Adapter 會把 Cancellation Token 傳給相同的 Processor。
- 沒有新增 CLI、第二個 API、Worker 或 Host。

### 2. SDK Learning Test

新增 `WorkItems.SimulatedExternalNotificationSdk` 本機 Class Library。它只模擬外部 SDK 的公開契約，沒有 API Project Reference、外部網路或真實 Provider。

Learning Tests 經公開 API 確認五種行為：

| SDK 行為 | 可觀察結果 |
| --- | --- |
| 首次請求 | `Accepted` |
| 相同 Idempotency Key | `DuplicateRequest`，沿用 Provider Request ID |
| Provider 拒絕 | `Rejected` |
| Provider 失效 | 專用 Provider Exception |
| 取消 | `OperationCanceledException` 原樣傳遞 |

### 3. Use Case Port 與 SDK Adapter

- `IWorkItemNotificationSender` 改接 Use Case 擁有的 `WorkItemNotification`，不再接收 EF Entity。
- `SimulatedExternalNotificationSender` 只翻譯逾期與升級通知，不是一對一複製整套 SDK。
- Composition Root 保留 Demo／Queued，另加入明確設定值 `SimulatedExternalSdk`。

錯誤與取消翻譯如下：

| SDK 結果 | Use Case 看見的結果 | 後續行為 |
| --- | --- | --- |
| `Accepted` | 成功 | Outbox 標記 Sent |
| `DuplicateRequest` | 成功 | 視為 Provider 已接受，不重複製造失敗 |
| `Rejected` | 失敗 | 保留 Pending 並安排 Retry |
| Provider Exception | 失敗 | 保留 Pending 並安排 Retry |
| Cancellation | 向上拋出 | 不吞掉關閉或取消訊號 |

### 4. Persistence Adapter

- `OverdueWorkItemProcessor` 改依賴 `IOverdueWorkItemMarker` 與 `INotificationOutboxDispatcher`。
- EF Core 實作移至 `Persistence` 外層區域。
- 測試用 Marker／Dispatcher 證明 Processor 不需 EF Core 或 SQLite 也能執行。
- 這只驗證可替換接縫，不等於完成真實資料庫遷移。

## Diff 與 Commit

- 接受 Commit：`3630a0adcd0de17c70b5740948dbb2b49f26dc47`
- Annotated Tag：`day-23-clean-boundaries`
- Solution Project：4 增至 5；新增項目是本機模擬外部 SDK
- Diff：26 個檔案，`+906／-288`
- 測試：70 增至 86，新增 16 項

主要刪除量來自把兩個 EF Core 實作移出 `UseCases`；主要新增量來自模擬 SDK、Learning Tests、Adapter Tests 與 Boundary Tests。行數增加不代表架構分數提高。

## 主流程重新驗證

主流程沒有只採信 Agent 的完成訊息，另行重新執行：

| Gate | 結果 |
| --- | --- |
| `dotnet restore --locked-mode` | 通過 |
| Release Build | 通過，0 warning／0 error |
| 完整測試 | 86 項全部通過 |
| `dotnet format --verify-no-changes` | 通過 |
| 套件弱點掃描 | 未發現來源已知的弱點套件 |
| 系列 Smoke | 第一次處理 2 筆並嘗試 2 次通知；第二次皆為 0，沒有重複通知 |

## Session 成本

- 執行時間：1,315.069 秒
- Fresh Input Token：201,919
- Output Token：38,722
- Reasoning Token：12,929
- Command Call：82

Fresh Input 以 `Input Token - Cached Input Token` 計算。這是一個包含探索、Red／Green、重構與完整驗證的單次 Session，沒有同品質控制組，因此不能用來宣稱整潔邊界一定節省 Token。它只誠實呈現這次 Agent 完成整條邊界所支付的上下文與工具成本。

## 接受與不擴張的理由

本次接受語意 Adapter 與 Persistence Ports，因為 Repository 已經出現具體壓力：通知 Provider 要接不同契約，`UseCases` 也確實直接引用 EF Core／Entity。這些接縫能隔離已存在的變化。

本次沒有替 ASP.NET Core、EF Core 的每個 API 再建立 Wrapper，也沒有新增微服務、第二個部署 Artifact、動態 Plugin Loader 或真實資料庫遷移。Framework 留在外層並不代表它的每個呼叫都必須被包裝；只有需要翻譯契約、隔離風險或支援替換的接縫才值得增加 Adapter。

## 相關檔案

- [實驗規約](experiment-control.md)
- [完整 Prompt](prompts/context-aware-clean-boundaries.md)
- `runs/context-aware-clean-boundaries-run-01/raw.jsonl`
- `runs/context-aware-clean-boundaries-run-01/last-message.md`
- `runs/context-aware-clean-boundaries-run-01/run-metadata.json`
