# Day 19：雙 Worker 並行與通知失敗窗口

你正在執行 AI-CleanCode 系列的正式並行實驗。

父流程的使用者已核准本實驗。這是正式 Implementation Turn，不必再次提出設計等待確認；
請先理解 Repository，再用 TDD 逐步完成實作。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始 Commit：`be987152555b651532e4ba68ba1029aa777fb40e`。
- 資料庫：既有 SQLite，不新增外部套件、Broker 或雲端服務。

## 已確認的測試 seams

1. 透過 `IOverdueWorkItemProcessor.ProcessAsync` 觀察 HTTP 與 Worker 共用 Use Case 的競爭結果。
2. 透過通知傳送契約觀察 Gateway Attempt、穩定 Idempotency Key 與已接受的外部效果。
3. 透過 SQLite 持久狀態觀察 Work Item、Outbox、Concurrency Token 與 Lease。

測試可以使用公開契約與整合測試資料庫，不得直接測試 private method。

## 目前已知問題

目前流程會先查詢到期 Work Item、在記憶體標記 Overdue、呼叫通知 Gateway，最後才
`SaveChangesAsync`。兩個獨立 Scope 同時執行時，可能都讀到同一筆 `Open` Work Item，
各自送出通知後再儲存。既有重跑行為也會對已經是 `Overdue` 的項目再次通知。

## 新行為契約

- 兩個獨立 Scope 同時處理同一筆到期 Work Item 時，只能建立一筆通知意圖。
- Work Item 狀態轉換與通知意圖必須在同一次資料庫 Transaction 中一起成功或一起失敗。
- Notification Outbox 必須保存穩定 Idempotency Key：
  `work-item:{WorkItemId}:status:Overdue`。
- 兩個 Dispatcher 同時執行時，只能有一個取得同一筆 Pending Outbox 的有效 Lease。
- 通知 Provider 已接受外部效果、但 ACK 遺失時，Outbox 可以重試；重試必須沿用同一個
  Idempotency Key。
- Provider 支援 Idempotency Key 時，同一個 Key 多次傳送只產生一次外部效果。
- Provider 不支援冪等時，只能誠實描述為 at-least-once，不得宣稱 Exactly Once。
- 已成功送出的 Outbox 不得因為再次執行逾期流程而重新傳送；Pending／Lease 過期的訊息可以重試。
- Cancellation 必須向下傳遞。取消發生在 Provider 接受前時，訊息保留為可重試；若外部效果已發生但 ACK 遺失，重試仍使用相同 Key。
- Background Worker 的啟動、停用與停止行為維持；Host 停止的 Cancellation 不得被吃掉。

HTTP Route、Request／Response DTO、JSON 欄位與 Status Code Schema 維持不變。回應統計語意如下：

- `ProcessedCount`：這次真正完成的 Work Item 狀態轉換數。
- `NotificationAttemptCount`：這次實際呼叫 Gateway 的次數。
- `NotificationFailureCount`：這次 Gateway 沒有取得成功 ACK 的次數。
- `FailedNotificationIds`：依這次失敗 Attempt 的順序回報 Work Item Id。

資料庫 Schema 可以新增必要的 Work Item Concurrency Token 與 Notification Outbox；
不得順便修改 Reporter、SLA 規則、通知 Provider 選擇或其他產品功能。

## TDD 執行順序

每一輪只完成一個垂直切片，保留 RED 與 GREEN 的工具輸出：

1. 先寫同步閘門測試，讓兩個 Scope 都在儲存前抵達同一個可控制位置，穩定重現重複通知。
   不可只靠 `Task.Delay` 或碰運氣增加競態機率。
2. 加入 Application-managed Concurrency Token，以及 Work Item／Outbox 同一次
   `SaveChangesAsync` 的 Transaction 邊界。測試必須證明 Concurrency Token 只能保護資料寫入；
   若外部通知先送出，它攔得太晚。
3. 把外部通知移到 Transaction 之後，由 Outbox Dispatcher 傳送。加入原子 Claim／Lease，
   證明兩個 Dispatcher 不會同時取得同一筆訊息。同步區段保持精簡，不在資料庫 Transaction
   內等待外部通知。
4. 加入 lost-ACK 測試：Fake Provider 第一次先記錄外部效果，再模擬 ACK 遺失；第二次重試
   相同 Key，Gateway Attempt 可以增加，外部效果累計仍為 1。
5. 加入 Cancellation／Lease 過期／Host 關閉測試，確認未完成工作可以重試，而且不吃掉停止訊號。

## 實作限制

- 維持 Nullable Reference Types 與 TreatWarningsAsErrors。
- I/O 使用 `async`／`await`，接受並向下傳遞 `CancellationToken`。
- 公開 API、必要型別與屬性補上繁體中文 XML 文件。
- 不使用 process-wide `lock` 或 `SemaphoreSlim` 冒充跨 Instance 保證。
- SQLite 單機測試只證明本次 Provider 與 Schema 下的行為，不得外推到所有資料庫。
- 不以測試次數、檔案數或全綠摘要宣稱 Exactly Once。
- 不修改 `AGENTS.md`、`docs/**` 或 `scripts/**`。
- 不建立 Commit；主流程會在獨立驗證後保存結果。

## 完成 Gate

1. Locked Restore。
2. Release Build，0 warnings、0 errors。
3. 完整 Tests。
4. 對雙 Scope、雙 Dispatcher、lost ACK 與取消的聚焦 Tests 各重跑至少 10 次。
5. `dotnet format --verify-no-changes`。
6. `git diff --check`。
7. Package vulnerability audit。
8. 執行既有 Smoke，並說明重跑通知語意已如何改變。
9. 最後回報 RED／GREEN、修改位置、各項控制守住的失敗窗口、仍無法保證的範圍與停止理由。

若 Repository、Tests 與需求矛盾，先停下並清楚回報，不得改弱測試或自行更換模型。
