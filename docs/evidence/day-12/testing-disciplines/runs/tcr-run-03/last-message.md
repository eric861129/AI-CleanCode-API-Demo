**結果（必要）：受阻。** 已完成 2 個 Green Checkpoint，Worktree 目前乾淨；Checkpoint 3 因時間精度契約矛盾而停止。

**目標成果（必要）：** High 且逾期至少 24 小時改走升級通知，同時保留既有統計、副作用順序與外部契約。

**範圍邊界（必要）：**

- 已修改：
  - [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-03/src/WorkItems.Api/Notifications/NotificationGateway.cs)
  - [WorkItemsApiFactory.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-03/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs)
  - [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-03/src/WorkItems.Api/OverdueWorkItemProcessor.cs)
- 未留下 [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-03/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs) 變更。
- 沒有新增檔案、套件、Migration、Schema 或架構層。

**完成條件（必要）：**

- Checkpoint 1：完成。
  - 新增 `SendEscalationAsync`
  - Demo／Recording Gateway 相容
  - Release Build：0 warning、0 error
  - Tests：13/13 通過
  - Commit：`2ea9535581022b2bd3c22e533e9e318b17e5a725`
  - 訊息：`feat(day-12): tcr checkpoint 1`
- Checkpoint 2：完成。
  - 單次擷取 `currentUtc`
  - `Priority == "High"` 且 `DueAtUtc <= currentUtc - 24h` 走升級
  - Tests：13/13 通過
  - Commit：`b9159afb8ea6b2dde300c351e8a9665201e24311`
  - 訊息：`feat(day-12): tcr checkpoint 2`
- Checkpoint 3：未完成，尚未提交。
- Commit 數量：2。

**驗證證據（必要）：**

發生兩次 Revert：

1. 首次 Tick 測試使用不受 xUnit v3 支援的 `--filter`，執行 0 項、exit code 5。保存四個允許檔案 diff 後，只還原測試檔；重切為不修改 helper 的更小批次。
2. HTTP／SQLite 的「少 1 Tick」測試實際結果為 14 項中 13 通過、1 失敗：
   - 預期一般通知包含該 ID
   - 實際一般通知為空，項目走了升級通知
   - 保存 diff 後只還原測試檔
   - Revert 後重新 Build/Test：13/13 通過
   - Worktree 乾淨

尚未執行完整 final restore/build/format/diff-check/smoke，因停止條件已成立。

**終點層級（必要）：** 僅到本機程式碼的兩個 Green Commit；未完成最終測試批次、最終驗證或後續交付。

**剩餘風險（必要）：** [WorkItemsDbContext.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-tcr-run-03/src/WorkItems.Api/Data/WorkItemsDbContext.cs:27) 使用 `ToUnixTimeMilliseconds()`。剛好 24 小時與少 1 Tick 會儲存成相同 INTEGER，從 SQLite 讀回後無法辨識。允許修改的兩個 Production 檔案無法復原已丟失的精度。

**停止理由（必要）：** 「少 1 Tick」與「SQLite Schema／millisecond 儲存不得改變」互相衝突。建議將持久化驗收邊界改成「少 1 millisecond」後完成 Checkpoint 3；另一選項是擴大範圍，重新設計時間儲存與既有資料相容性。只寫一個保留 tracked entity 的 Processor 測試雖可通過，但不能證明真實 HTTP／SQLite 行為，因此不建議。

沒有修改既有測試期待值，也沒有人工修補；目前需要你決定採用 millisecond 邊界，或擴大持久化精度範圍。

本次使用的 Skills：`tdd`、`csharp-developer`、`commit-work`、`finish-project-work`。

