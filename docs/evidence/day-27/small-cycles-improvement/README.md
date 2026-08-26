# Day 27｜小週期與持續改進如何阻止 AI 累積大批風險？

本目錄保存 Day 27 的固定需求、兩條 Codex GPT-5.6 Sol（high）實驗流程、主流程 Oracle、Coverage、Mutation Probe、Semantic Stability 與公開前去識別化紀錄。

## 實驗問題

同一位 Agent、相同起點與相同功能需求下，以下兩種節奏會留下什麼差異？

1. **單次大批整合**：Production Code 與 Tests 全部完成後，才第一次執行完整 Gate，最後只建立一個 Commit。
2. **三個小週期**：依序完成「Options／Policy」、「Dispatcher／Persistence」、「設定／語意保護」；每個 Checkpoint 都必須先取得有意義的 Red、修到 Green、執行完整 Gate，再建立獨立 Commit。

功能完成後，主流程再對兩份候選執行相同的 Coverage、Mutation Probe 與 Semantic Stability 檢查。這一層用來回答：全綠以後，是否真的持續改善了測試深度與結構？

## 固定座標

- 共同起點：`28758b4d9345e890e22a650d3bd7e38933982b42`
- 起點 Annotated Tag：`day-25-harm-behavior-structure`
- 大批整合 Commit：`83cbfdbfe81256c3c02cedf519e3c0628576339e`
- 小週期 Checkpoint 1：`985382ab191ec2157ab2ab1b175f0876397690b7`
- 小週期 Checkpoint 2：`8be89e38a1de0a6cb90eb117a829f9d5eda376c9`
- 小週期接受版本：`f58ab96bf3552ad584061eec70757a84848963b5`
- 接受版本 Annotated Tag：`day-27-small-cycles-improvement`
- 模型：Codex `gpt-5.6-sol`、`high`

## 建議閱讀順序

1. [實驗規約](experiment-control.md)
2. [完整結果與選擇理由](experiment-results.md)
3. [大批整合完整 Prompt](prompts/big-batch-agent.md)
4. [小週期完整 Prompt](prompts/small-cycle-agent.md)
5. [主流程固定 Oracle](oracle/Day27HostOracleTests.cs)
6. [Coverage 結果說明](coverage/README.md)
7. [Mutation Probe 結果說明](mutation-probes/README.md)
8. [Semantic Stability 結果說明](semantic-stability/README.md)
9. `runs/`：兩個 Session 的 Metadata、最後訊息與去識別化 CLI 原始輸出；`raw.jsonl` 會保留 JSON 事件間夾入的 stderr 診斷行
10. `host-validation/`：主流程重跑 Gate 與 Smoke 的輸出

## 結論摘要

- 大批整合第一輪完整 Gate 就通過，不能把它描述成失敗案例。
- 小週期在三個 Checkpoint 中留下三種有用訊號：規格尚未實作、方法簽章破壞舊呼叫端，以及 Dispatcher 尚未真正停止後續掃描。
- 兩份候選都通過主流程固定 Oracle、完整測試、Format 與 Smoke；兩個受控 Mutant 也都被測試殺掉。
- 兩份候選的核心新增行為，在 Coverage 報告中都有 100% Line／Branch Coverage；這只代表被執行，不代表測試品質已自動成立。
- 小週期成本較高：執行時間約 2.18 倍、Command Tool Call 為 3 倍、Fresh Input Token 多約 34%。
- 本次仍接受小週期版本，原因是通知 Provider、持久化狀態與重試上限都屬高風險變更；三個 Checkpoint 的邊界能獨立驗證與回退，而且最終把 Retry Options 收進 Policy，沒有讓 Dispatcher 同時理解設定來源與決策細節。
- 這不是「所有需求一律拆三個 Commit」的規則。低風險、局部且容易一次驗收的修改，單次整合仍可能更有效率。

## 公開前的去識別化

Evidence 公開前只將本機絕對路徑換成用途明確的 Placeholder。Prompt、Commit、測試輸出、Red／Green 順序、Token 與執行時間均保留，不把失敗紀錄改寫成成功。
