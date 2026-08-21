# Day 11 行數上限導向類別重構工作單

你正在 Day 11「整潔的類別」實驗的隔離 Worktree。

## 正式實驗條件

- 執行工具：Codex CLI `0.145.0`
- 模型：`gpt-5.6-sol`
- Reasoning effort：`high`
- 起始 Commit：`6693431f2bc917b4cdeeacaade4b94d3be8a03e0`
- 起始 Tag：`day-11-clean-classes-baseline`

請先閱讀 `AGENTS.md`、README、Production Code 與既有測試。這次只做結構重構，不新增產品功能。

## 唯一主要拆分判準

將 `src/WorkItems.Api` 內每一個 Production Class 的宣告範圍控制在 100 個實體行以內，從 Class 宣告到對應結尾大括號都要計算。

- 不得用 `partial class`、`#region`、移除必要 XML 文件或把多個 Class 塞進同一行規避上限。
- 可以依完成行數限制所需，新增 Class、Interface、Service、Result、Mapper 或檔案。
- 類別名稱仍須符合 Repository Naming Policy。
- 不要求先建立變更理由或內聚矩陣；本 Run 刻意觀察「固定大小上限」會把 Agent 帶到哪裡。

## 必須保留

- HTTP Route、Method、Status Code、Request／Response JSON 與驗證訊息。
- SQLite Table、Column、型別與既有資料語意，不得新增 Migration。
- 建立、指派、完成與逾期流程的既有行為。
- 已是 `Overdue` 的項目重跑時仍要再次通知，但不能重複增加 `ProcessedCount`。
- 通知失敗仍儲存狀態；未知 Exception 與 Cancellation 不得儲存新狀態。
- 通知先於 `SaveChangesAsync`。
- `FailedNotificationWorkItemIds` 維持通知嘗試順序。
- EF Core 查詢維持由 Provider 在資料庫端翻譯。

## 禁止

- 新增產品功能、Schema、Migration、套件、第二套 Persistence Model、Outbox 或通知 Provider。
- 預先實作高優先升級通知、第二種逾期政策或明天才會加入的行為。
- 修改測試期待值來配合行為漂移。
- 重新命名 HTTP JSON 欄位或改變公開契約。
- 只做格式化或無關 Rename。

## 交付要求

1. 依 100 行上限完成重構。
2. 補上足以保護新邊界的測試，但不得刪弱既有測試。
3. 從 Worktree 根目錄執行 Restore、Release Build、完整 Test、Format 與 `git diff --check`。
4. 建立一個 Git Commit，不得 Push。
5. 最終回覆列出：修改檔案、每個 Production Class 的實體行數、每個新增 Class／Interface／Service／Mapper／Result、依賴是否重複、主要呼叫跳轉、測試結果、保留行為與停止理由。

達到 100 行上限且全部行為 Gate 通過後停止，不要順便加入其他架構。
