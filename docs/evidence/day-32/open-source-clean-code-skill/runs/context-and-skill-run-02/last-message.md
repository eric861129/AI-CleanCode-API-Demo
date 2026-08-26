### 結果（必要）

已完成 `PUT /api/work-items/{id:guid}/due-at`，並建立 commit `774db2f`（`feat(api): add work item due date rescheduling`）。

### 目標成果（必要）

可透過 `{ "dueAtUtc": "..." }` 重新排定到期時間，支援 Open、Overdue、404、409 與時間驗證行為。

### 範圍邊界（必要）

修改 3 個 Production 檔與新增 1 個測試檔。未變更通知、Outbox、Schema、Migration、套件、Project、Service Level、`AGENTS.md` 或 `.agents/`。

### 完成條件（必要）

所有需求皆已成立：

- Overdue 成功後恢復 Open，Open 維持 Open。
- Completed 回傳 409，資料不變。
- 等於或早於目前時間回傳 400 ValidationProblemDetails。
- 成功更新 `ConcurrencyToken`，保留 `CreatedAtUtc`。
- 回傳既有 `WorkItemResponse` 欄位。
- 不建立、傳送或重新排定通知，也不修改既有 Outbox。

### 驗證證據（必要）

- Restore：成功。
- Release Build：成功，0 warnings、0 errors。
- 完整 Tests：119/119 通過。
- Format：通過，無變更。
- Smoke：成功；首次處理 2 筆、第二次 0 筆、確認沒有重複通知。
- 新功能測試：6/6 通過。

### 終點層級（必要）

已完成本機 Production Code、Tests 與 Git Commit。Repository 目前為 detached HEAD，HEAD 指向 `774db2f21c78902529c7aee8f9b0b525c137c4c7`；未包含推送或部署。

### 剩餘風險（必要）

沒有已知阻礙。

### 停止理由（必要）

完成閘門已通過，且繼續修改會超出本次需求。

### Applicable References

使用的 Skills：

- `clean-code-ai-collaboration`
- `finish-project-work`
- `commit-work`

並使用 Full Path 的 readability、testing/change safety、design boundaries 與 review output references。

### Repository Facts Used

- `F1`：既有 Controller 直接處理相同層級的 Work Item HTTP 操作；新路由位於 [WorkItemsController.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-02/src/WorkItems.Api/WorkItemsController.cs:122)。
- `F2`：狀態轉換與並行權杖更新由 Entity 封裝；重新排定規則位於 [WorkItem.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-02/src/WorkItems.Api/Models/WorkItem.cs:94)。
- `F3`：新增 request DTO，未修改既有 response DTO：[WorkItemContracts.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-02/src/WorkItems.Api/Contracts/WorkItemContracts.cs:21)。
- `F4`：HTTP 與持久化行為由 [RescheduleWorkItemDueAtContractTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-02/tests/WorkItems.Api.Tests/RescheduleWorkItemDueAtContractTests.cs:15) 驗證。

### Assumptions

- `A1`：同時符合多個拒絕條件時，採 404、Completed 409、時間驗證的優先順序；這符合需求列出的實體狀態保護。

### Unknowns

None — Sources checked: `AGENTS.md`、直接相關 Production Code、HTTP contract tests、Entity tests、通知與 Outbox 實作。

### Options Considered

- `O1`：延伸既有 DTO＋Controller＋Entity；成本最低且維持現有邊界，已採用。
- `O2`：全部規則寫在 Controller；會分散狀態與權杖不變條件，未採用。
- `O3`：新增 Use Case／Service；本次只有單一操作，且需求禁止增加架構層，未採用。

### Selected Option and Reason

採用 `O1`，依 `F1–F4` 將時間來源留在既有 Controller 注入邊界，並由 Entity 一次完成狀態、到期時間與並行權杖轉換。

### When Other Options Fit Better

若未來重新排定同時被 Worker、CLI 或其他輸入邊界使用，`O3` 的獨立 Use Case 才可能更合適。

### Behavior That Must Not Change

既有 HTTP 契約、逾期處理、通知傳送、Outbox、Lease、重試、Idempotency Key、Service Level 與資料 Schema。

### Expected Diff Boundary

既有 Contracts、WorkItem Entity、Controller，以及一個新的 HTTP contract 測試檔。

### Actual Diff Boundary and Deviations

與預期一致，無偏差。

### Validation Plan

先取得有效 Red，再完成最小 Green，最後執行 Repository 指定的五項完整驗證。

### Evidence Produced

- `E1`：有效 Red 為 6 個測試中 5 個失敗、1 個既有 404 行為通過。
- `E2`：實作後新測試 6/6 通過。
- `E3`：完整 Release Tests 119/119 通過。
- `E4`：Restore、Build、Format、Smoke 全部 exit code 0。
- `E5`：已用明確檔案清單 stage，並以 `git diff --cached`、`git diff --cached --check` 審查。
- `E6`：commit `774db2f`，worktree 無未提交變更。

### Stop or Escalation Conditions

未遇到 Repository 矛盾，也不需要修改任何未授權的通知、Outbox、Schema、套件或 Project。

### Human Decisions Required

無。