# Day 19 並行失敗窗口實驗

本實驗從 `day-18-continuous-design^{}` 的 `be987152555b651532e4ba68ba1029aa777fb40e` 開始，固定使用 Codex GPT-5.6 Sol／high，檢查 HTTP 與背景 Worker 同時處理同一筆逾期 Work Item 時，資料狀態、通知意圖與外部副作用會在哪些位置失去一致性。

## 實驗問題

原始流程先送出通知，再呼叫 `SaveChangesAsync`。兩個獨立 Scope 同時讀到同一筆 `Open` Work Item 時，兩邊都可能先完成外部通知，等資料庫偵測衝突時已經太晚。

這次沒有用 `Task.Delay` 或重跑機率碰撞，而是以 `SaveChangesInterceptor` 建立雙參與者同步閘門，固定讓兩個 Scope 在相同儲存點會合。第一次 RED 的結果為：預期只處理、通知一次，實際兩者都是兩次。

## 最後採用的邊界

1. Work Item 使用 application-managed Concurrency Token。
2. 狀態轉換與 Outbox 通知意圖放在同一次 `SaveChangesAsync`，由資料庫交易一起提交或回滾。
3. Dispatcher 以條件式 `UPDATE` 原子取得短期 Lease，再於資料庫交易外呼叫通知 Provider。
4. 重試沿用 `work-item:{WorkItemId}:status:Overdue` Idempotency Key。
5. Provider 接受後 ACK 遺失時，Outbox 仍可重試；只有支援冪等鍵的 Provider 能把兩次 Attempt 收斂成一次外部效果。
6. 取消或程序中止不會把 Pending 訊息標成 Sent；Lease 過期後可由下一個 Dispatcher 接手。

## 可查驗資料

- [完整 Prompt](prompts/failure-window-implementation.md)
- [執行規約](run-codex-experiment.ps1)
- [模型、起點與執行時間](runs/failure-window-implementation/run-metadata.json)
- [Codex 原始 JSONL](runs/failure-window-implementation/raw.jsonl)
- [Agent 最後回報](runs/failure-window-implementation/last-message.md)
- [主流程獨立驗證](runs/failure-window-implementation/host-validation.md)

## 結果

| 情境 | 可觀察結果 |
| --- | --- |
| 舊流程的雙 Scope 競爭 | RED：狀態轉換合計 2、通知 Attempt 2 |
| Work Item 更新失敗 | 同一次交易內先寫入的 Outbox 也回滾；狀態仍為 `Open`、意圖 0 |
| 新流程的雙 Scope 競爭 | 狀態只轉換一次、Outbox 只留一筆、外部通知只嘗試一次 |
| 雙 Dispatcher 競爭 | 只有一方取得有效 Lease；另一方 Attempt 0 |
| Provider 支援冪等鍵，且 ACK 遺失 | Gateway Attempt 2、Idempotency Key 相同、模擬外部效果 1 |
| Provider 不支援冪等鍵，且 ACK 遺失 | Gateway Attempt 2、外部效果也可能是 2 |
| Provider 接受前取消 | 取消例外向上傳遞；Outbox 保持 Pending，Lease 過期後以同 Key 重試 |
| Host 停止 | Worker 執行中的 Cancellation Token 會被取消並傳回 Use Case |
| 已送出訊息再次執行 | `ProcessedCount=0`、`NotificationAttemptCount=0` |

四個主要並行／失敗情境共同重跑 10 輪，每輪 4/4 通過，合計 40/40。主流程補上非冪等 Provider 的對照測試後，完整測試為 57/57 通過。

## 能保證與不能保證的事

這份設計能把「資料狀態與通知意圖」放在同一個本地交易，也能避免多個 Dispatcher 在同一段 Lease 期間同時處理同一筆訊息。它無法把本地資料庫與外部通知包成同一個 ACID 交易。

若 Provider 支援 Idempotency Key，lost ACK 後的重試可以收斂成一次外部效果；若 Provider 不支援，系統仍是 At-least-once，通知可能重複。這份實驗不宣稱 Exactly Once。

另外，本次只驗證 SQLite 單機檔案資料庫。SQLite 會序列化寫入，結果不能直接外推到 SQL Server、PostgreSQL、多節點 Worker 或訊息 Broker；一分鐘 Lease 若短於實際 Provider 處理時間，也需要續租或重新調整。
