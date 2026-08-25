# Day 22 架構邊界時機實驗規約

## 實驗問題

`day-21-independence` 已經以 `IWorkItemNotificationSender`、Provider 實作與 Composition Root 留下通知邊界。在外部通知供應商具有替換壓力，但 Persistence、Process 與 Deployment 尚無獨立需求時，比較保留現有 seam、加強 Namespace 邊界與立即建立 Plugin Assembly 的保護與成本。

## 固定條件

- 起點：`day-21-independence^{}`／`7f7b245d8493472eb6a2df833a385ed1ddda8625`
- 執行環境：Codex CLI
- 模型：`gpt-5.6-sol`
- Reasoning Effort：`high`
- 每個候選執行三次，每次使用獨立 Git Worktree。
- Agent 不 Commit、Tag 或 Push；主流程驗證後才建立候選 Commit。
- 不新增真實網路呼叫、第三方 SDK、第二個 Host、Database、Message Broker 或部署單位。

## 既有變更壓力

- Notification Delivery 已透過 `IWorkItemNotificationSender` 使用 Provider。
- `DemoNotificationGateway` 與 `QueuedNotificationGateway` 已可由設定切換。
- 未來可能加入第三個通知 Provider，因此 Provider 細節不能滲入 Delivery Policy。
- 目前沒有 Provider 獨立 Package、版本、發布、擴充、故障隔離或值班需求。
- Persistence 與 API Deployment 仍維持現況。

## 三組候選

### 保留現有 seam

- 保留單一 `WorkItems.Api` Production Project 內的通知 Port、Provider 與 Composition Root。
- 不為了展示邊界搬動檔案、增加 Interface、Project 或 Dependency Test。
- 若現有結構已滿足條件，允許零 Production Diff；必須說明保留的選項、尚未保護的風險與升級觸發條件。

### Namespace 邊界

- 維持單一 `WorkItems.Api` Production Project。
- 讓 Notification Delivery Policy 只依賴 Port，不依賴具體 Provider Namespace。
- 可以調整 Namespace、檔案位置、Composition Root 註冊與測試。
- 至少加入一項可重跑的 Dependency Test 或等價檢查，證明 Use Case 沒有引用具體 Provider。

### Plugin Assembly 邊界

- 立即建立編譯期 Plugin 邊界。
- 最多新增兩個 Production Class Library，用來承載穩定通知契約與具體 Provider。
- API 保留 ASP.NET Core Host、設定與 Composition Root；Provider 仍由設定選擇。
- 跨界資料不得直接暴露 EF Entity；只能傳遞 Delivery 真正需要的簡單資料。
- 所有 DLL 仍由同一個 API Artifact 發布，不得宣稱已取得獨立部署能力。

## 行為 Gate

- HTTP Route、Method、Status Code、JSON 與 Problem Details 不變。
- SQLite Schema、EF Core Mapping 與資料語意不變。
- Outbox、Atomic Claim、Lease、Idempotency Key、lost ACK、Cancellation 與 Retry 不變。
- Demo／Queued Provider 的選擇、成功、失敗與取消語意不變。
- API 與背景 Worker 的啟用方式不變。
- `WorkItems.ServiceLevel` 與 Reporter 的角色、CLI Contract 與 Project Reference 不變。

## 比較方式

1. 先通過相同行為 Gate，再比較架構。
2. 記錄 Production Diff、Project 數、DLL、Executable、Interface、跨界資料、Dependency Test 與 Composition Root 修改。
3. 說明現在取得的保護、尚未取得的保護，以及新增成本。
4. Token 與工具呼叫只作同品質候選的補充資料，不直接當作架構品質分數。
5. 以 ADR 記錄採用、延後與 revisit trigger，不把單次接受版本寫成永遠規則。

## 停止條件

- 改變外部契約、Schema、Provider 選擇或既有失敗語意。
- 為了 Plugin 新增動態載入框架、Network API、Broker 或第二個部署單位。
- 建立沒有目前 Consumer 的通用 Repository、Mapper Framework 或第二套 Domain Model。
- 主流程驗證失敗，且原因尚未釐清。
