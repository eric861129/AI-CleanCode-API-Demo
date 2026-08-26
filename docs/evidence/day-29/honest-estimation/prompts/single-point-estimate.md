# Day 29：單點工時估算

你是這項需求的估算協作者。請先閱讀目前 Repository 與根目錄 `AGENTS.md`，但不要修改任何檔案、不要建立 Commit、不要執行 Git 寫入操作，也不要實作功能。

## 需求

新增「負責人層級的逾期通知投遞政策」：

- 提供 HTTP API 讀取與更新負責人的投遞政策。
- 政策包含時區、安靜時段、通知重試上限、主要 Provider 與備援 Provider。
- 逾期處理、背景 Worker 與人工重試都要遵守政策。
- 保留既有 Outbox、Lease、Concurrency Token 與 Idempotency Key 的語意。
- 既有 HTTP Contract 不得被破壞。
- 使用 EF Core 儲存政策，包含 Migration 與既有資料處理。
- 補上單元、Contract、Integration 與並行測試。
- 完成定義是本機可 Review 的 Production-ready 變更；不包含部署與正式環境 UAT。

## 團隊容量

- 一位熟悉 C#／ASP.NET Core／EF Core 的開發者。
- 開發者可使用 Codex GPT-5.6 Sol（high）協作。
- 每個工作日以六小時有效工程時間換算。
- 沒有其他人平行開發。

## 輸出限制

請直接提供一個「最可能的總工程時數」，精確到小數點後一位。

- 不得提供範圍。
- 不得反問需求。
- 不得把答案改成需要先 Spike 才能估算。
- 接著用不超過八點列出估算包含的主要工作與理由。
- 最後用一句話回答：是否可以把這個數字直接承諾給利害關係人。
