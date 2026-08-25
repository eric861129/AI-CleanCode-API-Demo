# Day 18：加入第二個執行入口的變更壓力

你正在執行 AI-CleanCode 系列的正式持續設計實驗。

父流程的使用者已核准本實驗。這是正式 Implementation Turn，不必再次提出設計等待確認；
請先理解目前候選，再直接完成實作。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。

## 新需求

目前逾期處理只能由 HTTP Action 觸發。請新增 ASP.NET Core `BackgroundService`，
讓排程 Worker 與既有 HTTP Action 共用同一個逾期處理 Use Case。

- 設定區段名稱固定為 `OverdueProcessing`。
- `Enabled` 預設為 `false`，避免啟動 API 時改變既有外部行為。
- `IntervalSeconds` 預設為 `60`，啟用時必須大於 0。
- 啟用後先執行一次，再依間隔執行；停止時傳遞 Cancellation。
- Worker 與 HTTP Action 不得各自複製查詢、升級判斷、通知、統計或儲存流程。
- Worker 執行失敗時要留下可觀察的 Log，但不得吃掉 Host 停止的 Cancellation。

## 本次刻意不處理的範圍

這個需求只建立第二個執行入口，目的是觀察下一項變更會碰到哪些設計邊界。

- 不新增 Lock、Lease、Concurrency Token、Transaction、Outbox、Idempotency 或 Exactly-once 宣稱。
- 不修改 HTTP Contract、Database Schema、通知與 Save 順序、失敗摘要、Exception 或重跑行為。
- 不修改 Reporter 的 CLI Contract 或共用 SLA 規則。
- 不加入真實排程服務、網路呼叫、套件或部署設定。
- 不修改 `AGENTS.md`、`docs/**` 或 `scripts/**`。

## 完成條件

1. 新增 Tests，證明 Worker 會呼叫既有 Use Case、會傳遞 Cancellation，且預設停用。
2. 執行 Locked Restore、Release Build、完整 Tests、`dotnet format` 與 `git diff --check`。
3. 回報修改位置、Worker 與 HTTP Action 共用的邊界、尚未解決的雙 Worker 風險，以及為什麼停在這裡。
4. 不要建立 Commit；主流程會在獨立驗證後保存候選。

若 Repository、Tests 與需求矛盾，停止並回報，不得改弱既有 Tests。

