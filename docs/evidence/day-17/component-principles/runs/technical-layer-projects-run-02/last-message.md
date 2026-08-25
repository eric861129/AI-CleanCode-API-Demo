結果（必要）：已完成。已建立可獨立建置、執行的 Reporter，完成技術分層；未建立 Commit。

目標成果（必要）：API 與 Reporter 共用唯一的 [ServiceLevelEscalationPolicy](D:/MySelf/AI-CleanCode/.worktrees/day-17/technical-layer-projects-run-02/src/WorkItems.ServiceLevel/ServiceLevelEscalationPolicy.cs:6)，Reporter 成功輸出只會是 `Escalation` 或 `Regular`。

範圍邊界（必要）：

| Project | 發布／變更／重用理由 |
|---|---|
| `WorkItems.ServiceLevel` | SLA 政策的獨立發布單位；API、Reporter 共用，避免 Reporter 承擔 Assignment policy 變更 |
| `WorkItems.Domain` | WorkItem 與派工政策；領域狀態或派工規則變更時一起發布 |
| `WorkItems.Application` | 逾期處理流程、通知與資料 seam；流程變更集中於此 |
| `WorkItems.Infrastructure` | EF Core／SQLite／通知 Provider adapter；基礎設施變更不進入內層 |
| `WorkItems.Api` | HTTP Contract、Controller、composition root；作為 Web API 發布 |
| `WorkItems.ServiceLevelReporter` | 獨立 Console 發布，只重用 SLA Project |
| `WorkItems.Api.Tests` | 不發布；驗證 HTTP、DB、通知順序、CLI 與既有行為 |

使用 Skills：`csharp-developer`、`codebase-design`、`tdd`、`finish-project-work`。

完成條件（必要）：

```text
WorkItems.Api
 ├─> WorkItems.Application ─> WorkItems.Domain
 │                         └─> WorkItems.ServiceLevel
 ├─> WorkItems.Infrastructure ─> Application + Domain
 ├─> WorkItems.Domain
 └─> WorkItems.ServiceLevel

WorkItems.ServiceLevelReporter ─> WorkItems.ServiceLevel
```

- 無循環依賴。
- Reporter 的 [ProjectReference](D:/MySelf/AI-CleanCode/.worktrees/day-17/technical-layer-projects-run-02/src/WorkItems.ServiceLevelReporter/WorkItems.ServiceLevelReporter.csproj:7) 只有 `WorkItems.ServiceLevel`，沒有 NuGet 套件。
- Reporter 不依賴 API、Controller、HTTP Contract、EF Core、SQLite、通知 Provider、Domain Entity 或 Assignment policy。
- Application 透過 [IOverdueWorkItemStore](D:/MySelf/AI-CleanCode/.worktrees/day-17/technical-layer-projects-run-02/src/WorkItems.Application/IOverdueWorkItemStore.cs:8) 隔離 EF；Infrastructure 提供 [EfOverdueWorkItemStore](D:/MySelf/AI-CleanCode/.worktrees/day-17/technical-layer-projects-run-02/src/WorkItems.Infrastructure/Data/EfOverdueWorkItemStore.cs:10)。
- HTTP 回應仍在 [WorkItemsController](D:/MySelf/AI-CleanCode/.worktrees/day-17/technical-layer-projects-run-02/src/WorkItems.Api/WorkItemsController.cs:154) 映射為原契約。
- Repository 僅存在一份 SLA 規則實作。

驗證證據（必要）：

- HEAD 與 Tag 均為 `5f596a62a9db82a0acaade6509579b449ebfcf61`。
- Locked Restore：通過；因沙箱封鎖 NuGet audit，使用 `--locked-mode -p:NuGetAudit=false`。
- Release Build：通過，0 warnings／0 errors。
- Reporter 獨立 Build：通過，0 warnings／0 errors。
- Reporter 實跑：High／逾期 48 小時 → `Escalation`；Normal／逾期 12 小時 → `Regular`。
- 完整 Tests：48/48 通過。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- Baseline smoke：通過，包含重跑通知行為 `knownDuplicateNotificationObserved=true`。
- UTF-8、修改邊界與禁止依賴掃描：通過。

終點層級（必要）：程式碼與本機驗證完成；沒有 Commit、Push、部署或文件修改。

剩餘風險（必要）：`dotnet list package --vulnerable --include-transitive` 因沙箱拒絕連線 `api.nuget.org:443`，無法取得即時弱點資料；本次沒有新增套件，僅將既有 EF Core SQLite 套件移至 Infrastructure。

停止理由（必要）：使用者指定完成閘門均已通過，且工作樹停留在未提交候選狀態，交由主流程獨立驗證與保存。

