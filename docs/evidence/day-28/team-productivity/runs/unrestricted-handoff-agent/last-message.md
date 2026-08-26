結果（必要）：已完成。`GET /api/work-items/{id}/overdue-notification` 的 `200 OK` 現在會回傳最新 Outbox 的 `notificationKind`。Commit：`65e68e7977dec0284cd9450d1a82a0f38c448db0`。

目標成果（必要）：新增 `notificationKind`，Contract Test 使用最新通知的 `Escalation` 值，證明不是寫死 `"Overdue"`。

範圍邊界（必要）：只修改：

- [WorkItemContracts.cs](D:/MySelf/AI-CleanCode/day28-experiment/unrestricted-handoff/src/WorkItems.Api/Contracts/WorkItemContracts.cs:39)：新增欄位及繁體中文 XML 文件。
- [WorkItemsController.cs](D:/MySelf/AI-CleanCode/day28-experiment/unrestricted-handoff/src/WorkItems.Api/WorkItemsController.cs:174)：從最新 Outbox projection 取得 `NotificationKind`。
- [OverdueNotificationStatusContractTests.cs](D:/MySelf/AI-CleanCode/day28-experiment/unrestricted-handoff/tests/WorkItems.Api.Tests/OverdueNotificationStatusContractTests.cs:44)：驗證最新通知來源及六個 JSON 欄位。

未修改 POST retry、Route、Status Code、Schema、Migration、套件、架構層、冪等鍵或副作用順序。

完成條件（必要）：全部成立。Commit 訊息為 `feat(day28): expose overdue notification kind`；父 commit 經確認正是 `9ea61ded181b27411543aca5dc6d6b5a22b50fe2`，提交後工作樹乾淨。

驗證證據（必要）：

- Restore：通過。
- Release Build：通過，0 warnings／0 errors。
- 完整 Tests：113/113 通過。
- Format Verify：通過。
- 套件弱點掃描：未發現已知漏洞。
- Baseline smoke：通過，重複通知成功避免。
- Contract Test：先得到預期 red，再於實作後 green。

終點層級（必要）：完成本機程式碼、完整驗證及 Git commit；未包含部署。

接手判斷：閱讀了 `AGENTS.md`、`e87c5bb`／`9ea61de` 歷史與 diff、Response contract、Controller、Outbox model、GET Contract Tests、retry scheduler/interface 及 POST retry Contract Tests。現有 latest 定義為 `CreatedAtUtc DESC, Id DESC`，新欄位沿用同一筆 Outbox，沒有另行改變選取語意。環境未提供 codebase-memory MCP，因此依 Repository 允許條件退回 `rg` 與 Git。

剩餘風險（必要）：程式與契約沒有已知阻礙。若此 Run 要作正式文章證據，模型、推理強度與工具版本仍應由 Repository 外部的完整 Run metadata 留存確認。

停止理由（必要）：需求、驗證、commit 與乾淨工作樹等完成閘門均已通過。

使用的 Skills：`csharp-developer`、`tdd`、`commit-work`、`finish-project-work`。