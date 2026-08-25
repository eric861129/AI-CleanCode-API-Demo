# Day 24｜Dependency Rule 假綠燈、紅燈與真正綠燈

本目錄保存 Day 24 的固定規約、完整 Prompt、Codex Session 原始紀錄、主流程複驗與接受版本資訊。

## 實驗問題

當逾期 Use Case 在執行時必須走向 EF Core 與通知 SDK，如何讓原始碼依賴仍然指向高階政策？如果 Architecture Test 對高階政策的範圍定義不完整，測試全綠是否可能漏掉直接依賴外部技術的違規？

這次不比較多份候選，而是讓同一個受控違規依序經過三個階段：

1. 讓 `OverdueWorkItemProcessor` 直接接收 `WorkItemsDbContext`，重現舊 Architecture Test 的假綠燈。
2. 補強高階政策範圍，讓同一個違規出現可理解的紅燈。
3. 移除外層依賴，改由 Use Case 擁有摘要與 Port，再取得真正綠燈。

## 閱讀順序

1. [實驗規約](experiment-control.md)
2. [完整 Prompt](prompts/dependency-rule-false-green-red-green.md)
3. [完整結果與主流程複驗](experiment-results.md)
4. `runs/dependency-rule-run-01/run-metadata.json`：模型、推理強度、起訖時間與工作樹資訊
5. `runs/dependency-rule-run-01/raw.jsonl`：Codex CLI 完整事件與工具紀錄
6. `runs/dependency-rule-run-01/last-message.md`：Agent 最後回報

## 結論摘要

- 舊規則只掃描 `UseCases` 目錄，因此 Processor 直接依賴 `WorkItemsDbContext` 後，兩項 Architecture Test 仍然通過。
- 補強規則後，同一個違規被精確指出為 `WorkItems.Api.Data` 與 `WorkItemsDbContext` 外層依賴。
- 接受版本把 Processor、Port 與 `OverdueProcessingSummary` 放回 Use Case 邊界，Controller 只在 HTTP 邊界映射既有 Response DTO。
- API 內的 Use Case 使用 Source／Namespace Test；既有 `WorkItems.ServiceLevel` 高階政策 Assembly 則以 Project Reference 規則約束。
- 主流程重新執行六項 Gate，88 項測試全部通過，Smoke 沒有重複通知。

- 系列接受 Commit：`bb157ed784732ad38a842a7c37b2faf870408a8b`
- Annotated Tag：`day-24-dependency-rule`

