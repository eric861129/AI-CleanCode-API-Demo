# Day 12 直接完成工作單

你正在新版 Day 12 測試紀律實驗的隔離 Worktree。模型與 Reasoning effort 已由外部 CLI 固定為 `gpt-5.6-sol`／`high`，不要讀取全域設定或用模型自述覆蓋這項執行證據。

## 固定起點

- 起始 Commit：`fc06aa4f02840c0afb5008043b5f219787db8fb9`
- 起始 Annotated Tag：`day-11-clean-classes`
- 執行方式：直接完成，不使用 TDD 或 TCR 節奏。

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

不得新增檔案、套件、Migration、Strategy、Factory、第二個 Processor、第二套 Model 或新架構層。不得修改既有測試期待值來配合 Production Code。

## 直接完成節奏

1. 可以先閱讀與規劃，再一次完成 Production Code 與 Tests。
2. 不建立刻意的 Red 階段，不使用 Red-Green-Refactor，也不使用 TCR。
3. 不建立中途 Commit；所有實作與測試完成後才執行完整驗證。
4. 驗證全部通過後，只建立一個 Commit：`feat(day-12): implement escalation in one batch`。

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

- 修改檔案與行為決策。
- 測試新增內容。
- Commit SHA 與 Commit 數量。
- 完整驗證結果。
- 是否修改過既有測試期待值、是否需要人工修補。
