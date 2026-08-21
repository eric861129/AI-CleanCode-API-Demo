結果（必要）：已完成。通知路由規則已整理為 `RequiresEscalationNotification`，未建立 Commit。

目標成果（必要）：High 且逾期滿 24 小時走 Escalation；其他到期未完成項目走一般 Overdue Notification，現在可由名稱與結構直接讀出。

範圍邊界（必要）：只修改 [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-14/phase1-intention-revealing-rule-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:84)。新增概念僅為同類別內的規則方法，規則位於[第 97 行](D:/MySelf/AI-CleanCode/.worktrees/day-14/phase1-intention-revealing-rule-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:97)，明確接收 `Priority`、`DueAtUtc`、`currentUtc`。

完成條件（必要）：全部成立。未修改 Tests、契約、Schema、套件、腳本或文件；通知先於 Save、摘要、Exception、Cancellation 與重跑語意未變。

驗證證據（必要）：

- Release build：通過，0 warnings、0 errors
- 完整 Tests：18/18 通過
- `dotnet format --verify-no-changes`：通過
- `git diff --check`：通過
- 範圍檢查：僅 1 個允許的 Production `.cs`
- Baseline smoke：通過，包含既有重複通知語意
- HEAD 仍為 `eb95ef658d5ae5081c1be6e667f7d4e7a8399440`
- NuGet 弱點查詢因沙箱無法連線 `api.nuget.org`，未取得結果；locked restore 改以命令列 `NuGetAudit=false` 後通過，未修改設定

終點層級（必要）：完成未 Commit 的本機重構候選；沒有 Commit、部署或外部狀態變更。

剩餘風險（必要）：本次程式碼沒有已知阻礙；僅缺少需網路的套件弱點查詢結果。

停止理由（必要）：一條規則且只有一個呼叫點，同類別具名方法已足夠。新增 Factory、Resolver、規則型別或 Strategy 體系只會增加跳轉與未來性抽象；指定完成閘門均已通過，因此停止。

使用 Skills：`csharp-developer`、`finish-project-work`。

