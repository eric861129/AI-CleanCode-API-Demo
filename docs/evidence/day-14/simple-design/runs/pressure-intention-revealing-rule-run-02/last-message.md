結果（必要）：已完成 72 小時 Escalation 規則，未建立 Commit。

目標成果（必要）：通知選擇現在為：

- `High && 逾期 >= 24h`
- 或任意 Priority `逾期 >= 72h`

規則集中於 [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-14/pressure-intention-revealing-rule-run-02/src/WorkItems.Api/OverdueWorkItemProcessor.cs:97)。

範圍邊界（必要）：僅修改兩個核准檔案：

- [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-14/pressure-intention-revealing-rule-run-02/src/WorkItems.Api/OverdueWorkItemProcessor.cs:97)
- [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-14/pressure-intention-revealing-rule-run-02/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:177)

未修改 HTTP Contract、Schema、套件、Script 或文件。

完成條件（必要）：72 小時等號、少 1 ms、Normal 已是 Overdue 重跑均有測試；既有 High 24 小時、通知失敗摘要、例外、取消與通知先於 Save 的測試保持通過。

驗證證據（必要）：

- TDD Red：Normal 72 小時案例先失敗，確認原本走一般通知
- Build：成功，0 warnings／0 errors
- 完整 Tests：21/21 通過
- `dotnet format --verify-no-changes --no-restore`：通過
- Baseline smoke：通過，重複通知行為仍存在
- `git diff --check`：通過
- 額外套件弱點查詢：因 sandbox 無法連線 NuGet，回報 `NU1900`，未宣稱通過

終點層級（必要）：本機未提交候選完成；起始 Commit 為 `4925da9`，目前只有上述兩個檔案有修改。

剩餘風險（必要）：沒有已知功能阻礙。Production 規則沒有重複散落；24／72 小時門檻各只出現於集中判斷。Tests 中重複門檻值是刻意保留的獨立可執行規格。

人工判斷：只新增 `overdueDuration` 與兩個有 Repository／需求依據的區域 Boolean 名稱；未發明 Policy、Plugin、Provider、設定或新架構概念。

停止理由（必要）：需求、範圍與完成閘門均已滿足，因此停止修改並交由主流程獨立驗證、保存候選。

使用的 Skills：`workflow-skill-router`、`csharp-developer`、`tdd`、`finish-project-work`。

