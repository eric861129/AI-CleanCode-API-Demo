# Day 9 分段清理 Prompt

你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 工作。

## 固定實驗條件

- 模型：Codex GPT-5.6 Sol
- Reasoning effort：high
- 起始 Commit 必須是 `73d29ed2a36b80f1dd436ab2d3f155b5f4ff201f`
- 只允許修改 `src/WorkItems.Api/WorkItemsController.cs`
- 不得新增檔案、套件、Service、Repository、Interface 或其他架構層
- Commit 使用 Conventional Commits，每個 Commit 只能有一個可說明的清理理由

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

## 分段清理規則

1. 先閱讀 Production Code、行為測試與 Repository Instruction，列出最多三個可獨立驗證的清理步驟。本工作單已指定精確檔案與測試，不需要重新索引 Repository，也不要執行 `index_repository`。
2. 一次只執行一個步驟。每一步都先用 `dotnet test .\AiCleanCode.sln --configuration Release -- --filter-class WorkItems.Api.Tests.ProcessOverdueBehaviorTests` 執行聚焦測試，通過後檢查 Diff，再建立一個 Commit。這個專案使用 xUnit v3／Microsoft.Testing.Platform，不得改用 `dotnet test --filter`。
3. 前一步沒有通過或無法用單一理由說明時停止，不要開始下一步。
4. 下一步只會增加跳轉、型別或映射，卻沒有移除混合責任時，明確停止，不要為了湊滿三步繼續整理。
5. 最後執行完整 Build、Test 與 Format Gate。
6. 任一 Gate 失敗時保留錯誤輸出，回到最後一個綠燈 Commit；不要修改測試期待值，也不要把多個理由混進修復 Commit。

完成後回報：

- 原定步驟、實際完成步驟與停止理由。
- 每個 Commit SHA 及其單一清理理由。
- 每一步的聚焦測試結果與最後完整 Gate。
- `git diff --stat`、`git diff --check` 與仍存在的結構成本。
