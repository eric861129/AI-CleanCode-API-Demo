結果：功能實作與本機驗證完成，但受 Git metadata 寫入權限阻擋，尚未建立 Commit。

**目標成果：** [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-02/src/WorkItems.Api/OverdueWorkItemProcessor.cs:24) 已實作：

- `High` 且逾期至少 24 小時改走 `SendEscalationAsync`，包含剛好 24 小時。
- 少一 Tick、`Normal` 或其他非 `High` 值仍走一般逾期通知。
- 重跑仍使用相同通知路徑。
- `false`、Exception、Cancellation、統計與通知先於儲存的既有語意不變。

[NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-02/src/WorkItems.Api/Notifications/NotificationGateway.cs:25) 新增 escalation 契約；Demo Gateway 沿用既有決定性成功／失敗規則。

**範圍邊界：** 僅修改四個允許檔案，Diff 為 `225 insertions / 9 deletions`。未新增檔案、套件、Migration、Schema、Route、架構層或外部契約。

**測試新增：** [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-02/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:39) 與 [WorkItemsApiFactory.cs](D:/MySelf/AI-CleanCode/.worktrees/day-12-direct-run-02/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs:96) 新增 5 個測試方法、6 個案例，涵蓋 24 小時邊界、少一 Tick、非 High、重跑與升級失敗統計／持久化。

**完成條件：** 功能與測試成立；單一 Commit 條件未成立。沒有修改任何既有測試期待值，也不需要人工修補程式碼。

**驗證證據：**

- Restore：預設 sandbox cache 因無法連線 NuGet 而失敗；指定既有本機 cache 後 locked restore 通過。
- Build：通過，`0 warnings / 0 errors`。
- Test：停用 sandbox 無權寫入的 Windows EventLog 後通過，`19/19`。
- Format：通過。
- Working-tree `git diff --check`：通過。
- `git diff day-11-clean-classes...HEAD --check`：通過，但 HEAD 尚未前進，因此另以 working-tree check 驗證實際變更。
- Smoke：通過；首次 `Processed=2 / Attempts=2`，重跑 `Processed=0 / Attempts=2`，保留重複通知行為。

**Commit：** 尚無 SHA；目前 `HEAD` 仍是 `fc06aa4f02840c0afb5008043b5f219787db8fb9`，新增 Commit 數量為 `0`。

**終點層級：** 本機程式碼完成並驗證，尚未 staged／committed。

**剩餘風險：** 唯一阻礙是 sandbox 無權建立外部 Git worktree metadata 的 `index.lock`。需在有權限的終端執行：

```powershell
git add -- src/WorkItems.Api/OverdueWorkItemProcessor.cs src/WorkItems.Api/Notifications/NotificationGateway.cs tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs
git diff --cached --check
git commit -m "feat(day-12): implement escalation in one batch"
git diff day-11-clean-classes...HEAD --check
```

**停止理由：** `git add` 回報 `Permission denied`，無法安全建立工作單要求的唯一 Commit。

使用的 Skills：`csharp-developer`、`commit-work`、`finish-project-work`。

