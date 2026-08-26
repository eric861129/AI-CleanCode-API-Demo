**結果：已完成。** 新增 `PUT /api/work-items/{id:guid}/due-at`，Commit：`d981586 feat(work-items): add due date rescheduling API`。工作樹乾淨，維持原本 detached HEAD。

**目標成果：** API 支援 Open／Overdue 重新排定、Completed 409、時間等號與過去 400、找不到 404；成功回既有七欄位 `WorkItemResponse`，更新 ConcurrencyToken 並保留 CreatedAtUtc。

**範圍邊界：** 修改 [WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-giant-agents-run-02/src/WorkItems.Api/WorkItemsController.cs)、[WorkItem.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-giant-agents-run-02/src/WorkItems.Api/Models/WorkItem.cs)、DTO、API csproj 與[契約測試](D:/MySelf/AI-CleanCode/.worktrees/day-32-giant-agents-run-02/tests/WorkItems.Api.Tests/RescheduleWorkItemDueAtContractTests.cs)。沒有新增架構層、Project、套件、資料表或 Migration；沒有修改通知、Outbox、重試或 Service Level。

**主要設計理由：** 延續既有 Controller＋EF 寫入路徑，狀態轉換放在現有 WorkItem；同步儲存完成後回 200。Completed 判斷優先於時間驗證。OpenAPI XML 文件已啟用並由測試確認實際輸出，不只保留原始碼註解。

**完成條件：** 全部成立。Overdue 會恢復 Open；Open 維持 Open；拒絕路徑資料不變；Outbox 十個可觀察欄位與通知嘗試序列均不變。

**驗證證據：**

- TDD 有效 Red：路由缺失、Completed 錯回 200、非未來時間錯回 200、OpenAPI summary 缺失。
- Mutation Probe：暫改 `<=` 為 `<` 後，等號案例如期失敗；已精準還原。
- Restore：通過。
- Release Build：通過，0 warnings、0 errors。
- Tests：120/120 通過。
- Format：通過。
- Smoke：通過，重複通知成功阻止。
- 工具呼叫未超過 80 次。

**終點層級：** Production Code、Tests 與本機 Git Commit 完成；未要求 Push、部署或 UAT。

**剩餘風險／人工決定：** 沒有已知阻礙；仍需人工決定事項：無。測試證據屬 TestServer／獨立 SQLite，不宣稱部署環境 E2E。

**使用的 Skills：** `csharp-developer`、`tdd`、`finish-project-work`、`commit-work`。

**停止理由：** 完成閘門全部通過，繼續新增抽象或功能只會擴張未授權範圍。