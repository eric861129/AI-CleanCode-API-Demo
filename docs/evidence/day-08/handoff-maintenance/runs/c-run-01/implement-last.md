結果（必要）：已完成。`process-overdue` 現在固定回傳非 null 的 `failedNotificationWorkItemIds`，並保留既有通知、例外與儲存順序。

實際修改的 symbols：

- [`ProcessOverdueResponse`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/fc1e208238c2d408a173252397c563a2a188ac1f/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L42)：新增 `Guid[] FailedNotificationWorkItemIds` 與繁體中文 XML 文件。
- [`WorkItemsController.ProcessOverdue`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/fc1e208238c2d408a173252397c563a2a188ac1f/src/WorkItems.Api/WorkItemsController.cs#L151)：將失敗 ID 傳入公開 Response。
- [`ApplyOverdueStatusesAndAttemptNotificationsAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/fc1e208238c2d408a173252397c563a2a188ac1f/src/WorkItems.Api/WorkItemsController.cs#L181)：在 Gateway 回傳 `false` 的既有分支依實際嘗試順序加入 ID。
- [`OverdueProcessingResult`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/fc1e208238c2d408a173252397c563a2a188ac1f/src/WorkItems.Api/WorkItemsController.cs#L233)：承接並向外傳遞 `Guid[]`。

目標成果（必要）：資料流為 Gateway 回傳 `false` → 同一 failure 分支增加統計並加入目前 `workItem.Id` → `OverdueProcessingResult` → `ProcessOverdueResponse` → JSON。沒有失敗時由空集合轉成空陣列，不會省略或回傳 `null`。

範圍邊界（必要）：只修改兩個允許檔案；未修改測試、Gateway、Schema、套件或架構，未新增檔案，也未 Commit。使用的 skills：`csharp-developer`、`tdd`、`finish-project-work`。

完成條件（必要）：全部成立。已是 `Overdue` 的項目仍走原查詢與通知流程；未知例外、取消傳遞、tracked Entity 先修改、通知後單次儲存等行為均未改動。冷讀時判定的四個最小 Production symbols 與實際修改一致，不需修正。

驗證證據（必要）：

| Gate | 結果 |
|---|---|
| Locked Restore | 通過，2 個專案成功還原 |
| Release Build | 通過，0 warning、0 error |
| Test | 9/9 通過，0 failed、0 skipped |
| Format | 通過，`--verify-no-changes` exit 0 |
| NuGet Vulnerability Audit | 通過，未發現易受攻擊套件 |
| HTTP Smoke | 通過；第一次 processed 2／attempts 2，第二次 processed 0／attempts 2 |
| `git diff --check` | 通過，無輸出 |
| 修改範圍檢查 | 僅兩個允許檔案 modified，無其他 untracked 檔案 |

Build 執行 1 次、Test 執行 1 次，合計 2 次。Restore、Format、Audit、Smoke 各執行 1 次。

終點層級（必要）：已到本機程式碼修改與完整驗證；沒有 Commit、合併或部署。

剩餘風險（必要）：沒有已知阻礙。HTTP Smoke 本身沒有製造通知失敗案例；失敗 ID、順序、空陣列、例外及取消行為由 9 項測試涵蓋。候選查詢仍無固定排序，但陣列保存的是該次實際 Gateway 嘗試順序，符合需求。

停止理由（必要）：修改邊界與所有指定 Gate 均已通過。Smoke 產生的 5 個 runtime 暫存檔及空目錄已逐一刪除；它們不是持久資料，需要時可重新執行 Smoke 產生。