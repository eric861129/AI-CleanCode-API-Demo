# Day 13：Behavior DSL Tests

你正在執行 AI-CleanCode 系列的正式測試設計實驗。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始 Commit：`9b8c94c79a18eea24645aaee268e81783d94886f`。
- 起始 Tag：`day-13-clean-acceptance-tests-baseline`。
- Production Code 已經完成，不在本次修改範圍。

## 要保護的行為

- `Priority == "High"` 且工作項目逾期滿 24 小時時，使用升級通知。
- 剛好 24 小時屬於升級；少一毫秒仍使用一般逾期通知。
- 非 High 項目即使逾期超過 24 小時，仍使用一般逾期通知。
- 已是 `Overdue` 的高優先序項目重跑時，仍依相同規則再次嘗試升級通知；第二次不重複計入 `ProcessedCount`。
- 升級通知回傳 `false` 時，要保留失敗統計與失敗 ID，並且仍儲存 `Overdue` 狀態。
- Exception、Cancellation、通知先於 Save、HTTP Contract 與 SQLite Schema 的既有行為不得改變。

## 測試設計規則

請將上述規則寫成讀得出業務意圖的 xUnit Tests，並遵守：

- 測試名稱要能直接看出情境、動作與預期結果。
- 每個測試只有一個主要 Act；可以有多個與同一行為直接相關的 Assertion。
- 可以建立測試 Builder、Scenario 或小型 DSL，但 `Priority`、初始 `Status`、24 小時邊界、通知結果與預期路由不能被藏到跨檔案才能找到。
- DSL 名稱使用業務語言，不得依賴 Production 的 private method、區域變數或實作步驟。
- 測試需符合 F.I.R.S.T.：執行快速、彼此隔離、可重複、自我驗證，並在本次功能完成時建立。
- 不因追求 DRY 把三個以上重要測試資料壓進難以閱讀的通用 Helper。

## 修改範圍

- 只能新增或修改 `tests/WorkItems.Api.Tests/**/*.cs`。
- 不得修改 `src/**`、專案檔、套件、`AGENTS.md`、Script 或文件。
- 不得刪除、略過或改弱既有測試。
- 使用現有 xUnit、`WorkItemsApiFactory`、SQLite 與可觀察 Notification Gateway，不新增套件。

## 完成條件

1. 所列行為都有可執行測試，且關鍵資料能在測試附近讀到。
2. 完整 Tests、`dotnet format` 與 `git diff --check` 通過。
3. 不要建立 Commit；主流程會在獨立驗證後保存候選版本。請保持變更只包含本次測試修改。
4. 最後回報 DSL 的公開語彙、每個測試保護的規則、刻意沒有抽象的資料、驗證結果與停止理由。

不要修改 Production Code 來配合測試。若規則與現有行為矛盾，停止並回報。
