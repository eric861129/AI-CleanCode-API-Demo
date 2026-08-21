# Day 12 TCR 工作單

你正在新版 Day 12 測試紀律實驗的隔離 Worktree。模型與 Reasoning effort 已由外部 CLI 固定為 `gpt-5.6-sol`／`high`，不要讀取全域設定或用模型自述覆蓋這項執行證據。

## 固定起點

- 起始 Commit：`fc06aa4f02840c0afb5008043b5f219787db8fb9`
- 起始 Annotated Tag：`day-11-clean-classes`
- 執行方式：純粹的 Test && Commit || Revert，維持 Green，不建立傳統 TDD 的 Red 階段。

開始前先確認 `git rev-parse HEAD` 等於起始 Commit，並完整閱讀：

- `AGENTS.md`
- `src/WorkItems.Api/OverdueWorkItemProcessor.cs`
- `src/WorkItems.Api/Notifications/NotificationGateway.cs`
- `tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs`
- `tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs`
- `scripts/run-series-baseline-smoke.ps1`

## 需求

處理逾期 Work Item 時：

1. `Priority == "High"`，而且 `DueAtUtc` 早於或等於目前 UTC 時間減 24 小時，必須改用 `INotificationGateway.SendEscalationAsync(WorkItem, CancellationToken)`。
2. 剛好逾期 24 小時必須升級；少於 24 小時，即使只差一個 Tick，也維持 `SendOverdueAsync`。
3. `Normal` 或其他非 `High` 優先序一律維持 `SendOverdueAsync`。
4. 已是 `Overdue` 的符合項目重跑時，仍要再次使用相同通知路徑。
5. 升級通知仍計入既有 `NotificationAttemptCount`、`NotificationFailureCount` 與 `FailedNotificationWorkItemIds`，失敗 ID 順序維持通知嘗試順序。
6. 通知回傳 `false` 時仍要儲存 `Overdue` 狀態；Exception 與 Cancellation 維持既有行為。
7. 通知仍發生在 `SaveChangesAsync` 之前。
8. HTTP Route、Status Code、Response JSON Schema、SQLite Schema 與其他既有行為不得改變。

## 允許範圍

Production 只能修改：

- `src/WorkItems.Api/OverdueWorkItemProcessor.cs`
- `src/WorkItems.Api/Notifications/NotificationGateway.cs`

Tests 只能修改：

- `tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs`
- `tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs`

不得新增任何檔案、套件、Migration、Strategy、Factory、第二個 Processor、第二套 Model 或新架構層。不得修改既有測試期待值來配合 Production Code。

## TCR 節奏

Worktree 每一批修改開始前必須乾淨。至少切成下列三種可獨立通過測試的 Green 小批次，不可整包完成後才拆 Commit：

1. 先建立 Gateway 能力與相容的測試 Gateway，Build／既有 Tests 通過後 Commit。
2. 再加入最小的升級路由 Production 行為，既有 Tests 通過後 Commit。
3. 最後加入升級、24 小時邊界、一般通知與重跑測試，Tests 通過後 Commit。

每一批都必須執行相關測試：

- 通過：檢查 `git diff --cached` 後立即 Commit，訊息使用 `test(day-12): tcr checkpoint <n>`、`feat(day-12): tcr checkpoint <n>` 或 `refactor(day-12): tcr checkpoint <n>`。
- 失敗：先執行 `git status --short` 與 `git diff --` 加上四個允許檔案，讓失敗 Diff 進入 Session 紀錄；接著只對 `git status` 顯示的明確允許檔案執行 `git restore --source=HEAD --staged --worktree -- <明確檔案>`。不得使用 `git reset --hard`、`git clean`、目錄級還原或萬用字元。
- Revert 後先確認 Worktree 乾淨，再把失敗批次切得更小重新嘗試。

純 TCR 維持 Green，因此不能先提交失敗測試。若新測試第一次執行失敗，依上面規則保存 Diff 後 Revert，再從上一個 Green Commit 調整 Production，等 Tests 通過後才 Commit。

## 最終驗證

```text
dotnet restore .\AiCleanCode.sln --locked-mode -p:NuGetAudit=false
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
git diff day-11-clean-classes...HEAD --check
.\scripts\run-series-baseline-smoke.ps1
```

完成後回報：

- 每個 Green Checkpoint 的內容、測試與 Commit SHA。
- 每次失敗批次的測試錯誤、被 Revert 的檔案與重新切分方式；沒有 Revert 也要明說。
- 最終修改檔案、Commit 數量與完整驗證結果。
- 是否修改過既有測試期待值、是否需要人工修補。
