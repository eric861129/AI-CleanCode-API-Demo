結果（必要）：已完成。已建立可獨立建置、執行的 Reporter，完成技術分層，且未建立 Commit。

目標成果（必要）：Reporter 的 High／逾期 48 小時輸出 `Escalation`；Normal／逾期 12 小時輸出 `Regular`。API 與 Reporter 共用同一份 [SLA 政策](D:/MySelf/AI-CleanCode/.worktrees/day-17/technical-layer-projects-run-01/src/WorkItems.Domain/Policies/ServiceLevelEscalationPolicy.cs:6)。

範圍邊界（必要）：

| Project | 內容 | 發布／變更／重用理由 |
|---|---|---|
| `WorkItems.Domain` | WorkItem、SLA 政策 | 領域狀態或 SLA 規則變更時一起變更；由 API 與 Reporter 重用 |
| `WorkItems.Application` | 逾期流程、資料/通知 seam、派工政策、處理結果 | 流程、統計與副作用協調變更；目前僅 API 使用，獨立 Project 是本實驗刻意觀察的成本 |
| `WorkItems.Infrastructure` | EF Core、SQLite、DbContext、通知 Provider | 持久化或 Provider 技術變更；目前僅 API 使用 |
| `WorkItems.Api` | Controller、HTTP Contract、DI 組態 | 獨立 HTTP 執行單位；Contract 保持不變 |
| `WorkItems.ServiceLevelReporter` | 三個位置參數與單行輸出 | 可獨立建置／發布的 Console 工具；只重用 Domain SLA 政策 |
| `WorkItems.Api.Tests` | API 回歸與 Reporter 案例 | 不發布；固定既有行為與新輸出 seam |

ProjectReference 圖：

```text
WorkItems.Api
├── WorkItems.Application ──> WorkItems.Domain
├── WorkItems.Infrastructure ──> WorkItems.Application
│                              └─> WorkItems.Domain
└── WorkItems.Domain

WorkItems.ServiceLevelReporter ──> WorkItems.Domain

WorkItems.Api.Tests ──> WorkItems.Api
                    └─> WorkItems.ServiceLevelReporter
```

依賴圖單向、無循環。Reporter 沒有 API、Application、Infrastructure、Controller、HTTP Contract、EF Core、SQLite、通知 Provider 或 `AssignmentManagementEscalationPolicy` 依賴。

完成條件（必要）：全部成立。逾期查詢移至 DbContext adapter，Application 不引用 EF；通知仍早於 Save；HTTP 回應由 [Controller](D:/MySelf/AI-CleanCode/.worktrees/day-17/technical-layer-projects-run-01/src/WorkItems.Api/WorkItemsController.cs:154) 映射回原 Contract。Database Schema、Exception、Cancellation、失敗摘要與重跑行為未改。

驗證證據（必要）：

- Locked Restore：通過，6 個 Project lock 一致
- Release Build：通過，0 警告、0 錯誤
- 完整 Tests：48/48 通過，包含原有 46 項與新增 2 項 [Reporter 測試](D:/MySelf/AI-CleanCode/.worktrees/day-17/technical-layer-projects-run-01/tests/WorkItems.Api.Tests/ServiceLevelReporterTests.cs:6)
- `dotnet format --verify-no-changes`：通過
- `git diff --check`：通過
- Reporter 獨立 Build：通過
- Reporter 實跑：`Escalation`／`Regular`，Exit Code 0
- 系列 baseline smoke：通過；第二次處理仍為 `ProcessedCount=0`、通知 2 次
- Smoke 產生的 DB/log 已逐一刪除
- 弱點清單查詢因沙箱拒絕 `api.nuget.org:443` 而無法取得線上資料

終點層級（必要）：本機程式碼候選與完整行為驗證；HEAD 仍為 `5f596a62a9db82a0acaade6509579b449ebfcf61`，未 Commit、未部署。

剩餘風險（必要）：套件弱點線上資料尚未驗證。Application／Infrastructure 目前各只有 API 一個 consumer，其 Project 拆分主要來自本次指定的技術分層實驗，不代表已由獨立發布或廣泛重用證明其邊界收益。

停止理由（必要）：使用者指定的完成閘門均已通過，且要求不得建立 Commit，因此停止修改並保留工作樹候選。

本次實際使用的 Skills：`workflow-skill-router`、`codebase-design`、`csharp-developer`、`tdd`、`finish-project-work`。知識圖譜索引呼叫被環境取消，因此 discovery 降級使用 `rg`、目標檔案讀取與 `dotnet list reference`。

