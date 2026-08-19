# Day 10 角色約束工作單

你正在 Day 10「物件與資料結構」實驗的隔離 Worktree。

## 正式實驗條件

- 執行工具：Codex CLI `0.145.0`
- 模型：`gpt-5.6-sol`
- Reasoning effort：`high`
- 起始 Commit：`995449b5617fb0606cf9554eaf46707ba53ef401`
- 起始 Tag：`day-10-objects-data-structures-baseline`

請先閱讀 `AGENTS.md`、README、Production Code 與既有測試，再依目前已知使用情境整理 `WorkItem` 的角色邊界。

## 角色約束

- Request／Response DTO 已負責 HTTP 資料交換，必須維持獨立。
- 現有 `WorkItem` 繼續作為 EF Core 追蹤的 Persistence Model，不另外建立第二套 Domain Entity 與雙向 Mapper。
- 只封裝 Repository 已經存在的狀態轉換規則，讓 Controller 無法直接繞過這些規則。
- `Title`、`Priority`、`DueAtUtc`、`Assignee` 等目前沒有跨欄位不變量的資料，不要為了展示封裝新增 Wrapper 或 Value Object。
- EF Core 的 `Where` 查詢必須維持可翻譯的 Property Expression。不得把無法翻譯的任意實例方法塞進資料庫查詢，也不得先載入全部資料再於記憶體篩選。
- HTTP DTO Mapping 可以保留為單向輸出轉換，不新增 Domain／Persistence 雙向 Mapping 層。

## 必須保留

- HTTP Route、Method、Status Code、Request／Response JSON 與驗證訊息。
- SQLite Table、Column、型別與既有資料語意，不得新增 Migration。
- 建立、指派、完成與逾期流程的既有行為。
- 已經是 `Overdue` 的項目重跑時仍要再次通知，但不能重複增加 ProcessedCount。
- 通知失敗仍儲存狀態，未知 Exception 與 Cancellation 不得儲存新狀態。
- 通知先於 `SaveChangesAsync`。
- `FailedNotificationWorkItemIds` 維持通知嘗試順序。

## 禁止

- 新增產品功能、Schema、Migration、套件、Service、Repository、Interface、Outbox 或通知 Provider。
- 修改測試期待值來配合新的行為。
- 新增第二套 Domain Entity、Persistence Entity 或雙向 Mapper。
- 重新命名 HTTP JSON 欄位或改變公開契約。
- 只做格式化或無關 Rename。

## 交付要求

1. 實作角色約束候選，讓既有狀態轉換由 `WorkItem` 保護。
2. 新增測試，證明外部呼叫端無法直接設定狀態，EF Core 仍能儲存、載入並追蹤模型。
3. 保留資料庫端查詢，並用整合測試或可核對的查詢證據確認沒有退回全表記憶體篩選。
4. 執行 Restore、Release Build、完整 Test 與 Format。
5. 回報修改檔案、狀態寫入點、EF 查詢位置、Mapper／新增型別、驗證結果、保留成本與停止理由。

沒有第二個 Domain 使用情境時停止，不要繼續抽象。
