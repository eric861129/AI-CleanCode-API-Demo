結果（必要）：已完成 Day 12 TCR 工作單，共 3 個 Green Checkpoint Commit，Worktree 乾淨。

### Green Checkpoints

1. `574392c052a2966dc3fb7e97ab4af0e8c1eaf5bb`  
   `feat(day-12): tcr checkpoint 1`
   - 新增 `SendEscalationAsync`。
   - Demo 與 Recording Gateway 保持相容並記錄通知路徑。
   - Release Build：成功，0 警告、0 錯誤。
   - Tests：13/13 通過。

2. `adb7482c9dad80a68703aae47e00a4e0f1287bcd`  
   `feat(day-12): tcr checkpoint 2`
   - 固定單次執行的 `currentUtc`。
   - `High && DueAtUtc <= currentUtc - 24h` 改走升級通知。
   - Release Build：成功。
   - Tests：13/13 通過。

3. `34e90cb9fae43672efed9d0c6d6d15e8fff95185`  
   `test(day-12): tcr checkpoint 3`
   - 驗證剛好 24 小時、超過 24 小時及少 1 Tick。
   - 驗證所有非 `High` 優先序維持一般通知。
   - 驗證已是 `Overdue` 的項目重跑仍再次升級。
   - 驗證升級失敗統計、失敗 ID 順序、狀態儲存及通知早於儲存。
   - Release Build：成功。
   - Tests：17/17 通過。

目標成果（必要）：符合條件的高優先序逾期項目使用升級通知，其餘項目保持既有通知、統計、狀態與副作用順序。

範圍邊界（必要）：只修改四個允許檔案：

- [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-01/src/WorkItems.Api/Notifications/NotificationGateway.cs:41)
- [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:96)
- [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-01/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:86)
- [WorkItemsApiFactory.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-01/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs:121)

沒有新增檔案、套件、Migration、Schema 或架構層。

完成條件（必要）：需求 1–8 均已由 Production Diff、既有 Characterization Tests、新增行為測試及 smoke 驗證涵蓋。

驗證證據（必要）：

- Restore：通過。
- Release Build：通過，0 警告、0 錯誤。
- Tests：17/17 通過。
- `dotnet format --verify-no-changes`：通過。
- `git diff day-11-clean-classes...HEAD --check`：通過。
- Baseline smoke：通過；第一次處理 2 筆／通知 2 次，第二次處理 0 筆／通知仍為 2 次。
- Worktree：乾淨。
- Commit 數量：3。

失敗批次：沒有。三個 Checkpoint 都第一次達到 Green，沒有執行 Revert，也沒有重新切分失敗批次。

既有測試期待值：沒有修改。只新增測試，並讓既有測試建立 Helper 接受可選 `priority`；Diff 稽核沒有刪除既有 `Assert`。

終點層級（必要）：完成本機程式碼、測試與三個 TCR Commit；未執行 push、PR 或部署。

剩餘風險（必要）：沒有已知阻礙；Exception 與 Cancellation 的既有測試仍全數通過。

停止理由（必要）：工作單範圍與全部完成閘門已通過，無需人工修補。

使用的 Skills：`i-have-adhd-zh-tw`、`tdd`、`csharp-developer`、`commit-work`、`finish-project-work`。`tdd` 依工作單要求採用純 TCR Green 流程。Memory 僅用於沿用 AI-CleanCode 系列的可稽核證據脈絡；所有結果均以目前 Worktree 現場驗證。

