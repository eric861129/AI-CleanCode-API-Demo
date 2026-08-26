結果（必要）：已完成 `PUT /api/work-items/{id:guid}/due-at`，並建立 commit `89dff704b2692940d1bcf8d94fd9348401208891`。工作樹乾淨。

目標成果（必要）：

- 新增 [Reschedule action](D:/MySelf/AI-CleanCode/.worktrees/day-32-giant-agents-run-03/src/WorkItems.Api/WorkItemsController.cs:122) 與 [Request DTO](D:/MySelf/AI-CleanCode/.worktrees/day-32-giant-agents-run-03/src/WorkItems.Api/Contracts/WorkItemContracts.cs:21)。
- Completed 回傳 409；等於或早於現在回傳繁體中文 400 ValidationProblemDetails；不存在回傳 404。
- [WorkItem 狀態轉換](D:/MySelf/AI-CleanCode/.worktrees/day-32-giant-agents-run-03/src/WorkItems.Api/Models/WorkItem.cs:71)負責更新到期時間、恢復／維持 Open 及更新 ConcurrencyToken。
- 保留 CreatedAtUtc 與既有 WorkItemResponse JSON 欄位。
- 成功與拒絕路徑均不建立、傳送或修改通知及 Outbox。

範圍邊界（必要）：僅修改 3 個 Production 檔案及新增 [HTTP 整合測試](D:/MySelf/AI-CleanCode/.worktrees/day-32-giant-agents-run-03/tests/WorkItems.Api.Tests/RescheduleWorkItemDueAtContractTests.cs:11)。未修改 Schema、Migration、套件、Project、通知流程、Service Level 或實驗 Fixture。

完成條件（必要）：需求所列成功、時間邊界、Completed、404、狀態、Token、CreatedAt、Response Contract 與零通知副作用均有測試通過。

驗證證據（必要）：

- TDD Red：缺少 route 時得到 404；時間邊界錯誤得到 200；Completed 錯誤得到 200。
- 聚焦 Green：6/6。
- Locked restore：通過。
- Release Build：0 warning、0 error。
- 完整 Tests：119/119 通過。
- Format verify：通過。
- Smoke：首次處理 2 筆、第二次 0 筆、確認無重複通知。
- 未新增 Mutation 套件；上述 Red 已證明關鍵斷言能偵測行為缺口。

終點層級（必要）：已完成本機程式碼、測試及 Git commit；未 push、部署或執行部署環境 E2E。Commit：`feat(work-items): add due date rescheduling`。

剩餘風險（必要）：沒有已知阻礙。仍需人工決定的事項：無。

停止理由（必要）：所有 Repository Gate、需求驗收與 commit 範圍檢查均已通過，因此停止擴充。

使用的 Skills：`csharp-developer`、`tdd`、`finish-project-work`、`commit-work`。codebase-memory MCP 本次環境未提供，探索時依規則改用唯讀 `rg` 與檔案檢視。