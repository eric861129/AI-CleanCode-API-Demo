結果（必要）：已完成 72 小時 Escalation 規則，候選尚未 Commit。

目標成果（必要）：Normal 恰好逾期 72 小時走 Escalation；少 1 ms 仍走一般通知；High 24 小時規則保持不變。

範圍邊界（必要）：只修改：

- [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-14/pressure-minimal-structure-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:24)
- [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-14/pressure-minimal-structure-run-01/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:176)

完成條件（必要）：

- 新規則落點：既有 Processor 的通知選擇條件。
- 判斷式為「逾期滿 72 小時，或 High 逾期滿 24 小時」。
- 重複知識：Production 中 24／72 小時定義各只有一處；測試中的邊界數值是必要的可執行規格。
- 新增概念：僅新增「全 Priority Escalation 截止點」，沒有新增 Layer、Service、設定或部署單位。
- 人工判斷：通知呼叫、`MarkOverdue`、失敗摘要及 `SaveChangesAsync` 順序均未移動；HTTP Contract、Schema、套件不變。

驗證證據（必要）：

- TDD 紅燈：Normal 恰好 72 小時測試先失敗。
- Release Build：成功，0 warnings、0 errors。
- 完整 Tests：20/20 通過。
- `dotnet format --verify-no-changes --no-restore`：通過。
- `git diff --check`：通過。
- Baseline smoke：通過；第二次執行 `ProcessedCount=0`，仍再次通知。
- NuGet 弱點查詢：因環境無法連線 `api.nuget.org`，未取得線上結果。

終點層級（必要）：未 Commit 的本機程式碼候選；沒有部署、資料異動或外部契約變更。

剩餘風險（必要）：沒有已知行為阻礙；僅套件弱點線上查詢需在具 NuGet 網路的獨立驗證環境補跑。

停止理由（必要）：需求、測試與目前候選結構一致，完成閘門已通過；依指示停止且不建立 Commit。

使用 Skills：`csharp-developer`、`tdd`、`finish-project-work`。

