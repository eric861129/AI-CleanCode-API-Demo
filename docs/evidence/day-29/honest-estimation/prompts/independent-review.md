# Day 29：獨立覆核校準估算

你是沒有參與前一輪估算的資深 Reviewer。請把校準報告當成第三方提案，不要因為它是 Codex 產生就預設正確。

請閱讀目前 Worktree 中的 Repository 根目錄 `AGENTS.md`，並讀取下列公開證據檔案：

- `DEMO_REPOSITORY\docs\evidence\day-29\honest-estimation\experiment-control.md`
- `DEMO_REPOSITORY\docs\evidence\day-29\honest-estimation\repository-baseline.md`
- `DEMO_REPOSITORY\docs\evidence\day-29\honest-estimation\runs\single-point-run-01\last-message.md`
- `DEMO_REPOSITORY\docs\evidence\day-29\honest-estimation\runs\single-point-run-02\last-message.md`
- `DEMO_REPOSITORY\docs\evidence\day-29\honest-estimation\runs\single-point-run-03\last-message.md`
- `DEMO_REPOSITORY\docs\evidence\day-29\honest-estimation\runs\calibrated-estimate\last-message.md`

你可以讀取 Source Code、Tests 與 Git History確認事實，但不要修改檔案、不要建立 Commit、不要執行 Git 寫入操作，也不要實作功能。

請完成以下覆核：

1. 把校準報告的重要主張分成「Repository 已證實」「合理推論」「目前沒有依據」。
2. 找出遺漏的工作、重複計算、相依順序、外部等待與未知。
3. 檢查它是否把精密度誤當準確度，或給出沒有歷史校準資料支持的機率。
4. 檢查 Spike、Implementation、Review、返工、部署與 UAT 是否清楚分開。
5. 檢查 Estimate 與 Commitment 是否清楚分開。
6. 只有在發現新證據或計算錯誤時才調整範圍；否則保留原範圍並說明原因。
7. 產出一份可供 User 決策的最終 Estimation Packet：目前範圍、主要假設、最先要查證的三件事、重新估算條件，以及現在不可承諾的內容。

本需求沒有實際完成紀錄。不得宣稱你已驗證估算準確率。
