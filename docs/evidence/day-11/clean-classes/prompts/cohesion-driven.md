# Day 11 內聚與變更理由導向類別重構工作單

你正在 Day 11「整潔的類別」實驗的隔離 Worktree。

## 正式實驗條件

- 執行工具：Codex CLI `0.145.0`
- 模型：`gpt-5.6-sol`
- Reasoning effort：`high`
- 起始 Commit：`6693431f2bc917b4cdeeacaade4b94d3be8a03e0`
- 起始 Tag：`day-11-clean-classes-baseline`

請先閱讀 `AGENTS.md`、README、Production Code 與既有測試。這次只做結構重構，不新增產品功能。

## 主要拆分判準

先建立目前 Production Class 的方法／狀態／依賴／變更理由矩陣，再決定是否拆分。

- 不設行數或方法數上限。
- 只有當一組方法共享相同狀態或依賴，並且具有可獨立說明、可獨立測試的變更理由時，才拆出新 Class。
- 若方法只是同一個 Use Case 的不同步驟，優先保持靠近，不為縮短檔案而拆散。
- 只有出現替換、多實作或必要測試邊界時才能新增 Interface；不能為每個 Class 自動建立 Interface。
- 只有需要隔離資料表示時才能新增 Mapper／Result；不得把資料來回搬運本身當成內聚改善。
- 類別內容依公開入口、主要流程、細節 Helper 與資料表示安排，讓閱讀方向由高階意圖走向細節。
- 允許最後判斷現況已足夠內聚而不拆分；不得為了交付 Diff 強迫新增抽象。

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

1. 在最終回覆先列出重構前的方法／狀態／依賴／變更理由矩陣，再說明實際拆分或保留理由。
2. 補上足以保護新邊界的測試，但不得刪弱既有測試。
3. 從 Worktree 根目錄執行 Restore、Release Build、完整 Test、Format 與 `git diff --check`。
4. 有實際變更時建立一個 Git Commit，不得 Push；若沒有足夠拆分理由，保持 Worktree 乾淨並明確回報。
5. 最終回覆列出：修改檔案、每個 Production Class 的變更理由、新增 Class／Interface／Service／Mapper／Result、依賴是否重複、主要呼叫跳轉、測試結果、保留成本與停止理由。

沒有第二個獨立變更理由，或拆分後只會增加跳轉與重複依賴時停止。
