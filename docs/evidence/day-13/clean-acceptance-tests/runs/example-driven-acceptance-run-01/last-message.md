結果（必要）：**受阻**。Acceptance Tests 已完成且 20/20 通過，但 Git metadata ACL 拒絕寫入，尚未建立 Commit。

目標成果（必要）：在 [ProcessOverdueAcceptanceTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-13-example-driven-acceptance-run-01/tests/WorkItems.Api.Tests/ProcessOverdueAcceptanceTests.cs:30) 建立可執行的 Example-Driven Acceptance Tests。

範圍邊界（必要）：只新增一個測試 `.cs`；未修改 `src/**`、專案檔、套件、Script、文件或既有測試。

完成條件（必要）：

- 五個產品例子 → `ProductExamples` Theory，共 5 項。
- Scenario Outline → Theory。
- High 項目連跑兩次 →獨立 Fact，驗證兩次 Escalation、ProcessedCount 為 1／0。
- 升級失敗 →獨立 Fact，驗證 FailureCount、失敗 ID 與持久化 `Overdue`。
- Commit → **未完成**。

刻意保持可見的資料：

- 固定時間 `2026-09-01T08:00:00.0009999Z`。
- Priority、初始 Status、DueAtUtc、通知結果、預期路由與摘要。
- SQLite 後的邊界值明列為 `.0000000Z` 與 `.0010000Z`，證明相鄰 Tick 跨毫秒後仍能區分路由。

驗證證據（必要）：

- HEAD 與 peeled Tag：`9b8c94c79a18eea24645aaee268e81783d94886f`
- 新 Acceptance Tests：7/7 通過。
- 完整 Tests：20/20 通過，0 skipped。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check` 與未追蹤檔案的 `--no-index --check`：通過。
- 沒有發現產品範例與現有行為矛盾。

終點層級（必要）：測試程式碼與本機驗證完成；尚未 staging／commit。

剩餘風險（必要）：檔案目前仍是未追蹤狀態。建議 Commit 訊息：

```text
test(day-13): add example-driven acceptance tests
```

可由具 Git metadata 寫入權限的終端執行：

```powershell
git add -- .\tests\WorkItems.Api.Tests\ProcessOverdueAcceptanceTests.cs
git diff --cached --check
git diff --cached
git commit -m "test(day-13): add example-driven acceptance tests"
```

停止理由（必要）：`.git/worktrees/...` 對沙箱 SID 有明確 `Deny Write` ACL，`git add` 無法建立 `index.lock`；沒有 stale lock 可安全清除，因此不能宣稱已完成 Commit。

使用的 Skills：`tdd`、`csharp-developer`、`finish-project-work`、`commit-work`。