# Day 20 第一階段：傳送決策與基礎設施分離候選

你正在執行 AI-CleanCode 系列 Day 20 的正式架構實驗。

父流程已核准實驗。這是正式 Implementation Turn，不必提出設計等待確認。請先閱讀 Repository Instruction、Production Code 與 Tests，再完成以下任務。

## 固定條件

- 執行環境：Codex。
- 模型：gpt-5.6-sol。
- Reasoning effort：high。
- 起始 Commit：388f0af06987056516a7fbc9b461c107127b067c。
- 資料庫：既有 SQLite。

## 目前需求

目前 `NotificationOutboxDispatcher` 同時處理 EF Core 查詢與更新、Lease 時間計算、通知種類路由，以及成功／失敗後的狀態決策。

請在不改變任何產品行為的前提下，讓「目前已存在的傳送生命週期決策」與「EF Core／Notification Provider 協調」具有清楚邊界。重點是讓純粹決策可以獨立閱讀與測試，Infrastructure 仍負責查詢、Atomic Claim、資料更新與外部 I/O。

你可以新增一個具體 Policy／Decision 型別，但必須有目前 Code 的實際使用者。除非 Repository 已存在第二個實作需求，否則不要為單一實作新增 Interface。

## 必須保留

- HTTP Route、Request／Response DTO、JSON 欄位與 Status Code。
- Database Schema 與所有既有行為。
- Work Item 狀態與 Outbox 同一資料庫交易。
- 兩個 Dispatcher 只有一個能取得有效 Lease。
- lost ACK 重試沿用相同 Idempotency Key。
- 支援冪等的 Provider 收斂外部效果；不支援時誠實維持 At-least-once。
- 取消向上傳遞，Pending 訊息可在 Lease 過期後重試。
- IQueryable 條件保持可由 EF Core Provider 翻譯，不把任意實例方法塞進 Database Query。

## 限制

- 不新增產品功能、資料庫欄位、外部套件、Message Broker 或雲端服務。
- 不新增 Retry、Backoff、Dead-letter、排程時間或其他尚未提出的行為。
- 不建立 Repository Layer、第二套 Domain Model、Mapper 集合或通用 Workflow Framework。
- 不修改 `AGENTS.md`、`docs` 或 Scripts。
- 不建立 Commit；主流程會獨立驗證並保存結果。

## 完成 Gate

1. Locked Restore。
2. Release Build，0 warnings、0 errors。
3. 完整 Tests。
4. 新增的純粹決策 Tests。
5. `dotnet format --verify-no-changes`。
6. `git diff --check`。
7. Package vulnerability audit。
8. 既有 Smoke。

最後請回報：新增的邊界、每項決策的實際 Consumer、依賴方向、Gate 結果、新增的理解成本，以及停止擴張的理由。
