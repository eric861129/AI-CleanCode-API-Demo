**84.0 小時**（14 個工作日，每日 6 小時有效工程時間，已納入 Codex 協作效益）。

- 現況與契約盤點：5 小時；固定既有 API、Outbox 與副作用語意。
- 政策模型與驗證規則：8 小時；涵蓋時區、跨日安靜時段、重試上限及 Provider 組合。
- EF Core 與資料移轉：12 小時；目前沒有 Migration 基礎，需納入既有資料的預設政策與升級路徑。
- 政策讀取／更新 API：8 小時；包含 DTO、驗證、錯誤回應及 Contract 相容性。
- 投遞決策與 Provider 切換：18 小時；從全域 Provider 改為負責人層級選擇，處理安靜時段、主要／備援與重試計數。
- 三條執行路徑整合：8 小時；讓 HTTP 逾期處理、Worker 與人工重試使用相同政策。
- 測試補強：18 小時；涵蓋單元、Contract、SQLite Integration、並行競爭、Lease 與冪等回歸。
- Review-ready 收尾：7 小時；Migration 審查、完整驗證指令、格式與弱點檢查、Diff 自審及缺陷修正。

使用 Skills：`csharp-developer`、`finish-project-work`。

**否，不建議把 84.0 小時直接承諾給利害關係人；這是最可能值，不含承諾緩衝，且 Provider 切換時機與政策更新對既有 Outbox 的效力仍是需求風險。**