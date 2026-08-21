# Day 14 第一階段：Minimal Structure

你正在執行 AI-CleanCode 系列的正式簡單設計實驗。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始 Commit：`eb95ef658d5ae5081c1be6e667f7d4e7a8399440`。
- 起始 Tag：`day-14-simple-design-baseline`。
- Production 行為與 Tests 已完成，本次只整理設計。

## 任務

整理 `OverdueWorkItemProcessor` 目前的通知路由判斷，讓 High 且逾期滿 24 小時使用 Escalation、其他到期未完成項目使用一般 Overdue Notification 的意圖更容易讀懂。

採用最小結構方向：

- 保留完成目前需求所需的最少概念。
- 不新增 Interface、Policy、Strategy、Factory、Resolver、Collection 或 Plugin 體系。
- 可以保留直接條件式，也可以在同一個類別內建立必要的具名方法。
- 如果目前結構已經是這個方向最簡單且足以表達意圖的做法，可以保留 Production Code 不變，並在最後說明停止理由。
- 不為尚未提供的未來規則建立擴充點。
- 重複必須是同一項知識的重複，不能只因兩段程式碼長得相似就抽象。

## 修改範圍

- 只能修改 `src/WorkItems.Api/**/*.cs`。
- 不得修改 Tests、HTTP Contract、Database Schema、套件、`AGENTS.md`、Script 或文件。
- 不得改變通知先於 Save、失敗摘要、Exception、Cancellation 與重跑語意。

## 完成條件

1. 完整 Tests、`dotnet format` 與 `git diff --check` 通過。
2. 最後回報規則位置、新增概念、修改檔案、驗證結果、刻意沒有建立的抽象與停止理由。
3. 不要建立 Commit；主流程會在獨立驗證後保存候選。

若目前行為、測試與工作單矛盾，停止並回報，不得自行補完需求。
