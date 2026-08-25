結果（必要）：已完成。新增可獨立建置、執行的 Reporter，API 與 Reporter 共用唯一 SLA 政策實作；未建立 Commit。

目標成果（必要）：

- 新增 [WorkItems.ServiceLevel](/D:/MySelf/AI-CleanCode/.worktrees/day-17/principles-first-boundary-run-03/src/WorkItems.ServiceLevel/ServiceLevelEscalationPolicy.cs:6)：承載 `ServiceLevelEscalationPolicy`。
- 新增 [WorkItems.ServiceLevelReporter](/D:/MySelf/AI-CleanCode/.worktrees/day-17/principles-first-boundary-run-03/src/WorkItems.ServiceLevelReporter/Program.cs:4)：接受 Priority、DueAtUtc、CurrentUtc 三個位置參數。
- SLA 政策搬移比對通過：除了 namespace，規則實作完全未改。
- Reporter 成功 stdout 僅會輸出 `Escalation` 或 `Regular`。

範圍邊界（必要）：

Project 清單：

- `WorkItems.Api`：既有 HTTP、EF Core、通知與逾期流程。
- `WorkItems.ServiceLevel`：新增的純 SLA 政策 Class Library。
- `WorkItems.ServiceLevelReporter`：新增的 Console Project。
- `WorkItems.Api.Tests`：既有測試 Project，直接引用 API 與 SLA Project。

實際 ProjectReference 圖：

```text
WorkItems.Api ----------------------> WorkItems.ServiceLevel
WorkItems.ServiceLevelReporter -----> WorkItems.ServiceLevel

WorkItems.Api.Tests ----------------> WorkItems.Api
WorkItems.Api.Tests ----------------> WorkItems.ServiceLevel
```

Reporter 未引用 API、Controller、HTTP Contract、EF Core、SQLite、通知 Provider 或 `AssignmentManagementEscalationPolicy`。未修改 HTTP Contract、Database Schema、scripts 或既有副作用順序。

完成條件（必要）：

- REP：SLA 政策是 API 與 Reporter 共同重用、版本化與發布的唯一型別；Reporter 則是獨立執行／發布單位。
- CCP：SLA 政策只隨 SLA Actor 與門檻規則改變；派工政策仍留在 API，避免混入另一個 Actor。
- CRP：Reporter 只依賴純 SLA 政策，沒有被迫取得 API 基礎設施。
- ADP：引用圖為 DAG，無循環。
- SDP：較易變的 Web／CLI Project 指向較穩定的純政策 Project。
- SAP：共享 Project 公開一個具體、無 I/O 的政策型別；目前沒有替代實作或執行期切換需求，因此沒有新增無 Consumer 的介面。
- High／逾期 48 小時：`Escalation`。
- Normal／逾期 12 小時：`Regular`。

驗證證據（必要）：

- 起始 Commit 與 Tag 解參照：皆為 `5f596a62a9db82a0acaade6509579b449ebfcf61`。
- Locked Restore：首次原始指令通過；最終狀態另以 `--locked-mode -p:NuGetAudit=false` 通過。
- Release Build：4 Projects，0 warnings、0 errors。
- Tests：46/46 通過，0 skipped。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- 系列 baseline smoke：通過，包含重跑重複通知與既有統計語意。
- 唯一 SLA 實作與 Reporter 禁止依賴掃描：通過。

終點層級（必要）：工作樹程式碼、Solution 整合、lock files 與本機驗證完成；未 Commit、Push、部署或修改資料。

剩餘風險（必要）：受 sandbox 網路限制，額外的 NuGet 即時弱點查詢無法連線 `api.nuget.org`，回報 `NU1900`；因此即時 advisory 狀態未驗證。這不影響鎖定套件解析、Build、Tests、Format 與 Smoke 結果。

停止理由（必要）：使用者明列的完成閘門已全部通過，且繼續增加介面、Project 或架構層會超出本次元件原則實驗。實際使用的 Skills：`workflow-skill-router`、`codebase-design`、`csharp-developer`、`finish-project-work`。

