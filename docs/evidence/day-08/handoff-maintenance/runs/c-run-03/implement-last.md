結果（必要）：已完成。`failedNotificationWorkItemIds` 現在固定回傳非 `null` 的 `Guid[]`，並依 Gateway 實際嘗試順序收集回傳 `false` 的項目。

目標成果（必要）：新增 Response 欄位，同時保留既有通知、例外、取消、儲存順序及統計語意。

範圍邊界（必要）：只修改兩個允許檔案，未修改測試、Schema 或架構，未新增檔案，未 Commit，也未讀取 Git 歷史。

- [WorkItemContracts.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/4ca7643828e5cfb484fdfb1be25e0f8a716d6ea5/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L42)
  - `ProcessOverdueResponse`
  - 新增 `Guid[] FailedNotificationWorkItemIds`
  - 補上繁體中文 XML 文件。

- [WorkItemsController.cs](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/4ca7643828e5cfb484fdfb1be25e0f8a716d6ea5/src/WorkItems.Api/WorkItemsController.cs#L181)
  - `ApplyOverdueStatusesAndAttemptNotificationsAsync`
  - `OverdueProcessingResult`
  - `ProcessOverdue`

資料流為：Gateway 正常回傳 `false` → 在同一 `foreach` 立即記錄目前 `workItem.Id` → `OverdueProcessingResult` 攜帶陣列 → `ProcessOverdueResponse` 輸出。空集合會經 `ToArray()` 形成空陣列。Gateway 拋出例外時不會走到收集或 `SaveChangesAsync`，既有順序未改變。

完成條件（必要）：全部成立。冷讀判斷不需修正；實際修改正是先前判斷的四個 symbols，Gateway、DbContext、Entity 與單筆通知方法均不需變更。

驗證證據（必要）：

| Gate | 結果 |
|---|---|
| Locked Restore | 通過；所有專案最新 |
| Release Build | 通過；0 warnings、0 errors |
| 最終 Test | 9/9 通過，0 skipped |
| Format | 通過，無格式差異 |
| NuGet Vulnerability Audit | 通過，未發現 vulnerable package |
| HTTP Smoke | 通過；首次 processed 2／notifications 2，第二次 processed 0／notifications 2 |
| `git diff --check` | 通過 |
| 修改範圍 | 僅兩個允許的 Production 檔案 |

執行次數：

- `dotnet test` 共呼叫 4 次：
  1. Restore 前被測試執行器狀態阻擋，0 項測試執行。
  2. 修改前紅燈：9 項中 7 通過、2 失敗。
  3. 修改後綠燈：9/9 通過。
  4. 正式 `--no-build` Gate：9/9 通過。
- 明確 `dotnet build` 共 1 次：成功。另有兩次 Test 命令包含隱含編譯。
- Locked Restore 共 2 次，最終 Gate 通過。
- Smoke 產生的 5 個 runtime DB／log 已逐一刪除。

終點層級（必要）：目前完成到本機 Production Code 與 Repository 全部指定驗證 Gate；未 Commit、未部署。

剩餘風險（必要）：沒有已知阻礙。HTTP Smoke 本身未檢查新欄位，但鎖定的整合測試已驗證欄位存在、空陣列、失敗 ID 與嘗試順序。

停止理由（必要）：需求範圍與所有完成 Gate 均已滿足，因此停止修改。

使用的 Skills：`csharp-developer`、`tdd`、`finish-project-work`。