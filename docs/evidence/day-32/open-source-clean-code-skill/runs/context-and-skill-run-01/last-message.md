結果（必要）：已完成重新排定到期時間 API，並建立 commit `ca98a8e`。

目標成果（必要）：新增 `PUT /api/work-items/{id:guid}/due-at`，符合成功、404、409、時間驗證、狀態轉換與零通知副作用需求。

範圍邊界（必要）：只修改 3 個 Production Code 檔與新增 1 個測試檔；未變更 Schema、Migration、套件、Project、Outbox 流程或實驗 Fixture。

完成條件（必要）：所有需求皆已實作並有測試涵蓋。

驗證證據（必要）：Restore、Release Build、119 項完整測試、Format 與 Smoke 全部通過。

終點層級（必要）：程式碼完成並建立本機 Git Commit；未執行分支整合、推送或部署。

剩餘風險（必要）：沒有已知功能阻礙；目前是 detached HEAD，移除 Worktree 前需確保 commit 已整合至目標分支。

停止理由（必要）：完成閘門已通過，指定驗證與 commit 均已完成。

## Applicable References

- `clean-code-ai-collaboration`
- `finish-project-work`
- `commit-work`

## Repository Facts Used

- F1：既有 API 直接使用 Controller、DTO、EF Core Entity 與 `TimeProvider`。
- F2：`WorkItem` 使用應用程式管理的 `ConcurrencyToken`。
- F3：通知與 Outbox 是獨立副作用邊界，不屬本功能授權範圍。

## Assumptions

None — Sources checked: User Prompt、`AGENTS.md`、現有 Controller、Entity、DbContext 與整合測試。

## Unknowns

None — Sources checked: 相同來源及完整測試結果。

## Options Considered

- O1：Controller 映射 HTTP 規則，Entity 封裝重新排定狀態轉換。已採用。
- O2：新增 Use Case／Result enum。單一消費端下會增加不必要的導覽與映射成本。
- O3：Controller 直接修改所有 Entity 欄位。會讓狀態與 Token 規則散落，因此未採用。

## Selected Option and Reason

採用 O1：在 [WorkItemsController.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-01/src/WorkItems.Api/WorkItemsController.cs:150) 處理 404／409／400，在 [WorkItem.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-01/src/WorkItems.Api/Models/WorkItem.cs:72) 統一更新 DueAtUtc、Open 狀態與 ConcurrencyToken，符合 F1–F3 且修改面最小。

## When Other Options Fit Better

若未來有多個入口共用重新排定流程，或需要更複雜的授權、審計與並行結果映射，O2 會更合適。

## Behavior That Must Not Change

既有 HTTP 契約、逾期處理、通知投遞、人工重試、Outbox、Service Level 與 `WorkItemResponse` 欄位均保持不變。

## Expected Diff Boundary

Controller、Request DTO、WorkItem 狀態轉換與對應 Tests。

## Actual Diff Boundary and Deviations

符合預期，無偏差：

- [WorkItemContracts.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-01/src/WorkItems.Api/Contracts/WorkItemContracts.cs:21)
- [WorkItem.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-01/src/WorkItems.Api/Models/WorkItem.cs:72)
- [WorkItemsController.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-01/src/WorkItems.Api/WorkItemsController.cs:150)
- [RescheduleDueAtContractTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-01/tests/WorkItems.Api.Tests/RescheduleDueAtContractTests.cs:15)

## Validation Plan

驗證成功、Open／Overdue 狀態、Completed、時間等於／早於現在、404、回應欄位、CreatedAtUtc、ConcurrencyToken、完整 Outbox 快照及通知零呼叫，再執行 Repository 五項驗證。

## Evidence Produced

- E1：`dotnet restore .\AiCleanCode.sln --locked-mode`，exit 0。
- E2：Release Build，exit 0，0 warnings／0 errors。
- E3：完整 Tests，exit 0，119/119 通過。
- E4：Format verify，exit 0。
- E5：Smoke，exit 0，確認重複通知受到阻止。
- Git staged review：`git diff --cached --check` 與檔案清單檢查通過。
- Commit：`ca98a8e feat(api): add work item due date rescheduling`
- Commit 後工作樹乾淨。

## Stop or Escalation Conditions

未觸發 Repository 停止條件。

## Human Decisions Required

目前功能無需人工決定。後續僅需決定將 detached HEAD 的 `ca98a8e` 整合至哪個目標分支。