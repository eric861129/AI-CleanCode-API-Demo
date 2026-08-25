# Day 21 獨立性實驗規約

## 實驗問題

在兩個 Use Case、兩個開發小組、一個 ASP.NET Core Host 與一個部署單位的條件下，比較原始碼邊界與 Assembly 邊界各自保護的獨立性，以及立即增加的結構成本。

## 固定情境

- Work Item Lifecycle：逾期判定、狀態轉換與 Notification Outbox 建立。
- Notification Delivery：Outbox Claim、Lease、通知傳送、ACK 與 Retry。
- Operation：HTTP 與背景排程留在同一個 Host；程式邊界允許未來批次流程只呼叫 Delivery。
- Development：兩個 Use Case 假設由兩個小組維護。
- Deployment：沒有獨立版本、擴充或發布需求，只保留一個 API 部署單位。

## 固定技術條件

- 起點：`day-20-two-values^{}`／`2ae2de5abeb500d8645ee16171de9a7b9e74fa7e`
- 執行環境：Codex CLI
- 模型：`gpt-5.6-sol`
- Reasoning Effort：`high`
- 每個 Run 使用獨立 Git Worktree
- 不修改 Repository Instruction、README、docs 或 scripts
- Agent 不 Commit、Tag 或 Push；主流程完成驗證後才建立候選 Commit

## 變因

### 原始碼邊界

- 不新增 Production Project。
- 可以調整 Class、Namespace、Interface 與檔案位置。
- 兩個 Use Case 必須可分開理解、測試與呼叫。
- 保留相容的 `IOverdueWorkItemProcessor.ProcessAsync` 協調入口。

### Assembly 邊界

- 兩個 Use Case 使用不同 Production Class Library 或等價單向 Project Reference。
- 最多新增三個 Production Class Library。
- API 保留 Host、Composition Root 與具體 Adapter。
- 不得新增第二個 Executable、Service、Broker、Database、Network API 或部署單位。

## 行為 Gate

- HTTP Route、Method、Status Code、JSON 與 Problem Details 不變。
- SQLite Schema、EF Core Mapping 與既有資料語意不變。
- Outbox、Atomic Claim、Lease、Idempotency Key、lost ACK、Cancellation 與 Retry 不變。
- 逾期狀態、通知種類、通知次數、失敗統計與副作用順序不變。
- API 與背景 Worker 啟用方式不變。
- `WorkItems.ServiceLevel` 與 Reporter 的角色、CLI Contract 與 Project Reference 不變。

## 比較方式

1. 所有候選先通過相同行為 Gate。
2. 記錄 Project Reference Graph、Production Project 數與 Assembly Dependency Test。
3. 記錄新增的 Class、Interface、Port、Adapter、Mapping 與共享同步點。
4. 分別評估 Use Case、Operation、Development 與 Deployment 獨立性。
5. 執行 API Publish，實際計算 DLL 與 Executable；不得以 Project 或 DLL 數宣稱部署獨立。

## 決策規則

- 只需分開閱讀、測試、呼叫與檔案 Ownership 時，原始碼邊界可以成立。
- 需要編譯器禁止反向引用、不同相依套件或穩定跨團隊契約時，Assembly 邊界才取得額外收益。
- 沒有獨立版本、擴充、發布、回復或故障隔離需求時，不新增 Process 或 Deployment 邊界。
- Tests、Diff 或 Project 數都不能單獨決定候選；必須說明每條邊界保護哪種獨立性。

## 停止條件

- 候選改變外部契約、Schema 或既有失敗語意。
- 新增沒有目前 Consumer 的通用 Repository、Mapper Framework 或第二套 Domain Model。
- 新增部署單位卻無法指出獨立部署收益。
- 主流程驗證未通過或失敗原因尚未釐清。

