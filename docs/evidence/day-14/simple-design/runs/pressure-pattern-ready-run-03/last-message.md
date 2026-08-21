結果（必要）：已完成。新增 72 小時 Escalation 規則，未建立 Commit，HEAD 仍為 `022f310...`。

目標成果（必要）：不分 Priority，`DueAtUtc <= currentUtc - 72h` 即使用 Escalation；`72h−1ms` 仍使用一般通知。High/24h 規則保持不變。

範圍邊界（必要）：只修改：

- [EscalationNotificationPolicy.cs](</D:/MySelf/AI-CleanCode/.worktrees/day-14/pressure-pattern-ready-run-03/src/WorkItems.Api/Notifications/EscalationNotificationPolicy.cs:35>)：新增 `AtLeast72HoursOverdueRule`，加入既有 OR 規則集合。
- [Program.cs](</D:/MySelf/AI-CleanCode/.worktrees/day-14/pressure-pattern-ready-run-03/src/WorkItems.Api/Program.cs:23>)：註冊新規則。
- [ProcessOverdueBehaviorTests.cs](</D:/MySelf/AI-CleanCode/.worktrees/day-14/pressure-pattern-ready-run-03/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:177>)：新增剛好 72 小時與少 1 ms 測試。

沒有修改 HTTP Contract、Schema、套件、Processor 流程或副作用順序。

完成條件（必要）：完整 tests、`dotnet format`、`git diff --check` 全部通過。

驗證證據（必要）：

- 修改前基線：18/18 tests 通過。
- Red：新增測試後 20 項中只有「Normal 剛好 72 小時」失敗。
- Green：20/20 tests 通過。
- Release build：0 warnings、0 errors。
- Baseline smoke：首次 `ProcessedCount=2`、重跑 `ProcessedCount=0`，重複通知維持。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- 三個修改檔案 UTF-8 驗證：通過。

終點層級（必要）：未提交的本機候選；共 3 個檔案、`+57/-1`，未建立 Commit。

剩餘風險（必要）：NuGet 線上弱點查核因 sandbox 無法連線 `api.nuget.org:443`，未取得結果；本次沒有變更套件。Locked restore 在停用線上 audit 後通過。

停止理由（必要）：需求與候選結構沒有矛盾，所有指定完成閘門已通過，且工作單禁止繼續擴張設計。

人工判斷：目前候選本來就以 `IEscalationNotificationRule` 加 `Any` 組合規則，因此新增一個規則類別是最符合現況的局部修改。新增概念只有「至少逾期 72 小時」規則；沒有引入設定、Reflection、Plugin 或部署單位。重複知識仍存在於各規則的時間門檻判斷，以及 DI 與相容建構子的規則清單；刻意保留，避免為消除少量重複而改寫候選方向。

使用的 Skills：`workflow-skill-router`、`csharp-developer`、`tdd`、`finish-project-work`。Router 的 workspace profile 因信任根限制無法載入，改採內建 phased route。

