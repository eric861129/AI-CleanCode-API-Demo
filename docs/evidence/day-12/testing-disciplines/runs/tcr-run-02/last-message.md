結果（必要）：已完成 Day 12 TCR 實驗，建立 3 個獨立 Green Checkpoint，Worktree 乾淨。

目標成果（必要）：High Priority 且逾期至少 24 小時改走 `SendEscalationAsync`；邊界、重跑、失敗統計、狀態儲存與通知順序皆有測試。

範圍邊界（必要）：只修改 4 個允許檔案：

- [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-02/src/WorkItems.Api/Notifications/NotificationGateway.cs:41)
- [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-02/src/WorkItems.Api/OverdueWorkItemProcessor.cs:78)
- [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-02/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:117)
- [WorkItemsApiFactory.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-02/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs:109)

沒有新增檔案、套件、Migration、Schema 或架構層。

完成條件（必要）：

1. `c0ead28774f46be9f07b13e638af2f354ba6f5b4`  
   `feat(day-12): tcr checkpoint 1`
   - 新增 Gateway 升級通知能力。
   - 測試 Gateway 分別記錄一般與升級通知，同時保留完整嘗試順序。
   - Release Build：0 warnings、0 errors。
   - Tests：13/13 通過。

2. `ca89ecc9d69dd65cdaa74edbb68eeb0fd73d2ea4`  
   `feat(day-12): tcr checkpoint 2`
   - 加入最小升級判斷：`Priority == "High"` 且 `DueAtUtc <= UtcNow - 24h`。
   - Release Build：0 warnings、0 errors。
   - Tests：13/13 通過。

3. `7f9fbd508aedb9a22a2c61516472459567ab3e08`  
   `test(day-12): tcr checkpoint 3`
   - 新增升級／一般路由、剛好 24 小時、少一 Tick、Overdue 重跑、升級失敗統計與通知先於儲存測試。
   - Release Build：0 warnings、0 errors。
   - Tests：18/18 通過。

失敗批次：0。沒有測試錯誤、沒有 Revert，也沒有任何檔案被還原或重新切分。

驗證證據（必要）：

- 起點 Commit 與 `day-11-clean-classes^{}`：皆為 `fc06aa4f02840c0afb5008043b5f219787db8fb9`
- Locked restore：通過
- Release build：通過，0 warnings、0 errors
- Tests：18 passed、0 failed、0 skipped
- `dotnet format --verify-no-changes`：通過
- `git diff day-11-clean-classes...HEAD --check`：通過
- Baseline smoke：通過；第一次處理 2 筆、第二次處理 0 筆，兩次皆嘗試通知 2 次，既有重複通知行為保留
- Commit 數量：3
- `git status --short`：乾淨

終點層級（必要）：程式碼、測試、TCR commits 與本機 smoke 驗證完成；未執行 push、部署或外部環境驗證。

剩餘風險（必要）：沒有已知阻礙。既有測試期待值沒有修改，只增加新測試並讓測試 Helper 接受 Priority；不需要人工修補。

停止理由（必要）：工作單要求、三個 Green Checkpoint 與完整驗證皆已完成。

使用的 Skills：`i-have-adhd-zh-tw`、`finish-project-work`、`commit-work`、`csharp-developer`。記憶只用於快速確認專案脈絡，所有完成證據均來自本次 Worktree 實測。

