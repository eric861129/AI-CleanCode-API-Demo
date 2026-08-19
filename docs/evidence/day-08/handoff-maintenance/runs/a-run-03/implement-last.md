結果（必要）：已完成。API 現在固定回傳非 null 的 `failedNotificationWorkItemIds`，且只包含 Gateway 回傳 `false` 的 ID，順序與實際通知嘗試相同。

目標成果（必要）：已新增 response 欄位並保留所有既有副作用、例外、取消、通知與儲存行為。

範圍邊界（必要）：只修改兩個允許檔案，未修改測試、Schema 或架構，未新增檔案、未 Commit。

- [ProcessOverdueResponse](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/4260a4efe89b445ced962b587f1b1c2462cc753d/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L42)：新增 XML 文件與 `Guid[] FailedNotificationWorkItemIds`。
- [ProcessDueIncompleteWorkItemsAsync](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/4260a4efe89b445ced962b587f1b1c2462cc753d/src/WorkItems.Api/WorkItemsController.cs#L186)：依序收集通知結果為 `false` 的 `workItem.Id`。
- [OverdueProcessingSummary.ToResponse](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/4260a4efe89b445ced962b587f1b1c2462cc753d/src/WorkItems.Api/WorkItemsController.cs#L237)：將 ID 陣列傳入公開 DTO。

完成條件（必要）：全部成立。資料流為：

1. `ApplyOverdueStatusAndAttemptNotificationAsync` 維持先改 tracked Entity、再通知。
2. 迴圈取得既有 `OverdueProcessingResult.NotificationSucceeded`。
3. 僅在 `false` 時加入當前 `workItem.Id`；同步逐筆迴圈自然保留嘗試順序。
4. 完成迴圈後呼叫 `ToArray()`；無失敗時得到空陣列，不會是 `null`。
5. `ToResponse` 建立 DTO，Controller 隨後才執行既有單次 `SaveChangesAsync`。
6. 例外或取消仍會在 processor 回傳前中斷，因此不會執行儲存。

冷讀判斷的行為結論不需修正；但最小修改範圍有一點修正：不需要讓 `OverdueProcessingResult` 或 `OverdueProcessingSummary.Record` 攜帶 ID，因為迴圈本身已同時持有 ID 與通知結果。

驗證證據（必要）：

- Locked Restore：通過。
- Release Build：通過，0 warning、0 error。
- 完整測試：9/9 通過，0 skipped。
- Format：`--verify-no-changes` 通過。
- NuGet Vulnerability Audit：未發現 vulnerable package。
- HTTP Smoke：預設 `5199` 最終通過；第一次處理 2 筆／通知 2 次，第二次處理 0 筆／仍通知 2 次。
- `git diff --check`：最終通過。
- 最終工作樹：只有上述兩個 Production 檔案有修改，無 smoke 暫存檔案。

執行次數：

- 明確 `dotnet build`：1 次，通過。
- `dotnet test` 指令：4 次。
  - 1 次使用不相容的 `--filter`，runner 拒絕參數，執行 0 項。
  - Red：6 項中 2 項預期失敗。
  - Green：6/6 通過。
  - 完整 Gate：9/9 通過。
- HTTP Smoke：3 次。
  - 預設 port 首次因另一個 smoke client 同時存取而失敗。
  - 隔離 port `52199` 通過。
  - 預設 port `5199` 重跑通過。

終點層級（必要）：本機 Production code 與 Repository 指定驗證完成；沒有 Commit、合併或部署。

剩餘風險（必要）：沒有已知產品行為阻礙。候選查詢仍無固定排序，但新陣列要求的是「該次實際通知順序」，目前資料流正確保留該順序。固定 smoke port 在共享環境仍可能遇到並行干擾。

停止理由（必要）：需求與全部驗證 Gate 已完成，修改範圍乾淨，因此停止。

使用的 skills：`csharp-developer`、`tdd`、`finish-project-work`、`diagnosing-bugs`。