# Day 21：以 Assembly 邊界分開兩個 Use Case

你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 工作。

## 固定實驗條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始版本：Annotated Tag `day-20-two-values`，Commit `2ae2de5abeb500d8645ee16171de9a7b9e74fa7e`。
- 先閱讀 Repository 的 `AGENTS.md`、Solution、Production Code、Tests 與既有呼叫路徑，再開始修改。
- 不要 Commit、Tag、Push，也不要修改 `AGENTS.md`、README、docs、scripts 或實驗證據檔。

## 已知架構情境

目前 `IOverdueWorkItemProcessor.ProcessAsync` 會依序：

1. 找出已到期且未完成的 Work Item。
2. 將符合條件的 Work Item 改成 Overdue，並建立 Notification Outbox。
3. 儲存資料。
4. 呼叫 `INotificationOutboxDispatcher` 傳送目前可處理的通知。
5. 回傳既有 `ProcessOverdueResponse`。

Repository 同時有 HTTP Controller、背景 Worker、`WorkItems.ServiceLevelReporter`，以及共用的 `WorkItems.ServiceLevel` Project。

我們現在要模擬四種獨立性需求：

- Use Case：逾期判定與 Outbox 建立，未來會由 Work Item Lifecycle 團隊維護。
- Use Case：Outbox Claim、通知傳送、ACK、Lease 與 Retry，未來會由 Notification Delivery 團隊維護。
- Operation：HTTP 與背景排程仍在同一個 ASP.NET Core Host 執行，但程式邊界必須讓未來的批次流程可以只呼叫通知傳送 Use Case。
- Deployment：目前沒有獨立擴充、獨立版本或獨立部署需求，兩個 Use Case 必須維持同一個 API 部署單位。

## 本次指定設計方向

使用 .NET Project／Assembly 的編譯期邊界完成調整：

- 讓 Work Item Lifecycle 與 Notification Delivery 的 Use Case 分屬不同的 Production Class Library，或用等價的單向 Project Reference 保護兩個責任。
- `WorkItems.Api` 保留 ASP.NET Core Composition Root、Controller、Host 與具體 Adapter，並作為這兩個 Use Case 的唯一部署入口。
- 可以新增完成編譯期邊界所需的 Class Library，但最多新增三個 Production Class Library。
- 不得新增第二個 Executable、Microservice、Message Broker、Network API、Database 或部署單位。
- 不得複製 EF Entity、DbContext、資料表、Outbox 狀態或通知規則。
- 不得使用 Generic Repository 隱藏所有 EF Core 行為；若建立 Port，必須對應目前 Use Case 真正需要的操作。
- Production Project Reference 必須維持單向、不可循環。
- 保留既有 `IOverdueWorkItemProcessor.ProcessAsync` 作為相容的流程入口；它可以在 Composition Root 或明確的協調元件中組合兩個 Use Case。

## 必須保留的行為

- HTTP Route、Method、Status Code、Request／Response JSON 與 Problem Details。
- SQLite Schema、EF Core Mapping 與既有資料語意。
- Outbox、Atomic Claim、Lease、Idempotency Key、lost ACK、Cancellation 與 Retry 行為。
- 逾期狀態、通知種類、通知次數、失敗統計及既有副作用順序。
- `WorkItems.ServiceLevel` 與 `WorkItems.ServiceLevelReporter` 的角色、CLI Contract 與 Project Reference。
- API 與背景 Worker 的既有啟用方式；不得新增第二個 Host。

## 驗收條件

1. 先用既有測試固定行為；需要時新增能描述兩個 Use Case 邊界與 Project Reference 的測試，不得為了讓測試通過而改寫既有期待值。
2. Work Item Lifecycle 團隊修改逾期規則時，不需要進入 Notification Delivery Assembly 的實作。
3. Notification Delivery 團隊修改重試或傳送規則時，不需要進入 Work Item Lifecycle Assembly 的實作。
4. 兩邊仍由同一個 API Host 組合與部署，對外行為保持不變。
5. `dotnet publish .\src\WorkItems.Api\WorkItems.Api.csproj --configuration Release` 只產生一個 API Host；多個 DLL 不得被宣稱為多個部署單位。
6. `dotnet restore .\AiCleanCode.sln --locked-mode`、Release Build、全部 Tests 與 `dotnet format --verify-no-changes` 通過。

## 完成回報

完成後請回報：

- 修改前後的 Project Reference Graph 與 Use Case 呼叫路徑。
- Work Item Lifecycle 與 Notification Delivery 兩個團隊各自負責的 Project／檔案。
- 仍然共用、可能造成協調的型別、資料與 Composition Root。
- 本次保護了 Use Case、Operation、Development、Deployment 哪些獨立性；沒有保護哪些。
- 新增的 Class、Interface、Project 與停止理由。
- 為了 Assembly 邊界新增的 Mapping、Port、Adapter 與同步點。
- 實際執行的驗證與結果。

