# Day 23｜整潔邊界垂直實驗

本目錄保存 Day 23 的固定規約、完整 Prompt、Codex Session 原始紀錄、主流程複驗與接受版本資訊。

## 實驗問題

當同一條逾期流程同時經過 HTTP／Worker、Use Case、EF Core 與第三方通知 SDK，如何讓 Use Case 保有自己的契約，不直接依賴 MVC、`DbContext`、EF Entity 或 SDK 型別？

這次不是比較三份架構候選，而是依序完成一條四階段垂直實驗：

1. 確認 Controller 與 Worker 共用同一個 Input Port。
2. 以 Learning Test 探索模擬外部 SDK 的公開行為。
3. 由 Use Case 定義通知 Port，再由 Adapter 翻譯 SDK 契約。
4. 將 EF Core 實作留在外層，並以測試用 Adapter 與 Boundary Test 驗證。

## 閱讀順序

1. [實驗規約](experiment-control.md)
2. [完整 Prompt](prompts/context-aware-clean-boundaries.md)
3. [完整結果與主流程複驗](experiment-results.md)
4. `runs/context-aware-clean-boundaries-run-01/run-metadata.json`：模型、推理強度、起訖時間與工作樹資訊
5. `runs/context-aware-clean-boundaries-run-01/raw.jsonl`：Codex CLI 完整事件與工具紀錄
6. `runs/context-aware-clean-boundaries-run-01/last-message.md`：Agent 最後回報

## 結論摘要

- `UseCases` 中六處直接的 EF Core、`DbContext` 或 Persistence Model 引用降為零。
- `OverdueWorkItemProcessor` 改依賴 Use Case 擁有的 Persistence Ports。
- 通知 Port 改接 `WorkItemNotification`，不再把 EF Entity 傳給 Provider。
- 模擬 SDK Adapter 將 Accepted／Duplicate 翻成成功，Rejected／Provider Exception 翻成失敗，取消則原樣向上傳遞。
- ASP.NET Core 與 EF Core 仍可留在外層 Adapter／Composition Root；本次沒有為每個 Framework API 再包一層。
- 測試由 70 項增至 86 項，主流程重新執行六項 Gate 後全數通過。

- 系列接受 Commit：`3630a0adcd0de17c70b5740948dbb2b49f26dc47`
- Annotated Tag：`day-23-clean-boundaries`
