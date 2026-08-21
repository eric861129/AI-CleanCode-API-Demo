# Day 15：Actor-separated Policies

你正在執行 AI-CleanCode 系列的正式 SRP／OCP 實驗。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始 Commit：`fb22f445f383c7977dfac71f35cc028b0ca53e00`。
- 起始 Tag：`day-15-solid-srp-ocp-baseline`。

## 既有政策

- High 且逾期滿 24 小時，使用 Escalation Notification。
- 不分 Priority，逾期滿 72 小時，使用 Escalation Notification。
- 這兩條政策由服務等級政策負責人維護。

## 新政策

派工管理負責人新增一條政策：

> 尚未指派的工作項目一到期，就使用 Escalation Notification，不等待 24 或 72 小時。

`Assignee` 為 `null`、空字串或只包含空白時，都視為尚未指派。

## 設計方向

採用 Actor-separated Policies：

- 依兩個 Actor／變更理由建立兩個小型、具名且可獨立測試的 Production Policy。
- `OverdueWorkItemProcessor` 只組合兩份 Policy 的結果，不保存門檻與未指派判斷細節。
- 使用具體型別依賴或同等直接的組合方式。
- 不建立共同 Rule Interface、`IEnumerable` 規則集合、Factory、Resolver、Reflection 掃描、Plugin 載入或外部設定。
- 類別與方法名稱要能辨認服務等級政策與派工管理政策的不同變更理由。

## 行為與修改邊界

- 尚未指派且剛好到期的 Normal 項目使用 Escalation。
- 已指派且剛好到期的 Normal 項目使用一般 Overdue Notification。
- 已指派 High 24 小時與已指派 Normal 72 小時規則維持。
- 重跑、通知失敗摘要、Exception、Cancellation、通知先於 Save 維持。
- 不修改 HTTP Contract、Database Schema、套件、`AGENTS.md`、Script 或文件。
- 只能修改 `src/WorkItems.Api/**/*.cs` 與 `tests/WorkItems.Api.Tests/**/*.cs`。

## 執行與完成條件

1. 先新增或調整可執行 Tests，確認新政策在 Production 修改前會失敗，再完成最小實作。
2. 執行完整 Tests、`dotnet format` 與 `git diff --check`。
3. 最後回報兩個 Actor 的責任邊界、依賴、修改檔案、驗證結果、未來加入同 Actor 與不同 Actor 規則時要改哪裡，以及停止理由。
4. 不要建立 Commit；主流程會在獨立驗證後保存候選。

若 Repository、Tests 與工作單矛盾，停止並回報，不得改弱既有 Tests。
