結果（必要）：已完成 Day 18 Big-bang 設計與實作，未建立 Commit。

目標成果（必要）：三項需求均已交付。

```mermaid
flowchart LR
    ApiActor["API Consumer"] --> Api["WorkItems.Api"]
    ReporterActor["Reporter CLI Consumer"] --> Reporter["ServiceLevelReporter"]

    Api --> Assignment["派工未指派規則"]
    Api --> Policy["WorkItems.ServiceLevel"]
    Reporter --> Policy

    Api --> Gateway["INotificationGateway"]
    Gateway --> Demo["Demo Adapter"]
    Gateway --> Queued["Queued Adapter"]
    Api --> SQLite["EF Core / SQLite"]
```

- 服務等級規則集中於 [ServiceLevelEscalationPolicy.cs](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-03/src/WorkItems.ServiceLevel/ServiceLevelEscalationPolicy.cs:6)。
- 派工未指派規則保留在 [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-03/src/WorkItems.Api/OverdueWorkItemProcessor.cs:95)，Reporter 不會繼承此規則。
- Composition Root 透過 `Notification:Provider` 選擇 Demo／Queued，未設定時使用 Demo。
- Reporter 只參考 `WorkItems.ServiceLevel`，沒有 API、EF Core、SQLite 或 NuGet 依賴。

範圍邊界（必要）：共修改／新增 22 個檔案。

- API：通知介面、Queued Adapter、Composition Root、逾期處理器、設定、ProjectReference 與 lock file。
- 共享規則：[WorkItems.ServiceLevel.csproj](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-03/src/WorkItems.ServiceLevel/WorkItems.ServiceLevel.csproj)。
- Reporter：[ReporterApplication.cs](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-03/src/WorkItems.ServiceLevelReporter/ReporterApplication.cs:9) 與獨立 Console Project。
- 測試：[ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-03/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs)、[NotificationProviderTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-03/tests/WorkItems.Api.Tests/NotificationProviderTests.cs)、[ServiceLevelPolicyTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-03/tests/WorkItems.Api.Tests/ServiceLevelPolicyTests.cs)、[ServiceLevelReporterTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-03/tests/WorkItems.Api.Tests/ServiceLevelReporterTests.cs)。
- Solution：[AiCleanCode.sln](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-03/AiCleanCode.sln)。
- 未修改 HTTP Contract、Database Schema、`AGENTS.md`、`docs/**` 或 `scripts/**`；未加入 Queue SDK、重試、Outbox、背景工作或並行控制。

完成條件（必要）：全部成立。

- `null`、空字串及空白 Assignee 到期立即升級。
- 已指派 Normal 剛好到期仍使用 Regular。
- High/24h 與全 Priority/72h 規則保留。
- Demo／Queued 的 Regular、Escalation、失敗標記及取消語意均固定。
- Reporter 兩個指定案例與 stdout 契約通過。
- 通知先於 Save、失敗摘要、Exception、Cancellation 與重跑行為保持。

驗證證據（必要）：

- Locked Restore：通過。
- Release Build：通過，0 warning／0 error。
- 完整 Tests：35/35 通過。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- Reporter High／48h：stdout 僅 `Escalation`。
- Reporter Normal／12h：stdout 僅 `Regular`。
- 套件弱點檢查：沒有已知易受攻擊套件。
- Baseline smoke：通過；第二次 `ProcessedCount=0`、通知嘗試仍為 2。
- Unicode replacement character 檢查：未發現亂碼。

終點層級（必要）：程式碼、測試與本機正式驗證完成；未 Commit、未部署。

剩餘風險（必要）：沒有已知阻礙。Queued 刻意是決定性本機 Adapter，不代表真實 Queue，符合本次限制。成本是增加兩個 Project 與對應 lock files；執行期只增加一次純規則呼叫與 DI Provider 選擇，沒有額外 I/O。

停止理由（必要）：完成閘門全部通過，且繼續加入架構層、真實 Queue 或其他能力都會超出工作單範圍，因此停止修改。

使用的 Skills：`finish-project-work`、`architecture-designer`、`codebase-design`、`csharp-developer`、`tdd`。