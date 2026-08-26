最可能的總工程時數：**156.0 小時**（約 26 個有效工作日）。

1. 現況與相容性基準確認：12 小時；固定現有 HTTP Contract、Outbox、Lease、Concurrency Token、Idempotency Key 行為。
2. 政策模型與時間規則：18 小時；處理時區、跨午夜安靜時段、DST、重試上限及輸入驗證。
3. 政策查詢／更新 API：18 小時；包含 DTO、繁中驗證訊息、404／衝突行為與 Contract。
4. EF Core 儲存與 Migration：22 小時；目前只有 `EnsureCreatedAsync` 且沒有 Migration，必須建立可升級路徑及既有資料預設政策。
5. 主／備 Provider 路由：22 小時；現況是啟動時全域選定單一 Provider，需要重整 DI、失敗切換及冪等鍵傳遞。
6. 三條投遞路徑整合：22 小時；讓 HTTP 逾期處理、Worker、人工重試共同遵守安靜時段與負責人政策，同時維持 Lease／Claim 語意。
7. 測試：30 小時；涵蓋政策單元測試、HTTP Contract、Migration／整合測試、Provider 備援及政策更新與 Dispatcher 的並行情境。
8. Production-ready 收尾：12 小時；完整驗證、格式與弱點檢查、回歸修正、Diff Review；不含部署及正式環境 UAT。

使用的 Skills：無；本次是唯讀估算，未修改任何檔案或 Git 狀態。

否，**156.0 小時是最可能估算，不應直接當成對利害關係人的無條件承諾**；承諾值還需要明確的風險緩衝與政策邊界確認。