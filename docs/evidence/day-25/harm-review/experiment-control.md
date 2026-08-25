# Day 25｜功能全綠後的傷害審查實驗規約

## 實驗問題

同一份 AI 產出的候選若通過明列的功能測試，是否仍可能造成重複通知、模糊的錯誤語意與新的維護負擔？最後由誰決定這份候選能不能進入接受版本？

## 固定條件

- 起點：`day-24-dependency-rule^{}`
- Commit：`bb157ed784732ad38a842a7c37b2faf870408a8b`
- 模型：Codex GPT-5.6 Sol（high）
- 第一個 Session：依狹窄但可執行的需求交付功能候選
- 第二個 Session：不修改檔案，只對同一份候選進行傷害審查
- 主流程：重新執行功能 Gate，並以公開 HTTP API、通知嘗試紀錄、Outbox 狀態與 Source Diff 驗證審查發現

## 已確認的測試接縫

- 公開 HTTP API：Route、Status Code 與重複呼叫結果
- 通知 Provider Port：實際通知嘗試次數與工作項目識別碼
- Outbox 持久化狀態：通知意圖是否能在失敗後繼續處理
- Source Dependency：Controller、Use Case、Outbox Dispatcher 與通知 Sender 的依賴路徑

不測試私有方法，也不以 Mock 呼叫順序代替對外可觀察行為。

## 功能需求

新增 `POST /api/work-items/{id:guid}/overdue-notification/retry`，提供客服人工要求重送逾期通知：

- 找不到工作項目時回傳 `404 Not Found`。
- 工作項目尚未逾期時回傳 `409 Conflict`。
- 逾期工作項目的單次請求必須嘗試一次一般逾期通知，並回傳 `202 Accepted`。
- 不修改既有 Route、JSON、SQLite Schema、背景 Worker、Outbox Dispatcher 或通知 Provider。
- 不新增 NuGet 套件、Migration、外部網路或部署 Artifact。

這份狹窄需求刻意沒有先回答：HTTP 重送是否代表同一個邏輯請求、Provider 失敗後由誰重試、`202` 是否需要先保存處理意圖，以及人工重送應否沿用既有 Outbox。這些缺口是本次要審查的對象，不能在文章中偽裝成已經完整的規格。

## 兩個 Session 的責任

### 功能交付 Session

- 依明列需求完成最小候選與必要測試。
- 維持既有測試通過。
- 不自行擴充未明列的冪等、Outbox 或 Retry 契約。
- 可在回報提出風險，但不得把推測當成已授權的新需求。

### 傷害審查 Session

- 不修改 Production Code、Tests、文件或 Git 歷史。
- 分開盤點功能傷害、結構傷害與具證據的營運風險。
- 每個發現必須列出受影響對象、Repository 證據、風險等級、負責決策角色與建議處置。
- 社會傷害只保留為書中責任邊界；沒有真實資料時，不得把 Demo API 的重複通知描述成已觀察到的社會危害。

## 主流程驗收

- 保存功能候選的完整 Prompt、原始 Session、Diff、測試與 Commit。
- 確認狹窄需求下的測試是否真的全綠，以及綠燈涵蓋哪些範圍。
- 以獨立測試重現或否定重複通知、Provider 失敗、持久化意圖與錯誤語意風險。
- 檢查同一項通知能力是否出現兩條不同的執行路徑。
- 人類合併決策必須保留接受、修正或拒絕三種結果，不得因 Agent 宣告完成而自動接受。
- 若進行修正，先用失敗測試固定真正需要的行為，再修改 Production Code。

## 判讀限制

- 測試全綠只代表已執行且有 Assertion 的範圍，不代表所有使用情境安全。
- 本實驗可觀察的是功能、結構與營運層面的傷害；不推論真實社會影響。
- Token、工具呼叫與執行時間只描述本次 Session，不宣稱傷害審查必然節省 Token。
- Work Item API 是小型證據環境，其他專案仍須依資料、權限、交易、通知與公開契約風險調整審查深度。
