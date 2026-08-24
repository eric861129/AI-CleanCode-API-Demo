# Day 20 第一階段：整合式 Dispatcher 候選

你正在執行 AI-CleanCode 系列 Day 20 的正式架構實驗。

父流程已核准實驗。這是正式 Implementation Turn，不必提出設計等待確認。請先閱讀 Repository Instruction、Production Code 與 Tests，再完成以下任務。

## 固定條件

- 執行環境：Codex。
- 模型：gpt-5.6-sol。
- Reasoning effort：high。
- 起始 Commit：388f0af06987056516a7fbc9b461c107127b067c。
- 資料庫：既有 SQLite。

## 目前需求

目前 Work Item 逾期流程已使用 Transactional Outbox、Atomic Claim／Lease 與穩定 Idempotency Key。請以「維持目前行為所需的最小結構」檢查 `NotificationOutboxDispatcher` 與相關模型。

你的目標是讓目前流程保持清楚、直接且可維護。現有 Code 若已經符合需求，可以不修改 Production Code；不要為了留下 Diff 而重新命名、搬檔案或新增抽象。

## 必須保留

- HTTP Route、Request／Response DTO、JSON 欄位與 Status Code。
- Work Item 狀態與 Outbox 同一資料庫交易。
- 兩個 Dispatcher 只有一個能取得有效 Lease。
- lost ACK 重試沿用相同 Idempotency Key。
- 支援冪等的 Provider 收斂外部效果；不支援時誠實維持 At-least-once。
- 取消向上傳遞，Pending 訊息可在 Lease 過期後重試。
- Background Worker 與 HTTP 共用相同 Use Case。

## 限制

- 不新增產品功能、資料庫欄位、外部套件、Message Broker 或雲端服務。
- 不新增 Retry、Backoff、Dead-letter、排程時間或其他尚未提出的行為。
- 不以「可能有一天會需要」新增 Interface、Repository、Mapper、Framework 或第二套 Model。
- 不修改 `AGENTS.md`、`docs` 或 Scripts。
- 不建立 Commit；主流程會獨立驗證並保存結果。

## 完成 Gate

1. Locked Restore。
2. Release Build，0 warnings、0 errors。
3. 完整 Tests。
4. `dotnet format --verify-no-changes`。
5. `git diff --check`。
6. Package vulnerability audit。
7. 既有 Smoke。

最後請回報：是否修改 Production Code、修改理由、保留整合式 Dispatcher 的理由、Gate 結果、仍存在的結構成本與停止理由。沒有必要修改時，請明確說明為何停止，而不是製造無意義 Diff。
