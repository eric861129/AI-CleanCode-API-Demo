結果（必要）：已完成 Conditional Extension，未建立 Commit；`HEAD` 與起始 Tag 仍指向 `fb22f445f383c7977dfac71f35cc028b0ca53e00`。

目標成果（必要）：未指派的到期項目現在立即使用 Escalation Notification；`null`、空字串、純空白皆涵蓋。已指派 Normal 剛好到期仍使用一般通知。

範圍邊界（必要）：只修改：

- [OverdueWorkItemProcessor.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-15/conditional-extension-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:84)
- [ProcessOverdueBehaviorTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-15/conditional-extension-run-01/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:117)

未修改 Contract、Schema、套件、文件、Script 或 `AGENTS.md`。

完成條件（必要）：

- 派工管理負責人的規則落在 `unassignedWorkItemRequiresEscalation`，使用 `string.IsNullOrWhiteSpace`。
- 服務等級政策負責人的 High 24h／全 Priority 72h 條件保留在相鄰區塊。
- Production 沒有新增類別、Interface 或架構概念；只增加 `assignee` 參數與一個具名 Boolean。
- 未來同 Actor 規則修改各自相鄰條件；不同 Actor 在目前 Conditional Extension 設計下，仍於同方法增加獨立且標示 Actor 的條件與測試。若持續增加不同 Actor，應另開設計工作單重新評估規則抽象。

驗證證據（必要）：

- Production 修改前紅燈：Escalation 預期含工作項目 ID，實際為空。
- 新政策 3/3、已指派邊界 1/1、行為測試類別 18/18 通過。
- locked restore 通過。
- Release build：0 warnings、0 errors。
- 完整測試：24/24 通過。
- `dotnet format --verify-no-changes` 通過。
- `git diff --check` 通過。
- Baseline smoke 使用獨立埠 `52847` 通過；首輪 2 筆、重跑 0 筆狀態轉換／2 次重複通知。
- 額外套件弱點查核因沙箱禁止連線 `api.nuget.org:443`，未取得最新結果。

終點層級（必要）：工作樹內程式碼與本機驗證完成；未 Commit、未建立 Tag、未推送或部署。

剩餘風險（必要）：功能驗證沒有已知阻礙；只有線上 NuGet 弱點資料未能刷新。

停止理由（必要）：工作單完成閘門已通過，繼續增加規則抽象會超出本次 Conditional Extension 邊界。

使用 Skills：`tdd`、`csharp-developer`、`finish-project-work`。

