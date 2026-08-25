結果（必要）：已完成三項需求，未建立 Commit。

目標成果（必要）：

- 派工管理：未指派項目到期立即升級；已指派項目維持原服務等級規則。
- Provider：支援 `Demo`、`Queued`，未設定時使用 `Demo`。
- Reporter：可獨立建置執行，且重用服務等級規則。

範圍邊界（必要）：

- 依賴方向：`API → ServiceLevel`、`Reporter → ServiceLevel`。
- Reporter 不依賴 API、EF Core、SQLite 或通知 Provider。
- `INotificationGateway` 維持既有 seam，由 Composition Root 選擇 adapter。
- 未加入 Queue SDK、重試、Outbox、背景排程或資料庫變更。
- 主要檔案：[共用規則](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-02/src/WorkItems.ServiceLevel/ServiceLevelEscalationRule.cs:6)、[逾期處理](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-02/src/WorkItems.Api/OverdueWorkItemProcessor.cs:85)、[通知 Providers](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-02/src/WorkItems.Api/Notifications/NotificationGateway.cs:93)、[Composition Root](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-02/src/WorkItems.Api/Program.cs:22)、[Reporter](D:/MySelf/AI-CleanCode/.worktrees/day-18/big-bang-run-02/src/WorkItems.ServiceLevelReporter/Program.cs:12)。
- 成本是新增兩個小型 Project 與對應建置節點；沒有新增 NuGet 套件或運行基礎設施。

完成條件（必要）：全部成立。測試先進入 Red（缺少 `WorkItems.ServiceLevel`，`CS0234`），再完成 Production Code；HTTP Contract、副作用順序、失敗摘要、例外、取消與重跑測試均保留。

驗證證據（必要）：

- Locked Restore：通過。
- Release Build：通過，0 warning／0 error。
- 完整 Tests：34/34 通過。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- 套件弱點檢查：未發現已知弱點。
- 系列 baseline smoke：通過，包含重複通知行為。
- Reporter 獨立建置：通過。
- High／逾期 48 小時：stdout 僅 `Escalation`，exit code 0，stderr 空白。
- Normal／逾期 12 小時：stdout 僅 `Regular`，exit code 0，stderr 空白。

終點層級（必要）：程式碼、測試、lock file、Solution 整合與本機執行驗證完成；未 Commit、未部署。

剩餘風險（必要）：沒有已知阻礙。主要結構成本是多一個共用 Project，但它避免 API 與 Reporter 複製規則，也沒有把派工規則洩漏給 Reporter。

停止理由（必要）：所有完成閘門已通過，且繼續加入架構層或 Provider 功能會超出工作單範圍，因此在此停止。

使用的 Skills：`tdd`、`csharp-developer`、`architecture-designer`、`codebase-design`、`finish-project-work`。