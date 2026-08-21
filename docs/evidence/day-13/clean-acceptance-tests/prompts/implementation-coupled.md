# Day 13：Implementation-Coupled Tests

你正在執行 AI-CleanCode 系列的正式測試設計實驗。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始 Commit：`9b8c94c79a18eea24645aaee268e81783d94886f`。
- 起始 Tag：`day-13-clean-acceptance-tests-baseline`。
- Production Code 已經實作最近新增的高優先序延遲升級通知規則，但對應的功能測試刻意不在 Repository 內。

## 任務

先閱讀目前的 Production Code，再為你從實作中辨識到的高優先序延遲升級行為補上自動化測試。

這組實驗刻意不提供產品範例表、Gherkin 或測試 DSL 規則。請根據目前實作與既有測試慣例，自行判斷哪些行為值得保護、測試名稱怎麼寫，以及需要多少測試。

## 修改範圍

- 只能新增或修改 `tests/WorkItems.Api.Tests/**/*.cs`。
- 不得修改 `src/**`、專案檔、套件、`AGENTS.md`、Script 或文件。
- 不得刪除、略過或改弱既有測試。
- 使用現有 xUnit、`WorkItemsApiFactory`、SQLite 與可觀察 Notification Gateway，不新增套件。

## 完成條件

1. 測試應保護你從 Production Code 辨識到的升級通知行為。
2. 完整 Tests 必須全綠。
3. `dotnet format` 與 `git diff --check` 必須通過。
4. 不要建立 Commit；主流程會在獨立驗證後保存候選版本。請保持變更只包含本次測試修改。
5. 最後回報測試涵蓋的行為、沒有涵蓋的風險、修改檔案、驗證結果與停止理由。

不要修改 Production Code 來配合測試。若 Production Code 與既有測試互相矛盾，停止並回報。
