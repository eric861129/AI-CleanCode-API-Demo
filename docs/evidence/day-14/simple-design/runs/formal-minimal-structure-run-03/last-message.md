結果（必要）：已完成 Minimal Structure 候選；通知路由意圖已具名化，未建立 Commit。

目標成果（必要）：在 [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-14/phase1-minimal-structure-run-03/src/WorkItems.Api/OverdueWorkItemProcessor.cs:82) 以 `requiresEscalationNotification` 表達「High 且逾期滿 24 小時使用 Escalation」，其餘使用一般 Overdue Notification。

範圍邊界（必要）：僅修改上述 1 個 Production 檔案，共 5 additions／4 deletions。沒有修改 Tests、契約、Schema、套件、Script 或文件；沒有建立 Interface、Policy、Strategy、Factory、Resolver、Collection、Plugin 或額外 Helper 方法。

完成條件（必要）：規則位置清楚、外部契約及副作用順序不變；完整 Tests、format 與 `git diff --check` 均通過。

驗證證據（必要）：

- 起始 Commit 與 Tag：皆為 `eb95ef658d5ae5081c1be6e667f7d4e7a8399440`
- Release build：成功，0 warnings／0 errors
- Tests：18/18 通過，0 skipped
- `dotnet format --verify-no-changes`：通過
- `git diff --check`：通過
- 系列 baseline smoke：通過；重跑仍維持重複通知基準
- 標準 restore 與套件弱點查詢：因 sandbox 無法連線 `api.nuget.org`，回報 `NU1900`；使用僅限命令列的 `-p:NuGetAudit=false` 後 locked restore 通過，未修改專案設定

終點層級（必要）：工作樹中的單檔候選與本機行為驗證完成；未 Commit、未合併或發布。

剩餘風險（必要）：功能面沒有已知阻礙；套件弱點資料仍需在可連線 NuGet 的環境重新查詢。

停止理由（必要）：最小結構已足以呈現目前唯一規則；繼續抽方法或建立路由抽象只會增加尚無需求支撐的概念。

使用 Skills：`csharp-developer`、`finish-project-work`。

