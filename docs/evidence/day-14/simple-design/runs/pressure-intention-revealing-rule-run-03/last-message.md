結果（必要）：已完成。Normal 逾期滿 72 小時會使用 Escalation；少 1 ms 仍使用一般通知。

目標成果（必要）：規則落在 [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-14/pressure-intention-revealing-rule-run-03/src/WorkItems.Api/OverdueWorkItemProcessor.cs:97)，使用「任意 Priority 滿 72 小時，或 High 滿 24 小時」判斷，等號邊界採 `<=`。

範圍邊界（必要）：

- 修改 Production 判斷式及 [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-14/pressure-intention-revealing-rule-run-03/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:177)。
- 新增 72 小時等號、少 1 ms、Normal 已 Overdue 重跑三個測試。
- 未修改契約、Schema、套件、Script、文件或其他檔案。
- 使用 Skills：`csharp-developer`、`tdd`、`finish-project-work`。

完成條件（必要）：全部成立。通知先於 Save、失敗摘要、例外／取消、High 24 小時及既有重跑行為均由完整測試維持。

驗證證據（必要）：

- Red：Normal=72 小時測試原先失敗，實際未呼叫 Escalation。
- Release build：成功，0 warnings／0 errors。
- 完整 Tests：21/21 通過。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- 系列 smoke：通過；第二次執行 `ProcessedCount=0`，仍再次通知。
- 人工判斷：72 小時規則與 Priority 無關，High 24 小時規則保持不變；判斷不依賴狀態，因此 Overdue 重跑仍適用。

終點層級（必要）：本機程式碼與測試候選完成；未建立 Commit，HEAD 仍為 `4925da9`。

剩餘風險（必要）：NuGet 弱點查詢因無法連線 `api.nuget.org` 而得到 `NU1900`，未取得最新弱點報告。重複知識僅保留 Production 閾值與測試中的獨立規格數值；未建立常數或設定抽象。新增概念只有「全 Priority 的 72 小時升級條件」，沒有新增 Layer、Plugin 或部署單位。

停止理由（必要）：使用者指定的 Tests、format、diff check 與相關回歸閘門均已通過，修改限定於兩個允許檔案，依要求停止並交由主流程獨立驗證。

