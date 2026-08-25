# Day 23｜整潔邊界實驗規約

## 實驗問題

當 HTTP、排程、EF Core 與第三方通知 SDK 都位於核心業務之外時，Agent 能否根據 Repository 的真實上下文，只在有滲透風險的地方建立 Port／Adapter，並在替換外部技術後維持相同行為？

## 固定條件

- 起點：`day-22-architecture-boundary`
- Commit：`7f7b245d8493472eb6a2df833a385ed1ddda8625`
- 模型：Codex GPT-5.6 Sol（high）
- 執行方式：單一正式 Session，依序完成邊界盤點、Learning Test、Use Case-first Port 與替換驗證
- 外部服務：不使用網路或真實 Provider，改用可控制的模擬第三方 SDK

## 基準事實

- Controller 與 Worker 已共用 `IOverdueWorkItemProcessor`。
- 起點共有 70 項測試，全數通過。
- `UseCases` 目錄共有 5 個 C# 檔案。
- 基準掃描找到 27 處 EF Core、`WorkItemsDbContext` 或 `WorkItem` Persistence Model 相依。
- `IWorkItemNotificationSender` 直接接收 EF Entity。

## 觀察方式

本篇不建立三個競賽候選，改用同一條垂直流程逐步驗證：

1. 既有 Input Adapter 是否已足夠。
2. Learning Test 是否能把 SDK 探索限制在邊界。
3. Use Case-first Port 是否阻止 SDK 與 Persistence Model 反向滲透。
4. Controller、Worker、測試 Adapter 與通知 Provider 替換後，核心行為是否保持。

## 驗收條件

- Use Case Source 不引用 ASP.NET Core MVC、EF Core、`WorkItemsDbContext`、EF Entity 或模擬 SDK 型別。
- Controller 與 Worker 維持相同 Use Case Port。
- 測試用 Persistence Adapter 可在不修改 Processor 的情況下執行。
- 第三方 SDK Adapter 翻譯資料、狀態、Exception 與 Cancellation。
- 現有 HTTP、資料庫 Schema、Outbox、Retry、Idempotency 與取消行為保持。
- Adapter 只暴露 Use Case 需要的能力，不複製整套 SDK。

## 判讀限制

- 模擬 SDK 只用來控制變因與重播行為，不代表任何真實商業 SDK。
- 測試用 Persistence Adapter 證明核心可以替換 Port，不代表已完成真實資料庫遷移。
- Token、工具呼叫與執行時間只描述本次 Session，不推論成固定架構成本。

