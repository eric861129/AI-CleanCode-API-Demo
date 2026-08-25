# Day 25｜功能全綠後的傷害審查

本目錄保存 Day 25 的固定規約、兩個 Codex GPT-5.6 Sol（high）Session、功能全綠候選、獨立傷害審查、主流程紅燈與接受版本資訊。

## 實驗問題

同一份 AI 產出的候選若通過明列的功能測試，是否仍可能造成重複通知、模糊的錯誤語意與新的維護負擔？最後由誰決定這份候選能不能進入接受版本？

這次不比較三份候選，而是固定同一份 Diff，讓兩個 Session 分別負責交付與審查：

1. 功能交付 Session 只取得狹窄需求，完成 `404`、`409` 與單次通知後回 `202`。
2. 傷害審查 Session 不修改檔案，重新檢查重送、Provider 失敗、Lost ACK、Outbox 與依賴路徑。
3. 主流程將審查發現轉成紅燈，再決定接受、修正或拒絕。

## 閱讀順序

1. [實驗規約](experiment-control.md)
2. [功能交付 Prompt](prompts/delivery-agent.md)
3. [傷害審查 Prompt](prompts/harm-review-agent.md)
4. [完整結果與主流程複驗](experiment-results.md)
5. `runs/delivery-run-01/`：功能交付 Session 的 Metadata、原始 JSONL 與最後回報
6. `runs/harm-review-run-01/`：唯讀傷害審查 Session 的 Metadata、原始 JSONL 與最後回報

## 結論摘要

- 功能候選新增 3 項測試，完整測試 `91/91` 通過。
- 候選在 Controller 直接呼叫通知 Sender，每次請求產生新的冪等鍵，忽略 Provider 回傳的 `false`，也沒有保存人工重試意圖。
- 傷害審查 Session 建議「修正後再審」，而不是因測試全綠直接接受。
- 主流程以紅燈觀察到相同 POST 執行兩次時，Recording Gateway 收到同一個 Work Item 兩次。
- 接受版本把 `202` 改成「既有 Pending Outbox 已重新排定」，兩次 POST 不會立即通知，也不會建立第二筆意圖；後續 Dispatcher 沿用原本冪等鍵傳送一次。
- 最終完整測試 `93/93` 通過，系列 Smoke 的第二次逾期處理仍為 0 次通知。
- 本實驗只證明隔離 API 中的功能、結構與營運風險，不能宣稱已造成真實社會傷害。

## 版本座標

- Day 24 起點：`bb157ed784732ad38a842a7c37b2faf870408a8b`
- 功能全綠候選：`5adc09e207eada17072e99b4cd875ac4ad8ec9e0`
- 候選 Annotated Tag：`day-25-harm-candidate`
- 接受 Commit：`28758b4d9345e890e22a650d3bd7e38933982b42`
- 接受 Annotated Tag：`day-25-harm-behavior-structure`
