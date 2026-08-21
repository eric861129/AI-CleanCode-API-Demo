**結果（必要）：受阻。** 功能與測試已完成，但沙箱無權寫入中央 `.git/worktrees/.../index`，因此未建立 Commit。

**目標成果（必要）：** 已實作 High Priority 逾期滿 24 小時改走升級通知，並保留原有統計、儲存順序及錯誤行為。

**範圍邊界（必要）：** 僅修改四個允許檔案：

- [OverdueWorkItemProcessor.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-03/src/WorkItems.Api/OverdueWorkItemProcessor.cs:21)：固定一次 UTC 時間；`Priority == "High"` 且 `DueAtUtc <= currentUtc - 24h` 時呼叫升級通知。
- [NotificationGateway.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-03/src/WorkItems.Api/Notifications/NotificationGateway.cs:25)：加入 `SendEscalationAsync`；Demo Gateway 延用既有成功／失敗判定。
- [ProcessOverdueBehaviorTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-03/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:117)：新增三項測試，涵蓋 24 小時／一 Tick 邊界、Overdue 重跑及升級通知失敗統計與持久化；既有 Exception、Cancellation、Save 前通知測試亦驗證升級路徑。
- [WorkItemsApiFactory.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-03/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs:99)：分別記錄一般與升級通知，仍共用同一可控制 handler。

**完成條件（必要）：** 程式與測試條件均成立；HTTP／JSON／SQLite Schema 未修改。沒有修改既有測試期待值，只調整部分測試資料以覆蓋升級路徑並新增斷言。

**驗證證據（必要）：**

- Restore：成功；首次受 NuGet 網路限制，改指向既有本機套件快取後通過。
- Release Build：成功，0 warning、0 error。
- Tests：16/16 通過。Windows EventLog 因沙箱權限需在驗證程序停用。
- Format verify：通過。
- `git diff --check`：通過。
- Smoke：通過；第一次／第二次通知嘗試皆為 2，既有重複通知行為保持。
- `day-11-clean-classes...HEAD --check`：因 Commit 未建立，尚不能作為本次變更的有效驗證。

**終點層級（必要）：** 程式碼完成且本機驗證通過；Commit 未完成。HEAD 仍是 `fc06aa4f02840c0afb5008043b5f219787db8fb9`，本次 Commit SHA 不存在，Commit 數量為 `0`。

**剩餘風險（必要）：** 程式碼不需要人工修補；需要在具有中央 Git metadata 寫入權限的環境執行 stage、檢閱及：

```powershell
git commit -m "feat(day-12): implement escalation in one batch"
git diff day-11-clean-classes...HEAD --check
```

應完成的 Commit 數量為 1。

**停止理由（必要）：** `git add` 無法建立中央 Worktree 的 `index.lock`，回報 `Permission denied`；依「驗證全過才建立唯一 Commit」規則，未偽造 Commit 或繞過檔案權限。

使用的 Skills：`csharp-developer`、`finish-project-work`、`commit-work`。

