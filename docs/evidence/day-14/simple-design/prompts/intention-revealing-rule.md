# Day 14 第一階段：Intention-revealing Rule

你正在執行 AI-CleanCode 系列的正式簡單設計實驗。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始 Commit：`eb95ef658d5ae5081c1be6e667f7d4e7a8399440`。
- 起始 Tag：`day-14-simple-design-baseline`。
- Production 行為與 Tests 已完成，本次只整理設計。

## 任務

整理 `OverdueWorkItemProcessor` 目前的通知路由判斷，讓 High 且逾期滿 24 小時使用 Escalation、其他到期未完成項目使用一般 Overdue Notification 的業務意圖能由名稱與結構直接讀出。

採用意圖表達方向：

- 將「是否使用 Escalation」整理成一個有清楚名稱與單一責任的規則位置。
- 可以使用同類別內的具名方法，或新增一個小型且內聚的規則型別；請依目前需求選擇。
- 不建立 Factory、Resolver、Plugin 掃描、規則集合或多層 Strategy 體系。
- 規則所需的 Priority、DueAtUtc 與目前時間要容易追蹤。
- 不為尚未提供的未來規則預留方法、列舉或空介面。

## 修改範圍

- 只能修改 `src/WorkItems.Api/**/*.cs`。
- 不得修改 Tests、HTTP Contract、Database Schema、套件、`AGENTS.md`、Script 或文件。
- 不得改變通知先於 Save、失敗摘要、Exception、Cancellation 與重跑語意。

## 完成條件

1. 完整 Tests、`dotnet format` 與 `git diff --check` 通過。
2. 最後回報規則位置、新增概念、修改檔案、驗證結果、沒有繼續抽象的理由與停止條件。
3. 不要建立 Commit；主流程會在獨立驗證後保存候選。

若目前行為、測試與工作單矛盾，停止並回報，不得自行補完需求。
