結果（必要）：已完成 exhausted 通知人工重送，並建立指定 Commit。

目標成果（必要）：最新通知為 `Exhausted` 時，原 Outbox 會轉為 `Pending`、嘗試次數歸零、清除 Lease，保留識別碼、冪等鍵與建立時間；重複 POST 仍回傳 202。

範圍邊界（必要）：僅修改：

- [OverdueNotificationRetryScheduler.cs](D:/MySelf/AI-CleanCode/day28-experiment/ownership-recovery/src/WorkItems.Api/UseCases/NotificationDelivery/OverdueNotificationRetryScheduler.cs)
- [EfCoreOverdueNotificationRetryScheduler.cs](D:/MySelf/AI-CleanCode/day28-experiment/ownership-recovery/src/WorkItems.Api/Persistence/EfCoreOverdueNotificationRetryScheduler.cs)
- [RetryOverdueNotificationContractTests.cs](D:/MySelf/AI-CleanCode/day28-experiment/ownership-recovery/tests/WorkItems.Api.Tests/RetryOverdueNotificationContractTests.cs)

完成條件（必要）：404、409、202 Contract、Provider 呼叫順序、穩定冪等鍵均保留；最新通知使用 `CreatedAtUtc DESC, Id DESC`，`Sent` 不會重啟，且不新增第二筆 Outbox。

驗證證據（必要）：

- Locked restore：成功
- Release Build：成功，0 warnings、0 errors
- 完整 Tests：103/103 通過
- Format Verify：通過
- 套件弱點檢查：未發現已知弱點套件
- Series baseline smoke：通過
- `git diff --check`：通過
- 工作樹：乾淨

終點層級（必要）：程式碼、測試與本機 Commit 已完成；未進行 Push、合併或部署。

Commit：

`7bcdda0829f6c26a2b40185314cc790cb40515fc`  
`feat(day28): restart exhausted notification delivery`

剩餘風險（必要）：沒有已知功能阻礙。環境未提供 codebase-memory MCP，因此程式探索依規約改用 `rg` 與精準檔案讀取。

停止理由（必要）：所有完成閘門通過，且沒有越界修改。

HANDOFF_REQUEST：無。

整合注意事項：Commit 的 Parent 正是指定起點 `f58ab96bf3552ad584061eec70757a84848963b5`；可直接與平行的通知狀態查詢 Commit 整合。

使用 Skills：`csharp-developer`、`tdd`、`commit-work`、`finish-project-work`。