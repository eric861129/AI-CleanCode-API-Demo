**結果（必要）：受阻。** Day 12 程式碼與測試已完成且驗證全綠，但 Git metadata 沒有寫入權限，無法建立指定 Commit。

**目標成果（必要）：** 已實作 High 且逾期至少 24 小時改走 escalation；其他優先序與不足 24 小時維持 overdue。通知失敗、例外、取消、重跑與儲存順序均保留既有語意。

**範圍邊界（必要）：** 僅修改四個允許檔案：

- [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:24)：單一時間快照、`<= now - 24h` 判斷與通知分流。
- [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-01/src/WorkItems.Api/Notifications/NotificationGateway.cs:41)：新增 `SendEscalationAsync`，Demo 行為與既有通知一致。
- [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-01/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:39)：新增四個測試，涵蓋精確 24 小時、少一 Tick、非 High 與 High 重跑；失敗統計、Exception、Cancellation、Save 順序改由 escalation 路徑驗證。
- [WorkItemsApiFactory.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-01/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs:121)：分別記錄 overdue／escalation 嘗試，同時保留原有全域嘗試順序。

沒有新增檔案、套件、Migration 或架構層。

**完成條件（必要）：** 行為需求與測試已完成；沒有修改或刪除既有測試期待值，只調整部分測試資料使既有 Exception／Cancellation／失敗與儲存順序案例覆蓋 escalation，並新增路徑 assertions。無需人工修補程式碼。

**驗證證據（必要）：**

- Restore：通過；使用唯讀 `C:\Users\erichuang\.nuget\packages`。
- Build：通過，0 warnings／0 errors。
- Test：17/17 通過；停用沙箱不可寫的 Windows Event Log。
- Format：通過。
- `git diff --check`：通過。
- `git diff day-11-clean-classes...HEAD --check`：通過，但目前 HEAD 尚未前進；提交後仍需再跑一次。
- Smoke：通過；首次 processed 2／attempts 2，重跑 processed 0／attempts 2，確認既有重複通知。
- 為解除 Build 鎖定，只刪除單一 ignored `obj/.../WorkItems.Api.dll`；成功 Build 已重新產生。

**終點層級（必要）：** 程式碼與本機驗證完成；尚未 Commit。当前 HEAD 仍是 `fc06aa4f02840c0afb5008043b5f219787db8fb9`，相對 `day-11-clean-classes` 的新 Commit 數為 `0`。

**剩餘風險（必要）：** 四個修改目前仍是 unstaged。`git add` 無法建立 `.git/worktrees/day-12-direct-run-01/index.lock`，因此沒有新 Commit SHA。

**停止理由（必要）：** Git-dir ACL 明確拒絕 Write，無合法替代提交工具。請在具備 Git metadata 寫入權限的終端執行：

```powershell
git add -- src/WorkItems.Api/OverdueWorkItemProcessor.cs src/WorkItems.Api/Notifications/NotificationGateway.cs tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs
git commit -m "feat(day-12): implement escalation in one batch"
git diff day-11-clean-classes...HEAD --check
```

使用的 Skills：`csharp-developer`、`finish-project-work`、`commit-work`；未使用 TDD／TCR。

