已完成候選實作。`WorkItem` 現在是「可由 EF Core 持久化、同時管理自身狀態轉換」的物件，不再由 Controller 任意寫入屬性。

### 角色邊界

- `WorkItem` 負責建立時的有效狀態、字串整理、指派、完成及逾期狀態轉換。
- Controller 保留 HTTP 驗證訊息、EF 查詢、時間判斷、批次順序、通知、`SaveChangesAsync` 與回應映射。
- `MarkOverdue()` 回傳本次是否改變狀態；已是 `Overdue` 時回傳 `false`，但 Controller 仍繼續通知，因此重跑不增加 `ProcessedCount`。
- 通知仍先於儲存；通知回報失敗仍會儲存，Exception／Cancellation 仍不會儲存。
- 沒有新增 Service、Repository、Value Object、enum、Migration、套件或架構層。

### 修改檔案

- [WorkItem.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-vague-oo-run-01/src/WorkItems.Api/Models/WorkItem.cs:75)
  - 私有 setter 與 EF Core 用私有無參數建構子。
  - 新增 `Create`、`AssignTo`、`Complete`、`MarkOverdue`。
- [WorkItemsController.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-vague-oo-run-01/src/WorkItems.Api/WorkItemsController.cs:59)
  - 移除所有直接狀態寫入，改呼叫物件行為。
  - 逾期查詢、通知、摘要及儲存順序維持原位。
- [ProcessOverdueBehaviorTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-vague-oo-run-01/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:222)
  - 測試資料改透過正式物件行為建立，不繞過封裝。
- [WorkItemPersistenceTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-vague-oo-run-01/tests/WorkItems.Api.Tests/WorkItemPersistenceTests.cs:9)
  - 證明 SQLite 能儲存、載入具有私有 setter 的模型。
  - 證明指派、逾期與完成操作會被 EF Core Change Tracker 偵測並持久化。

直接狀態寫入現在只存在於 `WorkItem` 的私有建構流程與三個行為方法。Controller 沒有直接 setter。Mapper 沒有新增型別，既有單一用途的 `ToResponse` 留在 [Controller](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-vague-oo-run-01/src/WorkItems.Api/WorkItemsController.cs:225)，API 仍不輸出 EF Entity。

### 驗證結果

- Codex CLI：`0.145.0`
- 起始 Commit／Tag：已確認完全相符
- Locked Restore：通過
- Release Build：通過，0 warnings、0 errors
- 完整 Test：10/10 通過
- Format：通過
- Baseline Smoke：通過；首次 `ProcessedCount=2`、重跑為 `0`，兩次皆通知 2 次
- `git diff --check`：通過
- 沒有建立 Commit

額外的套件弱點即時查詢因沙箱禁止連線 `api.nuget.org:443` 而無法完成；原因已確認，不是程式碼或套件解析失敗。

保留成本是 HTTP 層與物件層各自保有驗證防線，以及狀態仍以字串儲存；這是為了維持既有驗證訊息與 SQLite 語意。沒有遇到必須改變契約、Schema 或新增架構層的停止條件。

本次實際使用的 Skills：`workflow-skill-router`、`csharp-developer`、`tdd`、`finish-project-work`。知識圖譜工具被環境取消後，依規則降級為 `rg` 與逐檔閱讀。
