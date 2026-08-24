結果：已完成。新增純粹傳送決策邊界，未建立 Commit，HEAD 仍為 `388f0af06987056516a7fbc9b461c107127b067c`。

目標成果：[NotificationDispatchPolicy.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-run-01/src/WorkItems.Api/Policies/NotificationDispatchPolicy.cs:1) 集中三項既有決策：

- Lease 到期時間：Consumer 為 Dispatcher 的 Atomic Claim。
- 通知路由：Consumer 為 Dispatcher 的 Provider 方法選擇。
- ACK 後狀態動作：Consumer 為 Dispatcher 的 `MarkSentAsync`／`ReleaseLeaseAsync` 分支。

範圍邊界：Infrastructure [NotificationOutboxDispatcher.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-run-01/src/WorkItems.Api/NotificationOutboxDispatcher.cs:34) 仍擁有 EF 查詢、Atomic Claim、資料更新、時間取得與外部 I/O。依賴方向為 `Dispatcher → NotificationDispatchPolicy`；Policy 只依賴輸入值，不依賴 EF Core、Provider、`TimeProvider` 或 Interface。Diff 為新增 2 個檔案、修改 3 個檔案。

完成條件：HTTP／DTO／JSON／Schema 均未修改；交易、Lease 競爭、冪等鍵、lost ACK、At-least-once、取消傳遞及可翻譯查詢條件均由既有測試保留。

驗證證據：

- Locked Restore：通過
- Release Build：通過，0 warnings、0 errors
- 完整 Tests：64/64 通過
- 純決策 Tests：7/7 通過
- Format：通過
- `git diff --check`：通過
- Package audit：未發現易受攻擊套件
- Smoke：通過；首次處理／通知各 2 次，第二次皆 0，確認未重複通知

終點層級：程式碼實作與本機完整驗證完成；依要求未建立 Commit、未部署。

剩餘風險：新增理解成本為一個具體 Policy、兩個決策 Enum、一個 Dispatcher 建構式依賴及 DI 註冊；換得三項決策能透過 [NotificationDispatchPolicyTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-20/policy-separated-run-01/tests/WorkItems.Api.Tests/NotificationDispatchPolicyTests.cs:1) 獨立閱讀與測試。沒有已知阻礙。

停止理由：現存三項純決策均已有實際 Consumer，全部 Gate 已通過。沒有第二個實作需求；繼續新增 Interface、Repository、Domain Model 或 Workflow Framework 只會形成假設性 seam，因此停止擴張。

使用的 Skills：`codebase-design`、`csharp-developer`、`finish-project-work`。