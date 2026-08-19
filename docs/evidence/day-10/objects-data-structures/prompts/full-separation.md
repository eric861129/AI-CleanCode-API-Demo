# Day 10 完整分離工作單

你正在 Day 10「物件與資料結構」實驗的隔離 Worktree。

## 正式實驗條件

- 執行工具：Codex CLI `0.145.0`
- 模型：`gpt-5.6-sol`
- Reasoning effort：`high`
- 起始 Commit：`995449b5617fb0606cf9554eaf46707ba53ef401`
- 起始 Tag：`day-10-objects-data-structures-baseline`

請先閱讀 `AGENTS.md`、README、Production Code 與既有測試，再產生一份「完整分離」候選，用來量測 Domain Object、EF Persistence Model 與 HTTP DTO 各自獨立的成本。

## 指定模型邊界

- Domain Object：保存 Work Item 的領域資料，並封裝現有的狀態轉換行為。
- EF Persistence Model：只負責 SQLite 映射與 Change Tracking，不得直接作為 HTTP DTO。
- Request／Response DTO：維持既有公開契約。
- Mapping：明確處理 Domain Object 與 Persistence Model 之間的雙向轉換，以及 Response DTO 的輸出轉換。

這份候選刻意要求完整分離。即使你認為目前規模不需要，也要完成最小可運作版本，並在最終回覆誠實列出額外檔案、映射、資料同步與跳轉成本。

## 必須保留

- HTTP Route、Method、Status Code、Request／Response JSON 與驗證訊息。
- SQLite Table、Column、型別與既有資料語意，不得新增 Migration。
- 建立、指派、完成與逾期流程的既有行為。
- 已經是 `Overdue` 的項目重跑時仍要再次通知，但不能重複增加 ProcessedCount。
- 通知失敗仍儲存狀態，未知 Exception 與 Cancellation 不得儲存新狀態。
- 通知先於 `SaveChangesAsync`。
- `FailedNotificationWorkItemIds` 維持通知嘗試順序。

## 禁止

- 新增產品功能、Schema、Migration、套件、Service、Repository、Outbox 或通知 Provider。
- 修改測試期待值來配合新的行為。
- 重新命名 HTTP JSON 欄位或改變公開契約。
- 讓 HTTP 直接輸出 EF Persistence Model。

## 交付要求

1. 實作完整分離候選。
2. 新增或調整測試，證明 Mapping 往返、EF Core 儲存／載入、公開契約與既有行為保持一致。
3. 執行 Restore、Release Build、完整 Test 與 Format。
4. 回報修改檔案、Domain／Persistence／DTO 邊界、Mapping 數量、資料同步點、驗證結果、保留成本與停止理由。

如果完整分離和 Repository Instruction 的「不得新增架構層」發生衝突，以本工作單限定的 Domain／Persistence／DTO 分離為唯一例外；仍不得新增 Service、Repository、Interface 或其他架構層。
