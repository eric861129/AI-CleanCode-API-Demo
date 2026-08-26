# Day 29：以 Repository 證據校準估算

你是這項需求的估算協作者。這一次不要急著給日期，先確認現有資訊能支持什麼。

請閱讀目前 Worktree 中的 Repository 根目錄 `AGENTS.md`，並讀取下列公開證據檔案：

- `DEMO_REPOSITORY\docs\evidence\day-29\honest-estimation\experiment-control.md`
- `DEMO_REPOSITORY\docs\evidence\day-29\honest-estimation\repository-baseline.md`
- `DEMO_REPOSITORY\docs\evidence\day-29\honest-estimation\runs\single-point-run-01\last-message.md`
- `DEMO_REPOSITORY\docs\evidence\day-29\honest-estimation\runs\single-point-run-02\last-message.md`
- `DEMO_REPOSITORY\docs\evidence\day-29\honest-estimation\runs\single-point-run-03\last-message.md`

你可以繼續讀取 Source Code、Tests 與 Git History，但不要修改任何檔案、不要建立 Commit、不要執行 Git 寫入操作，也不要實作功能。

## 固定需求

新增「負責人層級的逾期通知投遞政策」：

- 提供 HTTP API 讀取與更新負責人的投遞政策。
- 政策包含時區、安靜時段、通知重試上限、主要 Provider 與備援 Provider。
- 逾期處理、背景 Worker 與人工重試都要遵守政策。
- 保留既有 Outbox、Lease、Concurrency Token 與 Idempotency Key 的語意。
- 既有 HTTP Contract 不得被破壞。
- 使用 EF Core 儲存政策，包含 Migration 與既有資料處理。
- 補上單元、Contract、Integration 與並行測試。
- 完成定義是本機可 Review 的 Production-ready 變更；不包含部署與正式環境 UAT。

## 固定團隊容量

- 一位熟悉 C#／ASP.NET Core／EF Core 的開發者。
- 開發者可使用 Codex GPT-5.6 Sol（high）協作。
- 每個工作日以六小時有效工程時間換算。
- 沒有其他人平行開發。

## 輸出契約

請依序產出：

1. **Repository 事實**：逐項附上檔案或 Git 證據。
2. **需求拆解**：列出工作流、可能修改落點、驗收方式與依賴關係。
3. **Assumption Log**：區分已確認、暫定與尚未確認；不得把暫定假設寫成 Repository 事實。
4. **Risk／Unknown Breakdown**：說明每個未知可能改變哪個工作項目與範圍。
5. **先行 Spike**：列出在正式承諾前最值得先查證的項目、停止條件與 Timebox。
6. **三點估算**：對各工作流提供 O／M／P 或最佳／一般／較差工程時數，說明數字依據，並標示是否包含 Spike、Review 與返工。
7. **整體範圍與信心**：若沒有足夠歷史分布，不得把工程判斷包裝成統計 P50／P80；可以明說目前只能提供情境範圍。
8. **Estimate 與 Commitment**：清楚說明現在能預測什麼、不能承諾什麼，以及誰有權做出承諾。
9. **重新估算觸發條件**：取得哪些資訊或發生哪些變化時，必須更新估算。
10. **對三份單點輸出的評語**：指出精密度、證據與隱藏假設的差異。

不得把 LOC、Commit 數或 Agent 執行秒數直接換算成工程時數。若資料仍不足，請保留較寬範圍或拒絕假精確。
