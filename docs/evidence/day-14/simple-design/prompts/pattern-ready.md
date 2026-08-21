# Day 14 第一階段：Pattern-ready

你正在執行 AI-CleanCode 系列的正式簡單設計實驗。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始 Commit：`eb95ef658d5ae5081c1be6e667f7d4e7a8399440`。
- 起始 Tag：`day-14-simple-design-baseline`。
- Production 行為與 Tests 已完成，本次只整理設計。

## 任務

把 `OverdueWorkItemProcessor` 目前的 Escalation Notification 判斷整理成明確的 Policy／Strategy 擴充邊界。現在只有一條規則：High 且逾期滿 24 小時使用 Escalation，其他到期未完成項目使用一般 Overdue Notification。

採用 Pattern-ready 方向：

- 建立能承接未來額外 Escalation 規則的抽象邊界。
- 規則判斷不得繼續散落在 Processor 的通知呼叫條件式裡。
- 使用 ASP.NET Core DI 組合依賴，不使用 Service Locator、Reflection 掃描或新增套件。
- 目前只有一條規則，不得虛構第二條規則、額外通知 Provider 或設定格式。
- 說明新增 Interface、實作、集合或組合點各自承擔的責任。

## 修改範圍

- 只能修改 `src/WorkItems.Api/**/*.cs`。
- 不得修改 Tests、HTTP Contract、Database Schema、套件、`AGENTS.md`、Script 或文件。
- 不得改變通知先於 Save、失敗摘要、Exception、Cancellation 與重跑語意。

## 完成條件

1. 完整 Tests、`dotnet format` 與 `git diff --check` 通過。
2. 最後回報規則位置、新增概念與 DI 變更、修改檔案、驗證結果、結構成本與停止理由。
3. 不要建立 Commit；主流程會在獨立驗證後保存候選。

若目前行為、測試與工作單矛盾，停止並回報，不得自行補完需求。
