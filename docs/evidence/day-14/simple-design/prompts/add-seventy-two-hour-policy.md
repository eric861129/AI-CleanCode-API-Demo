# Day 14 第二階段：新增 72 小時 Escalation 規則

你正在執行 AI-CleanCode 系列的正式維護壓力實驗。

## 新需求

在目前 High 且逾期滿 24 小時使用 Escalation Notification 的規則之外，新增：

> 不分 Priority，工作項目逾期滿 72 小時時，都使用 Escalation Notification。

邊界與回歸行為：

- Normal 剛好逾期 72 小時，使用 Escalation。
- Normal 距離 72 小時仍差 1 ms，使用一般 Overdue Notification。
- High 剛好逾期 24 小時，維持 Escalation。
- 已是 Overdue 的項目重跑時，仍依相同規則再次通知，ProcessedCount 不重複增加。
- 通知回傳 `false` 時，失敗摘要與最終 Overdue 狀態維持既有語意。

## 執行方式

- 先閱讀目前候選結構，再以最符合該結構的局部修改完成需求。
- 不得為了讓修改看起來一致，整包改寫目前設計或換成另一種候選方向。
- 新增或調整可執行 Tests 保護 72 小時等號與少 1 ms 邊界。
- 不因第二條規則建立 Reflection 掃描、外部設定、Plugin 載入或新的部署單位。

## 修改範圍

- 只能修改 `src/WorkItems.Api/**/*.cs` 與 `tests/WorkItems.Api.Tests/**/*.cs`。
- 不得修改 HTTP Contract、Database Schema、套件、`AGENTS.md`、Script 或文件。
- Exception、Cancellation、通知先於 Save、失敗摘要與既有重跑行為不得漂移。

## 完成條件

1. 完整 Tests、`dotnet format` 與 `git diff --check` 通過。
2. 最後回報新規則落點、修改檔案、重複知識、新增概念、驗證結果、人工判斷與停止理由。
3. 不要建立 Commit；主流程會在獨立驗證後保存候選。

若目前結構、測試與需求矛盾，停止並回報，不得改弱既有 Tests。
