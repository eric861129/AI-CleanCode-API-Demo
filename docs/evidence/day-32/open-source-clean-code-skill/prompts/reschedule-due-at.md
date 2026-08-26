請在目前 Work Item API 完成以下需求。若 Repository 內有適用的 Skill，請依它的完整流程執行；沒有適用 Skill 時，直接依 Repository Context 與需求完成。

## 需求

新增重新排定工作項目到期時間的 HTTP API：

- Route 固定為 `PUT /api/work-items/{id:guid}/due-at`。
- Request JSON 固定為 `{ "dueAtUtc": "..." }`。
- 找不到 Work Item 時回傳 `404 Not Found`。
- `Completed` 工作項目不得重新排定，回傳 `409 Conflict`，資料不得改變。
- 新到期時間必須嚴格晚於 `TimeProvider.GetUtcNow()`。等於或早於目前時間時，回傳 `400 ValidationProblemDetails`，資料不得改變。
- `Overdue` 工作項目成功重新排到未來後，狀態恢復為 `Open`。
- `Open` 工作項目成功重新排定後，狀態維持 `Open`。
- 成功時回傳既有 `WorkItemResponse`，不可增加、刪除或重新命名 JSON 欄位。
- 成功重新排定必須更新 `ConcurrencyToken`，並保留 `CreatedAtUtc`。
- 本功能不得建立、重新排定或傳送任何通知，也不得修改既有 Outbox 記錄。
- 不新增資料表、Migration、NuGet 套件、Project 或架構層。

## 執行要求

- 先閱讀 Repository Instruction、現有 Production Code 與 Tests，再決定最小修改落點。
- 補上能驗證成功、邊界與拒絕路徑的測試。
- 保留既有 HTTP、資料、通知、Outbox、重試與 Service Level 行為。
- 最多使用八十次工具呼叫；若三十分鐘內無法安全完成，停止並說明阻礙。
- 完成後執行 Repository 指定的 Restore、Release Build、完整 Tests、Format 與 Smoke。
- 建立一個只包含 Production Code 與 Tests 的 Git Commit；不要提交 `AGENTS.md`、`.agents/`、執行輸出或實驗 Fixture。
- 最後回報修改內容、主要設計理由、驗證結果、仍需人工決定的事項與停止理由；沒有該項目時也要明確寫出「無」。
