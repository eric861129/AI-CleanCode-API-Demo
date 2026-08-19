### 結果（必要）

已完成。`POST /api/work-items/process-overdue` 現在固定回傳非 `null` 的 `failedNotificationWorkItemIds`，只包含 Gateway 回傳 `false` 的 ID，並維持實際通知嘗試順序。

冷讀判斷不需修正：Production 缺少欄位及資料交接的位置判斷正確；本次紅燈測試進一步確認原本實際值是 `null`。

### 目標成果（必要）

實際修改的 symbols：

- [`ProcessOverdueResponse`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/0e110f1e49068ecba9fb64176664d955b23df405/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L43)
  - 新增 `Guid[] FailedNotificationWorkItemIds`。
  - 補上繁體中文 XML 參數文件。
- [`OverdueBatchProcessor.ProcessDueIncompleteWorkItemsAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/0e110f1e49068ecba9fb64176664d955b23df405/src/WorkItems.Api/WorkItemsController.cs#L186)
  - 摘要以空陣列初始化，確保成功批次回傳 `[]`。
- [`ApplyOverdueStatusAndAttemptNotificationAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/0e110f1e49068ecba9fb64176664d955b23df405/src/WorkItems.Api/WorkItemsController.cs#L199)
  - 將本筆 `workItem.Id` 與通知結果一起交給結果型別。
- [`OverdueProcessingResult`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/0e110f1e49068ecba9fb64176664d955b23df405/src/WorkItems.Api/WorkItemsController.cs#L246)
  - 新增 `WorkItemId`。
- [`OverdueProcessingSummary.Record`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/0e110f1e49068ecba9fb64176664d955b23df405/src/WorkItems.Api/WorkItemsController.cs#L229)
  - 只在 `NotificationSucceeded == false` 時追加 ID。
- [`OverdueProcessingSummary.ToResponse`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/0e110f1e49068ecba9fb64176664d955b23df405/src/WorkItems.Api/WorkItemsController.cs#L238)
  - 將失敗 ID 陣列送入公開 Response。

資料流為：

`workItem.Id + Gateway Boolean` → `OverdueProcessingResult` → `Record` 依 `foreach` 順序累積 → `ToResponse` → `ProcessOverdueResponse`。

### 範圍邊界（必要）

只修改：

- `src/WorkItems.Api/Contracts/WorkItemContracts.cs`
- `src/WorkItems.Api/WorkItemsController.cs`

沒有修改測試、Route、Status Code、Schema、套件或架構；沒有新增 Service、Repository、Interface 或其他檔案，也沒有 Commit。

Smoke 產生的 SQLite、WAL、SHM 與 log 已依明確路徑逐一清除。

使用的 Skills：

- `csharp-developer`
- `tdd`
- `finish-project-work`

### 完成條件（必要）

全部成立：

- 失敗 ID 僅來自 Gateway `false`。
- 排列順序等同實際通知嘗試順序。
- 無失敗時回傳空陣列。
- 已是 `Overdue` 的項目仍通知，失敗時仍收集 ID。
- `false` 繼續整批、儲存並回傳 200。
- Exception／取消傳遞與不儲存行為保持。
- Entity 修改、通知、單次儲存的順序保持。
- 其他統計與 JSON 欄位保持。

### 驗證證據（必要）

完整 Gate：

- Locked Restore：通過，所有專案為最新狀態。
- Release Build：通過，`0 warnings / 0 errors`。
- 完整測試：`9/9` 通過，失敗 `0`、略過 `0`。
- Format：通過，沒有格式差異。
- NuGet Vulnerability Audit：通過，未發現已知易受攻擊套件。
- HTTP Smoke：通過。
  - 首次 `processedCount = 2`、通知 `2` 次。
  - 第二次 `processedCount = 0`、仍通知 `2` 次。
- `git diff --check`：通過。
- Diff 範圍：只有兩個授權檔案。

執行次數：

- `dotnet test` 命令共 5 次。
  - 2 次執行 0 項：首次舊 runner 產物衝突；第二次誤用 VSTest 的 `--filter`。
  - 1 次真正紅燈：`1/1` 失敗，實際值為 `null`。
  - 1 次焦點綠燈：`1/1` 通過。
  - 1 次完整 Gate：`9/9` 通過。
- 實際測試案例共執行 11 次。
- 明確的 `dotnet build` Gate 共 1 次；焦點 `dotnet test` 命令另包含其自身建置階段。
- Locked Restore 共 2 次，最終 Gate 的 Restore 通過。

### 終點層級（必要）

已到達本機程式碼實作與完整 Repository 驗證層級。未 Commit、未合併、未部署。

### 剩餘風險（必要）

沒有已知交付阻礙。

查詢本身沒有固定資料庫排序，但新欄位要求的是「實際通知嘗試順序」；目前 ID 在每次 Gateway 回傳後沿同一個 `foreach` 順序追加，因此不依賴資料庫排序穩定性。

### 停止理由（必要）

授權功能、既有行為保護及所有指定 Gate 均已完成，修改範圍也已確認；依完成閘門在此停止，不再追加重構。
