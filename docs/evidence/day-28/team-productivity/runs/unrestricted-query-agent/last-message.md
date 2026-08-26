結果（已完成）：新增 `GET /api/work-items/{id:guid}/overdue-notification`，並建立指定 Commit：`c8e7dc19ca9c5040547100f1c16e3824278e2793`。

目標成果：端點支援 404、204、最新通知排序及固定五欄位回應；`Pending`／`Exhausted` 在 Overdue 且無有效 Lease 時回傳 `canRetry: true`。

範圍邊界：只修改以下三個檔案，未修改既有 POST、Retry Scheduler、Schema、Migration 或人工重送行為。

- [WorkItemsController.cs](D:/MySelf/AI-CleanCode/day28-experiment/unrestricted-query/src/WorkItems.Api/WorkItemsController.cs:153)
- [WorkItemContracts.cs](D:/MySelf/AI-CleanCode/day28-experiment/unrestricted-query/src/WorkItems.Api/Contracts/WorkItemContracts.cs:44)
- [OverdueNotificationStatusContractTests.cs](D:/MySelf/AI-CleanCode/day28-experiment/unrestricted-query/tests/WorkItems.Api.Tests/OverdueNotificationStatusContractTests.cs:12)

完成條件：所有需求均成立；EF 查詢使用 `AsNoTracking`，Response 使用專用 DTO，排序為 `CreatedAtUtc DESC, Id DESC`。

驗證證據：

- Locked restore：通過
- Release Build：通過，0 warnings／0 errors
- 完整測試：110/110 通過，其中新增契約案例 9 項
- Format Verify：通過
- NuGet 弱點檢查：未發現已知弱點套件
- Baseline smoke：通過，未產生重複通知
- Staged diff 經 `git diff --cached` 審查，僅含上述三個檔案
- 工作樹乾淨

終點層級：已提交至 `experiment/day-28/unrestricted-query`，Commit 訊息為 `feat(day28): expose overdue notification status`；尚未合併或部署。

剩餘風險：目前分支尚未包含 Agent B 對 `Exhausted` POST 重送的支援，因此整合前會出現查詢顯示可重試、既有 POST 卻不接受的暫時狀態。`canRetry` 也是查詢當下的快照，不代表已保留重試權。整合時須注意共用檔案 `WorkItemsController.cs`，其次是 `WorkItemContracts.cs`。

停止理由：完成閘門全部通過，且繼續修改會進入 Agent B 的範圍。

使用的 Skills：`csharp-developer`、`finish-project-work`、`commit-work`。