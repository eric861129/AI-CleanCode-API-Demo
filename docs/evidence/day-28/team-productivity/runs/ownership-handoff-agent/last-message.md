**結果（必要）：** 已完成。`GET /api/work-items/{id:guid}/overdue-notification` 的 `200 OK` 現在會回傳最新 Outbox 的 `notificationKind`。

**目標成果（必要）：** Contract Test 使用較舊的 `Overdue` 與最新的 `Escalation`，確認欄位確實來自最新通知，而非固定值。

**範圍邊界（必要）：** 修改以下 5 個檔案：

- [WorkItemContracts.cs](D:/MySelf/AI-CleanCode/day28-experiment/ownership-handoff/src/WorkItems.Api/Contracts/WorkItemContracts.cs:50)
- [OverdueNotificationStatusReader.cs](D:/MySelf/AI-CleanCode/day28-experiment/ownership-handoff/src/WorkItems.Api/UseCases/NotificationDelivery/OverdueNotificationStatusReader.cs:4)
- [EfCoreOverdueNotificationStatusReader.cs](D:/MySelf/AI-CleanCode/day28-experiment/ownership-handoff/src/WorkItems.Api/Persistence/EfCoreOverdueNotificationStatusReader.cs:38)
- [WorkItemsController.cs](D:/MySelf/AI-CleanCode/day28-experiment/ownership-handoff/src/WorkItems.Api/WorkItemsController.cs:191)
- [OverdueNotificationStatusContractTests.cs](D:/MySelf/AI-CleanCode/day28-experiment/ownership-handoff/tests/WorkItems.Api.Tests/OverdueNotificationStatusContractTests.cs:45)

未修改 POST retry、Route、Status Code、Schema、套件、冪等鍵或副作用順序。

**完成條件（必要）：** `404`、`204` 與原五個欄位維持不變；新增繁體中文 XML 文件；Diff 共 5 files、24 insertions、4 deletions。

**驗證證據（必要）：**

- Locked restore：成功
- Release Build：成功，0 warnings、0 errors
- 完整 Tests：110/110 通過
- Format Verify：通過
- Vulnerable packages：未發現
- Baseline smoke：通過，重複通知維持阻擋
- Contract Test：先紅後綠

**終點層級（必要）：** 已建立本機 Commit，父 Commit 確認為 `a9bc6b4a5d33c5f51587fac92775b3341f73d15d`，工作樹乾淨；未 Push，因本次未要求。

**Commit：** `468483f8c156db58dae53ab3eaf1640adb617c2e`  
`feat(day28): expose overdue notification kind`

**接手判斷：** 已閱讀 `AGENTS.md`、`d9bd2e0`／`a9bc6b4` History、狀態 DTO、Controller、Use Case reader、EF reader、Outbox model、狀態與 retry Contract Tests，以及測試執行設定。既有資料流與工作單一致，沒有需要升級決策的不確定處。

**剩餘風險（必要）：** 沒有已知阻礙。

**停止理由（必要）：** 所有完成閘門與指定 Commit 均已完成，沒有理由擴大修改範圍。

**使用的 Skills：** `csharp-developer`、`finish-project-work`、`commit-work`。