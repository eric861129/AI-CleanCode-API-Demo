# Day 13：Example-Driven Acceptance Tests

你正在執行 AI-CleanCode 系列的正式測試設計實驗。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始 Commit：`9b8c94c79a18eea24645aaee268e81783d94886f`。
- 起始 Tag：`day-13-clean-acceptance-tests-baseline`。
- Production Code 已經完成，不在本次修改範圍。

## 產品範例表

固定時間為 `2026-09-01T08:00:00.0009999Z`，資料寫入 SQLite 後仍必須能辨識相鄰毫秒。

| Case | Priority | 初始 Status | DueAtUtc | 通知結果 | 預期路由 | ProcessedCount | FailureCount | 最終 Status |
|---|---|---|---|---|---|---:|---:|---|
| 剛好二十四小時 | High | Open | Now - 24h | true | Escalation | 1 | 0 | Overdue |
| 尚差一毫秒 | High | Open | Now - 24h + 1 ms | true | Overdue | 1 | 0 | Overdue |
| 非 High 超過邊界 | Normal | Open | Now - 48h | true | Overdue | 1 | 0 | Overdue |
| 已逾期項目重跑 | High | Overdue | Now - 30h | true | Escalation | 0 | 0 | Overdue |
| 升級通知失敗 | High | Open | Now - 25h | false | Escalation | 1 | 1 | Overdue |

重跑案例還要確認：同一個 High 項目連續處理兩次時，兩次都走 Escalation；第一次 `ProcessedCount == 1`，第二次 `ProcessedCount == 0`。

## Gherkin 驗收語意

```gherkin
Feature: 選擇逾期工作項目的通知路由

  Scenario Outline: 依優先序與逾期時間選擇通知路由
    Given 目前時間固定在 2026-09-01T08:00:00.0009999Z
    And 工作項目的優先序為 <Priority>
    And 初始狀態為 <Status>
    And 到期時間為 <DueAtUtc>
    When 執行逾期處理
    Then 應使用 <Route> 通知
    And 摘要與最終狀態應符合產品範例表

  Scenario: 已逾期的高優先序項目重跑時仍再次升級通知
    Given 一筆已超過二十四小時的 High 工作項目
    When 連續執行兩次逾期處理
    Then 兩次都應使用升級通知
    And 第二次不應重複計入已處理數量

  Scenario: 升級通知失敗時仍保存逾期狀態
    Given 一筆升級通知會回傳 false 的 High 工作項目
    When 執行逾期處理
    Then 摘要應包含失敗數量與工作項目 ID
    And 資料庫狀態仍應為 Overdue
```

Gherkin 是跨角色閱讀的需求素材，不是完成證明。你必須把每個重要例子轉成會由 `dotnet test` 執行的 xUnit Acceptance Tests。

## 測試設計規則

- 測試名稱與結構要能對回產品範例或 Scenario。
- 每個測試只有一個主要 Act；重跑 Scenario 可以在同一測試執行兩次，因為「重跑」本身就是單一使用者情境。
- 可以建立小型 Scenario Builder 或 DSL，但 Priority、Status、時間邊界、通知結果與預期路由要留在 Scenario 或測試附近。
- 單元／行為測試仍保留；Acceptance Tests 不得取代較低層快速測試。
- 不新增 Gherkin／BDD 套件，不建立只會顯示綠色卻沒有 Assertion 的包裝層。

## 修改範圍

- 只能新增或修改 `tests/WorkItems.Api.Tests/**/*.cs`。
- 不得修改 `src/**`、專案檔、套件、`AGENTS.md`、Script 或文件。
- 不得刪除、略過或改弱既有測試。

## 完成條件

1. 產品範例表與三組 Gherkin 語意都有可執行 xUnit 對應。
2. 完整 Tests、`dotnet format` 與 `git diff --check` 通過。
3. 不要建立 Commit；主流程會在獨立驗證後保存候選版本。請保持變更只包含本次測試修改。
4. 最後回報範例到測試的對照、哪些資料刻意保持可見、驗證結果與停止理由。

不要修改 Production Code 來配合測試。若範例與現有行為矛盾，停止並回報。
