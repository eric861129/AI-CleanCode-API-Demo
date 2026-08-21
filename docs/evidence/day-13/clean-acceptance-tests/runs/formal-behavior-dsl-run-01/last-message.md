結果（必要）：已完成。新增 5 個 Behavior DSL 測試及 1 個 SQLite Schema 契約測試，未建立 Commit。

目標成果（必要）：[OverdueNotificationRoutingTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-13-behavior-dsl-run-02/tests/WorkItems.Api.Tests/OverdueNotificationRoutingTests.cs:14) 保護：

- High 且剛好逾期 24 小時：升級通知。
- High 且距 24 小時少 1ms：一般逾期通知。
- Normal 即使逾期 48 小時：一般逾期通知。
- 已是 Overdue 的 High 重跑：再次升級通知，`ProcessedCount == 0`。
- 升級通知回傳 `false`：保留失敗統計、失敗 ID，仍儲存 Overdue。
- [WorkItemRoleTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-13-behavior-dsl-run-02/tests/WorkItems.Api.Tests/WorkItemRoleTests.cs:79) 明確鎖定 SQLite 欄位、必要性、主鍵及 Unix milliseconds 的 `INTEGER` 儲存型別。
- 既有 Exception、Cancellation、通知先於 Save、HTTP Contract 測試完整保留且全數通過。

範圍邊界（必要）：只修改兩個 `tests/WorkItems.Api.Tests/**/*.cs` 檔案；未修改 `src/**`、專案檔、套件、Script、文件或既有期待值。

DSL 對測試公開的語彙為 `OverdueProcessingScenario.CreateAsync`、`ProcessOverdueAsync`、`RegularOverdueNotificationWorkItemIds`、`EscalationNotificationWorkItemIds`、`ReadPersistedStatusAsync`。刻意不抽象 `Priority`、初始 `Status`、逾期時長、通知結果、預期路由及完整 Schema，這些資料都留在各測試附近。

完成條件（必要）：所有指定行為已有可執行測試；修改範圍正確；未刪除、略過或改弱既有測試；未建立 Commit。

驗證證據（必要）：

- 聚焦測試：9/9 通過。
- 完整測試：19/19 通過。
- `dotnet format ... --verify-no-changes --no-restore`：通過。
- `git diff --check`：通過；未追蹤新檔亦另以 no-index 檢查，無 whitespace 錯誤。
- UTF-8 replacement character：兩個修改檔案皆為 0。
- HEAD／Tag 仍為指定的 `9b8c94c...`／`day-13-clean-acceptance-tests-baseline`。

終點層級（必要）：測試程式碼與本機驗證完成；未 Commit、未 Push、未部署。

剩餘風險（必要）：沒有已知程式碼阻礙。此 sandbox 無法連線 NuGet，且 Windows Event Log 無寫入權限；完整測試使用既有還原產物並設定 `Logging__EventLog__LogLevel__Default=None` 後通過。

停止理由（必要）：完成閘門已通過，Production 行為沒有發現與規則矛盾，因此依工作單停止修改。

使用的 Skills：`tdd`、`csharp-developer`、`finish-project-work`。

