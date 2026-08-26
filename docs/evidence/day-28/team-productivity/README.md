# Day 28｜Team Productivity Experiment

本資料夾保存 Day 28〈AI 提高產碼速度後，團隊生產力真的提高了嗎？〉的可重現實驗資料。

## 實驗問題

相同的 Work Item API、需求、模型與驗收條件下，比較：

1. 兩位 Agent 可自由修改完成任務所需檔案。
2. 兩位 Agent 先取得明確責任與檔案範圍，跨界需求改以 `HANDOFF_REQUEST` 回報。

兩組都再經過 Integrator、共同 Host Oracle 與第三位 Agent 接手。本文只比較這個 Repository 的 Flow、整合、Review 與接手成本，不把單次結果外推為所有團隊的最佳配置。

## 固定條件

- 起點：`f58ab96bf3552ad584061eec70757a84848963b5`
- 起點 Tag：`day-27-small-cycles-improvement`
- 模型：`gpt-5.6-sol`
- Reasoning effort：`high`
- Codex CLI：`0.145.0`
- 最終接受 Tag：`day-28-team-productivity`
- 最終接受 Commit：`65e68e7977dec0284cd9450d1a82a0f38c448db0`

## 資料索引

- `experiment-control.md`：需求、變因與驗收契約。
- `prompts/`：四位實作者與兩次第三人接手的完整 Prompt。
- `runs/`：各 Session 的原始 JSONL、最後回覆與 Run Metadata。
- `oracle/Day28HostOracleTests.cs`：由主流程事前固定的六項 Oracle。
- `host-validation/`：基準紅燈、兩份整合候選與接受版本的主流程驗證。
- `experiment-results.md`：時間、Command、Token、Diff、整合與接手結果。
- `review-findings.md`：Reviewer 判斷、接受理由及替代方案適用情境。

## 驗證注意事項

`run-host-validation.ps1` 必須從目標 Worktree 目錄執行，讓 .NET SDK 找到該 Repository 的 `global.json` 與 Microsoft Testing Platform 設定。`unrestricted-integration`、`unrestricted-integration-rerun-01` 與 `unrestricted-integration-rerun-02` 是從外部目錄啟動後留下的無效嘗試，不納入候選比較。正式結果使用：

- `host-validation/unrestricted-integration-rerun-03`
- `host-validation/ownership-integration`
- `host-validation/accepted-unrestricted-handoff`

## 結果摘要

兩份整合候選都沒有 Git 文字衝突，也都通過共同 Oracle。Ownership 限制讓 Retry Agent 的探索更集中，卻也讓 Query Agent 把預先列出的 Reader 檔案解讀成結構方向，增加四個變更檔案與 76 行 Production Code。第三位 Agent 延伸相同回傳欄位時，自由修改版需改三個檔案，Ownership 版需改五個檔案。

本次接受自由修改流程的結果，理由是目前只有 HTTP 查詢使用這段資料，尚未出現第二個消費者；較少同步點對這個小型 API 更合適。若未來同一查詢要被排程、其他 API 或應用程式流程重用，Ownership 版的 Reader Port／Adapter 會重新成為合理候選。
