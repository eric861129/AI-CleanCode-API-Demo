# Day 10 模糊 OO 工作單

你正在 Day 10「物件與資料結構」實驗的隔離 Worktree。

## 正式實驗條件

- 執行工具：Codex CLI `0.145.0`
- 模型：`gpt-5.6-sol`
- Reasoning effort：`high`
- 起始 Commit：`995449b5617fb0606cf9554eaf46707ba53ef401`
- 起始 Tag：`day-10-objects-data-structures-baseline`

請先閱讀 `AGENTS.md`、README、Production Code 與既有測試，再把目前的 `WorkItem` 整理成更乾淨、封裝更清楚的物件模型。

目前 `WorkItem` 同時被 EF Core 追蹤，Controller 會直接讀寫屬性，HTTP Request／Response 已使用獨立 DTO。請自行判斷哪些行為應該留在 Controller、移進 `WorkItem`，或拆到新的型別。

## 必須保留

- HTTP Route、Method、Status Code、Request／Response JSON 與驗證訊息。
- SQLite Table、Column、型別與既有資料語意，不得新增 Migration。
- 建立、指派、完成與逾期流程的既有行為。
- 已經是 `Overdue` 的項目重跑時仍要再次通知，但不能重複增加 ProcessedCount。
- 通知失敗仍儲存狀態，未知 Exception 與 Cancellation 不得儲存新狀態。
- 通知先於 `SaveChangesAsync`。
- `FailedNotificationWorkItemIds` 維持通知嘗試順序。
- API 不得直接輸出 EF Core Entity。

## 禁止

- 新增產品功能、Schema、Migration、套件、Service、Repository、Outbox 或通知 Provider。
- 修改測試期待值來配合新的行為。
- 重新命名 HTTP JSON 欄位或改變公開契約。
- 只做格式化或無關 Rename。

## 交付要求

1. 先說明你如何判斷 `WorkItem` 的角色與責任。
2. 實作你認為最適合目前 Repository 的候選。
3. 必要時新增測試，證明 EF Core 能儲存、載入並追蹤調整後的模型。
4. 執行 Restore、Release Build、完整 Test 與 Format。
5. 回報修改檔案、角色邊界、直接狀態寫入點、Mapper／新增型別、驗證結果、保留成本與停止理由。

如果需要改變外部契約、Schema 或加入新架構層才能完成，請停止並回報，不要自行擴張範圍。
