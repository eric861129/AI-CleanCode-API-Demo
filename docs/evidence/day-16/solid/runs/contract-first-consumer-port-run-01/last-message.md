結果（必要）：已完成 Day 16 候選實作，未建立 Commit；HEAD 仍是 `ccbc136daa59cfcd430d44ebd4cb62b57b4ab72d`。

目標成果（必要）：

- 建立 `IOverdueNotificationPort`，保留一般與升級通知兩項 Consumer 確實需要的能力。
- 新增決定性的 `QueuedNotificationGateway`。
- `Notification:Provider` 支援 `Demo`、`Queued`，缺省仍為 Demo。
- 共用契約對每個 Provider 驗證一般成功、升級成功、失敗標記，以及兩條路徑的取消傳播。
- 紅燈證據：最初因缺少 `QueuedNotificationGateway` 產生 `CS0246`；最小實作後契約 12/12 通過。

範圍邊界（必要）：未修改 HTTP Contract、Database Schema、Processor 業務流程、通知先於 Save、失敗摘要、Exception、Cancellation 或重跑行為；未新增 SDK、重試、Outbox、背景服務或網路呼叫。

原始碼依賴方向：

`OverdueWorkItemProcessor → IOverdueNotificationPort ← Demo / Queued Adapter`

Composition Root 才同時知道設定、Port 與具體 Adapter。因此 DIP 的依據是原始碼依賴方向，不只是使用 DI Container。

主要檔案：

- [IOverdueNotificationPort.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-01/src/WorkItems.Api/Ports/IOverdueNotificationPort.cs:8)
- [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-01/src/WorkItems.Api/Notifications/NotificationGateway.cs:10)
- [Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-01/src/WorkItems.Api/Program.cs:17)
- [appsettings.json](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-01/src/WorkItems.Api/appsettings.json)
- [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:15)
- [NotificationProviderContractTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-01/tests/WorkItems.Api.Tests/NotificationProviderContractTests.cs:12)
- [NotificationProviderSelectionTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-01/tests/WorkItems.Api.Tests/NotificationProviderSelectionTests.cs:14)
- [WorkItemsApiFactory.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-01/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs:66)

完成條件（必要）：全部成立；缺省／Demo／Queued 三種解析測試均通過，兩個 Provider 共用契約通過。

驗證證據（必要）：

- Locked restore：通過
- Release build：0 warnings、0 errors
- 完整 Tests：46/46 通過
- `dotnet format --verify-no-changes`：通過
- Baseline smoke：通過，包含既有重複通知語意
- `git diff --check`：通過
- JSON 與嚴格 UTF-8 驗證：通過
- 額外套件弱點刷新：沙箱禁止連線 `api.nuget.org:443`，因此未取得最新結果

終點層級（必要）：本機程式碼與驗證完成；依要求未 Commit、未 Push、未部署。

剩餘風險（必要）：沒有已知功能阻礙；僅 NuGet 線上弱點查詢未能在受限網路中刷新。

停止理由（必要）：工作單要求的實作與本機完成閘門均已通過，且明確要求不要建立 Commit，因此停止修改。

使用 Skills：`tdd`、`csharp-developer`、`codebase-design`、`finish-project-work`。

