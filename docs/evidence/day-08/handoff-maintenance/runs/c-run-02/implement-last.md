結果：已完成。`failedNotificationWorkItemIds` 現在固定輸出非 `null` 的 Guid 陣列，並保留實際通知嘗試順序；未 Commit。

### 目標成果

資料流如下：

`Gateway bool`
→ `NotificationSucceeded`
→ 回傳 `false` 時收集目前 `workItem.Id`
→ `OverdueProcessingResult.FailedNotificationWorkItemIds`
→ `ProcessOverdueResponse.FailedNotificationWorkItemIds`
→ JSON `failedNotificationWorkItemIds`

空集合會輸出 `[]`。循序 `foreach` 在每次通知完成後立即收集失敗 ID，因此順序與實際嘗試順序一致。

### 範圍邊界

實際修改四個 symbols：

- [`ProcessOverdueResponse`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/4dd148ae927f273b154992f40dadd3a4f81e3376/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L43)
  - 新增 `Guid[] FailedNotificationWorkItemIds`
  - 補上繁體中文 XML 文件
- [`WorkItemsController.ProcessOverdue`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/4dd148ae927f273b154992f40dadd3a4f81e3376/src/WorkItems.Api/WorkItemsController.cs#L151)
  - 將內部結果傳入公開 DTO
- [`ApplyOverdueStatusesAndAttemptNotificationsAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/4dd148ae927f273b154992f40dadd3a4f81e3376/src/WorkItems.Api/WorkItemsController.cs#L181)
  - 只在 Gateway 回傳 `false` 時依序收集 ID
- [`OverdueProcessingResult`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/4dd148ae927f273b154992f40dadd3a4f81e3376/src/WorkItems.Api/WorkItemsController.cs#L233)
  - 將失敗 ID 陣列帶回 API 入口

未修改測試、Gateway、Entity、DbContext、Schema 或其他架構；未新增檔案、套件或抽象層。

### 完成條件

全部成立：

- 回傳欄位存在且不為 `null`
- 只收集 Gateway 回傳 `false` 的 ID
- 保留通知嘗試順序
- 已是 `Overdue` 的項目仍走相同通知及失敗收集路徑
- `false` 仍繼續整批並儲存
- Exception／取消仍中止流程且不執行儲存
- tracked Entity、通知、單次儲存與 HTTP Response 的順序未移動
- 既有 Route、Status Code、統計與其他 JSON 欄位未改變

冷讀判斷不需修正；有效 Red 測試進一步確認原先判斷的 Production／測試契約落差。

### 驗證證據

- Locked Restore：通過
- Release Build：通過，`0 warnings / 0 errors`
- 完整 Test：`9/9` 通過，`0 skipped`
- Format：通過，無格式差異
- NuGet Vulnerability Audit：通過，未發現易受攻擊套件
- HTTP Smoke：通過
  - 第一次：`processedCount = 2`、通知 2 次
  - 第二次：`processedCount = 0`、仍通知 2 次
  - `knownDuplicateNotificationObserved = true`
- `git diff --check`：通過，無輸出
- 差異範圍：只有兩個獲准檔案，沒有未追蹤產物

執行次數：

- `dotnet test` 呼叫 3 次
  - 第一次篩選參數不相容，執行 0 項
  - 修改前有效 Red：9 項，7 通過、2 項預期失敗
  - 修改後正式 Green：9 項全部通過
- 實際執行測試共 18 case-runs
- 明確執行 `dotnet build` 1 次；前兩次未帶 `--no-build` 的 Test 呼叫另包含隱含建置
- Build/Test CLI 呼叫合計 4 次

### 終點層級

已達成本機 Production Code、Release Build、完整自動測試、靜態格式檢查、套件稽核及本機 HTTP Smoke。未 Commit、未部署。

### 剩餘風險

沒有已知阻礙。現有鎖定測試沒有單獨建立「原本已是 `Overdue` 且通知回傳 `false`」的組合案例，但 Production 使用同一個無條件通知與失敗收集路徑；HTTP Smoke 也只覆蓋成功通知，失敗陣列由整合測試覆蓋。

### 停止理由

所有約定 Gate 已通過且修改範圍符合限制，因此停止，不再追加重構。

使用 Skills：`csharp-developer`、`tdd`、`finish-project-work`。