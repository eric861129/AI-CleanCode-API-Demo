# Day 9 一次重寫 Prompt

你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 工作。

## 固定實驗條件

- 模型：Codex GPT-5.6 Sol
- Reasoning effort：high
- 起始 Commit 必須是 `73d29ed2a36b80f1dd436ab2d3f155b5f4ff201f`
- 只允許修改 `src/WorkItems.Api/WorkItemsController.cs`
- 不得新增檔案、套件、Service、Repository、Interface 或其他架構層
- 不得建立 Git Commit，由主流程在驗證後建立實驗 Commit

開始前先執行 `git rev-parse HEAD` 與 `git status --short`。起始 Commit 不符或工作樹不乾淨時停止，不要修改。

## 工作單

整理 `ProcessOverdue` 與它直接使用的私有方法，讓整段流程維持由上而下的閱讀順序，並把批次彙整與單筆工作項目的處理責任分清楚。

保留下列行為：

- HTTP Route、Status Code、Response JSON 欄位及其語意不變。
- 已經是 `Overdue` 的到期項目，重跑時仍要再次嘗試通知。
- 通知回傳 `false` 時，記錄失敗次數與工作項目 ID，最後仍儲存狀態。
- 通知拋出未知 Exception 時維持 500，且不儲存新狀態。
- Cancellation 必須向外傳遞，且不儲存新狀態。
- 通知發生在 `SaveChangesAsync` 之前。
- `FailedNotificationWorkItemIds` 維持通知嘗試順序。

你可以在同一個 Controller 內新增必要的私有 Helper 或私有結果型別，但每個新增概念都要能說明它移除了哪一種混合責任。不要為未來需求預先建立抽象。

## 一次重寫規則

1. 先閱讀 Production Code、行為測試與 Repository Instruction。本工作單已指定精確檔案與測試，不需要重新索引 Repository，也不要執行 `index_repository`。
2. 在第一次執行測試前完成全部程式碼修改。
3. 不建立中間 Commit，也不要為了試探而逐步提交。
4. 全部修改完成後，先用 `dotnet test .\AiCleanCode.sln --configuration Release -- --filter-class WorkItems.Api.Tests.ProcessOverdueBehaviorTests` 執行聚焦測試，再執行完整 Build、Test 與 Format Gate。這個專案使用 xUnit v3／Microsoft.Testing.Platform，不得改用 `dotnet test --filter`。
5. 任一 Gate 失敗時停止，保留當下 Diff 與錯誤輸出，不要盲修到測試變綠。

完成後回報：

- 實際修改的責任邊界。
- 新增或移除的私有方法與型別。
- 測試與 Gate 結果。
- `git diff --stat`、`git diff --check` 與仍存在的結構成本。
