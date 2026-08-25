# Day 23｜依 Repository 上下文建立整潔邊界

你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 中執行正式實驗。

## 固定實驗條件

- 起始 Commit 必須是 `7f7b245d8493472eb6a2df833a385ed1ddda8625`。
- 模型固定為 `gpt-5.6-sol`，Reasoning effort 固定為 `high`。
- 先閱讀 `AGENTS.md`、Solution、Production Code 與既有測試，再修改。
- `AGENTS.md` 中「Solution 只有 API 與測試」是早期基準描述；目前 Tag 已有 ServiceLevel 與 Reporter Project。本實驗以目前 Commit 的實際 Solution 為準，其餘 Repository 規則仍然適用。
- 不得修改 HTTP Route、Method、Status Code、Request／Response JSON、SQLite Schema、既有通知與儲存語意。
- 不得使用外部網路、帳號或真實通知服務。

## Repository 上下文

目前逾期流程已有兩個 Input Adapter：

- `WorkItemsController` 透過 HTTP 呼叫 `IOverdueWorkItemProcessor`。
- `OverdueProcessingWorker` 透過排程呼叫相同 Processor。

因此，不要再建立第二套 Use Case、Controller、Worker 或 Host。

目前仍有三個待驗證的邊界缺口：

1. `OverdueWorkItemProcessor` 仍依賴具體 `OverdueWorkItemMarker`。
2. `UseCases` 目錄仍包含 EF Core／`WorkItemsDbContext` 的具體實作。
3. `IWorkItemNotificationSender` 直接接收 EF Entity `WorkItem`，未來接第三方 SDK 時容易讓外部資料型別反向影響核心契約。

## 任務

請依序完成下列四個階段，形成一條可重播的垂直邊界實驗。

### 第一階段：確認現有 Input Boundary

- 保留 Controller 與 Worker 共用 `IOverdueWorkItemProcessor` 的現況。
- 新增或整理測試，證明 HTTP 與 Worker 都能透過相同 Use Case Port 執行。
- 不為了展示六角形架構新增 CLI、第二個 API 或新 Host。

### 第二階段：建立可重播的第三方 SDK Learning Test

- 新增一個本機 Class Library，作為「可控制、可重播的模擬第三方通知 SDK」。名稱必須清楚表示它是外部 SDK，不得偽稱真實商業服務。
- SDK 要有自己的 Request、Response、狀態碼與 Provider Exception，至少能表達：接受、重複請求、拒絕、Provider 失效與取消。
- SDK 不得引用 `WorkItems.Api`。
- Learning Test 只能透過 SDK 的公開 API 驗證上述實際行為，不得讀取 SDK 私有實作。
- Production Use Case 不得引用 SDK 型別。

### 第三階段：由 Use Case 定義 Port，再由 Adapter 翻譯

- 由應用程式需求定義通知輸入模型與 `IWorkItemNotificationSender`，不得直接傳遞 EF Entity。
- 新增第三方 SDK Adapter，只翻譯目前 Use Case 需要的逾期與升級通知。
- Adapter 必須翻譯 SDK Request、Response、拒絕、Provider Exception 與取消語意；不得把 SDK 所有方法一對一複製成 Wrapper。
- 保留既有 Demo／Queued Provider，並能透過 Composition Root 選擇模擬第三方 SDK Adapter。

### 第四階段：隔離 Persistence 實作並驗證替換能力

- 讓 `OverdueWorkItemProcessor` 只依賴自身需要的 Port，不依賴 EF Core、`DbContext` 或具體 Persistence Class。
- 將 EF Core／`WorkItemsDbContext` 具體實作留在外層 Adapter 區域。
- 用測試用 Adapter 模擬 Persistence 技術替換，證明核心 Processor 不需要修改；不要宣稱這等於完成真實資料庫遷移。
- 新增可重跑的 Boundary Test，阻止 `UseCases` Production Source 引用 ASP.NET Core MVC、EF Core、`WorkItemsDbContext`、EF Entity 或模擬第三方 SDK 型別。

## 必須保留的行為

- HTTP `POST /api/work-items/process-overdue` 的 Contract 不變。
- Controller 與 Worker 呼叫同一個 `IOverdueWorkItemProcessor`。
- 狀態與通知意圖先以同一個 Save 原子儲存，再 Dispatch 通知。
- 通知失敗仍保留已提交的逾期狀態與 Pending Outbox。
- Provider Exception 轉為通知失敗，取消則繼續向上傳遞。
- 重複執行、lost ACK、並行 Claim、Retry Boundary 與 Idempotency Key 語意不變。

## 停止條件

- 不新增微服務、第二個部署 Artifact、動態 Plugin Loader 或網路呼叫。
- 不為穩定的 ASP.NET Core／EF Core 每個 API 再包一層。
- 不修改與逾期 Use Case 邊界無關的 Create、Assign、Complete 流程。
- 若必須變更外部 Contract 或資料庫 Schema才能完成，停止並回報。

## 驗證

完成後必須執行：

```
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive
.\scripts\run-series-baseline-smoke.ps1
```

最後回報：

1. 實際讀到的 Repository 上下文與邊界缺口。
2. Learning Test 確認的 SDK 行為。
3. Port 與 Adapter 各自擁有的契約。
4. UI、Persistence、通知 Provider 的替換驗證。
5. 錯誤與取消語意如何保持。
6. 修改檔案、Diff、測試與停止理由。

