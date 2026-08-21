結果（必要）：已完成本機候選；新增決定性的 `Queued` Provider，支援 `Notification:Provider=Queued`，未設定時維持 `Demo`，且未建立 Commit。

目標成果（必要）：共用契約對兩個 Provider 各驗證一般／升級通知成功、`[notify-fail]` 失敗，以及兩種通知的取消傳播，共 12 個契約案例。[契約測試](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-02/tests/WorkItems.Api.Tests/NotificationGatewayContractTests.cs:11)

範圍邊界（必要）：共修改 5 個允許檔案：

- [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-02/src/WorkItems.Api/Notifications/NotificationGateway.cs:9)：選擇設定、現有 Port、Demo／Queued Adapters。

- [Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-02/src/WorkItems.Api/Program.cs:16)：Provider 註冊與選擇。

- [appsettings.json](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-02/src/WorkItems.Api/appsettings.json:8)：Queued 失敗標記。

- [NotificationGatewayContractTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-02/tests/WorkItems.Api.Tests/NotificationGatewayContractTests.cs:11)：共用契約。

- [NotificationProviderSelectionTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-02/tests/WorkItems.Api.Tests/NotificationProviderSelectionTests.cs:10)：Demo／Queued／未設定解析測試。

完成條件（必要）：全部成立。Consumer 同時需要一般與升級通知，因此保留單一 `INotificationGateway`，沒有為 ISP 形式化拆分；它只暴露 `WorkItem`、`CancellationToken` 與成功布林值，沒有 Queue SDK、Receipt、查詢、重試或撤回能力。`OverdueWorkItemProcessor` 業務流程未修改。

原始碼依賴方向是 `OverdueWorkItemProcessor → INotificationGateway ← DemoNotificationGateway / QueuedNotificationGateway`；`Program → NotificationOptions + 具體 Adapter`。DIP 證據是高階流程只引用 Port、具體實作反向實作 Port，而不是「有使用 DI」本身。

驗證證據（必要）：

- Contract Red：缺少 `QueuedNotificationGateway`／`QueuedNotificationOptions`，得到預期 CS0246。

- Composition Root Red：設定 `Queued` 時，實際仍解析為 `DemoNotificationGateway`。

- Final Tests：46/46 通過。

- Locked restore：通過。

- Release build：0 warnings、0 errors。

- `dotnet format --verify-no-changes`：通過。

- Series smoke：首次處理 2、重跑處理 0、兩次通知皆為 2，既有重複通知行為保留。

- `git diff --check` 與額外行尾檢查：通過。

- NuGet 弱點掃描無法連線 `api.nuget.org:443`，因此沒有取得最新弱點資料；這不是掃描發現弱點。

終點層級（必要）：僅完成隔離 Worktree 的本機程式碼候選；HEAD 仍是 `ccbc136daa59cfcd430d44ebd4cb62b57b4ab72d`，未 Commit、未部署。

剩餘風險（必要）：NuGet 線上弱點資料尚未驗證；主流程若具備網路，應在保存候選前重跑套件弱點掃描。其餘沒有已知阻礙。

停止理由（必要）：工作單指定的 Tests、format、diff、行為契約與 Provider 切換門檻均已通過；依指示停在未提交候選，等待主流程獨立驗證。本次實際使用的 Skills：`workflow-skill-router`、`tdd`、`codebase-design`、`csharp-developer`、`finish-project-work`。

