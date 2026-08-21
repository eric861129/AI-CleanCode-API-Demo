# Day 12 TDD 工作單

你正在新版 Day 12 測試紀律實驗的隔離 Worktree。模型與 Reasoning effort 已由外部 CLI 固定為 `gpt-5.6-sol`／`high`，不要讀取全域設定或用模型自述覆蓋這項執行證據。

## 固定起點

- 起始 Commit：`fc06aa4f02840c0afb5008043b5f219787db8fb9`
- 起始 Annotated Tag：`day-11-clean-classes`
- 執行方式：Test-Driven Development，先 Red、再 Green，最後才進入 Review／Refactor。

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

## TDD 節奏

### Red

1. Production Code 完全不能先改。
2. 先在允許的兩個 Test 檔案加入一個行為測試與最少測試 Gateway 能力。測試必須同時辨認：剛好 24 小時的 `High` 走升級通知、少於 24 小時與非 `High` 維持一般逾期通知。
3. 只執行這個新測試，確認它因為 Production 尚未路由升級通知而失敗。
4. 保留失敗測試名稱、錯誤訊息與測試輸出。Red 階段不能 Commit，也不能改弱 Assertion。

### Green

1. Red 確認後，才允許修改兩個 Production 檔案。
2. 只寫足以通過新測試的實作，接著執行新測試與完整測試。
3. 全部通過後建立 Commit：`feat(day-12): route delayed high priority notifications`。

### Review／Refactor

1. Green Commit 後才檢查命名、重複與可讀性。
2. 沒有具體整理理由就停止，不建立空的 Refactor Commit。
3. 若確實整理，只能在允許檔案內進行，測試通過後另建 `refactor(day-12): clarify escalation routing`。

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

- Red 測試名稱、預期失敗原因與實際錯誤。
- Red 之後才修改 Production 的證據。
- Green／Refactor Commit SHA 與 Commit 數量。
- 修改檔案、完整驗證結果與停止理由。
- 是否修改過既有測試期待值、是否需要人工修補。
