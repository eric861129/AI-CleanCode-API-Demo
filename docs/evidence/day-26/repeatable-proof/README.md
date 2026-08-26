# Day 26｜AI 說完成時，什麼才算可重複的證明？

這個目錄保存 Day 26 的固定實驗條件、Codex GPT-5.6 Sol（high）Evidence Compiler Session、Agent 產出的 Evidence Packet、失敗過一次的 Replay 腳本驗證，以及主流程在獨立工作區執行的 Host Replay。

## 實驗問題

另一位工程師只拿到固定 Commit 與這份 Evidence Packet，能否：

1. 理解「完成」實際涵蓋哪些行為與結構條件；
2. 依相同順序重跑主要 Gate；
3. 分辨工具結果、人工判斷、未執行項目與未知範圍；
4. 看見失敗紀錄，而不是只收到最後一行綠色摘要？

## 固定座標

- 待驗證 Commit：`28758b4d9345e890e22a650d3bd7e38933982b42`
- 待驗證 Annotated Tag：`day-25-harm-behavior-structure`
- Evidence Compiler：Codex `gpt-5.6-sol`、`high`
- Evidence 發布 Tag：`day-26-repeatable-proof`

Day 26 沒有修改待驗證版本的 Production Code 或 Tests。Evidence 發布 Commit 與待驗證 Commit 是兩個不同座標：前者保存證據，後者固定真正接受的程式版本。

## 建議閱讀順序

1. [實驗規約](experiment-control.md)
2. [完整結果與主流程複驗](experiment-results.md)
3. [Agent 產出的 Evidence Packet](agent-draft/README.md)
4. [規格、控制流程、測試與缺口矩陣](agent-draft/proof-matrix.md)
5. [證據限制](agent-draft/limitations.md)
6. [可直接重跑的 PowerShell 腳本](agent-draft/replay.ps1)
7. `runs/evidence-compiler-run-01/`：完整 Prompt 執行結果、Metadata 與去識別化後的原始 JSONL
8. `host-replay/`：主流程獨立執行 Replay 腳本留下的原始輸出

## 結論摘要

- 固定版本的 Locked Restore、Release Build、Format、完整測試與 HTTP Smoke 均通過。
- 完整測試實際執行 93 項，結果為 93 成功、0 失敗、0 略過。
- Smoke 第一次處理 2 筆並嘗試 2 次通知，第二次處理與通知皆為 0。
- Agent 第一次驗證 Replay 時遭遇執行器逾時；下一次真正執行後，又因腳本無法接收空白輸出行而停止。這兩次都沒有被寫成產品 Gate 失敗或成功。
- 修正腳本後，Agent 自我重跑與主流程 Host Replay 都通過六項主要 Gate。
- Coverage 與 Mutation Test 沒有既有工具設定，因此明列為「未執行」，不列為通過。
- 本 Packet 證明的是固定版本在記錄環境中的可重跑結果，不是完整數學證明、Exactly Once 保證、跨環境重現或位元級重現。

## 公開前的去識別化

這份 Evidence 會放進 Public Repository，因此公開前只做兩類安全處理：將本機絕對路徑改成用途明確的 Placeholder，並移除一次與本實驗無關的本機 Process Inventory。被移除的診斷仍保留「命令失敗、退出碼 1」這項事件，不會改寫本實驗的 Gate 結果、時間順序或最後判斷。
