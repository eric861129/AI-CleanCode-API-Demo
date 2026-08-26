結果（必要）：已完成。已從指定起點建立單一 Commit，工作樹乾淨。

目標成果（必要）：POST retry 現在能將最新 `Exhausted` 通知原筆重啟為 `Pending`，保留識別與冪等欄位、重設投遞狀態，且不呼叫 Provider、不新增 Outbox。

範圍邊界（必要）：修改：

- [EfCoreOverdueNotificationRetryScheduler.cs](/D:/MySelf/AI-CleanCode/day28-experiment/unrestricted-recovery/src/WorkItems.Api/Persistence/EfCoreOverdueNotificationRetryScheduler.cs)
- [OverdueNotificationRetryScheduler.cs](/D:/MySelf/AI-CleanCode/day28-experiment/unrestricted-recovery/src/WorkItems.Api/UseCases/NotificationDelivery/OverdueNotificationRetryScheduler.cs)
- [RetryOverdueNotificationContractTests.cs](/D:/MySelf/AI-CleanCode/day28-experiment/unrestricted-recovery/tests/WorkItems.Api.Tests/RetryOverdueNotificationContractTests.cs)

未實作 Agent A 的 GET，未修改 Controller、Program、DbContext、Schema、Migration 或套件。

完成條件（必要）：全部成立；包含同一 Outbox、穩定冪等鍵、AttemptCount 歸零、Lease 清除、重複 202、Sent 409，以及 `CreatedAtUtc DESC, Id DESC`。

驗證證據（必要）：

- Locked restore：通過
- Release build：通過，0 warnings／0 errors
- 完整 tests：104/104 通過
- Format verify：通過
- Vulnerable packages：未偵測到
- Baseline smoke：通過，重複通知成功阻止
- Diff check：僅上述三個檔案，沒有 GET

終點層級（必要）：程式碼、測試、驗證與 Git Commit 已完成。Commit `94aa034fcd38862dd53dc6c17fc23d50f8d31578`，訊息為 `feat(day28): restart exhausted notification delivery`；父 Commit 正是 `f58ab96bf3552ad584061eec70757a84848963b5`。

剩餘風險（必要）：沒有已知阻礙。整合時若 Agent A 也修改 retry use-case 檔或同一測試檔，需人工保留本 Commit 的最新通知排序與 Exhausted 更新條件；Controller／Program 預期無直接衝突。

停止理由（必要）：所有完成閘門均已通過，且工作樹乾淨。

使用的 Skills：`csharp-developer`、`tdd`、`finish-project-work`、`commit-work`。