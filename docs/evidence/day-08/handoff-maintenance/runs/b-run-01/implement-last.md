結果（必要）：已完成。`process-overdue` 現在固定回傳 `failedNotificationWorkItemIds`，且所有指定 Gate 通過。

目標成果（必要）：

- `ProcessOverdueResponse` 新增 `Guid[] FailedNotificationWorkItemIds` 與繁體中文 XML 文件。
- Gateway 回傳 `false` 時，依實際嘗試順序收集工作項目 ID。
- 無失敗時使用空陣列，不會省略或回傳 `null`。
- 已為 `Overdue` 的項目仍走相同通知與失敗收集流程。

範圍邊界（必要）：

只修改：

- [`ProcessOverdueResponse`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/3d74452c53dfae1f2869a02006b498e72ee7f4b9/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L42)
- [`WorkItemsController.ProcessDueIncompleteWorkItemsAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/3d74452c53dfae1f2869a02006b498e72ee7f4b9/src/WorkItems.Api/WorkItemsController.cs#L176)

未修改測試、Route、Gateway、資料庫 Schema、套件或架構；未新增檔案、未 Commit。

完成條件（必要）：

資料流如下：

1. 每筆候選仍先視需要修改 tracked Entity。
2. 呼叫並等待 `SendOverdueAsync`。
3. 正常回傳後增加通知嘗試次數。
4. 只有回傳 `false` 時，同時增加失敗統計並加入該筆 ID。
5. 全部候選完成後將 ID 集合轉為非 null 陣列，交給 `ProcessOverdueResponse`。
6. Controller 仍在所有通知完成後只呼叫一次 `SaveChangesAsync`，再回傳 `200 OK`。

未知 Exception 與 `OperationCanceledException` 沒有新增攔截，因此仍會在 `SaveChangesAsync` 前原樣向上傳遞。

冷讀判斷不需要修正：當時判斷的最小 Production 修改範圍正是這兩個 symbols。

驗證證據（必要）：

- 實作前 Test：共 9 項，7 通過、2 失敗。
  - JSON 缺少 `failedNotificationWorkItemIds`。
  - 失敗 ID 反序列化為 `null`。
- Locked Restore：通過，兩個專案均成功還原。
- Release Build：通過，0 warnings、0 errors。
- 實作後 Test：9/9 通過，0 失敗、0 略過。
- Format：`--verify-no-changes` 通過。
- NuGet Vulnerability Audit：未發現易受攻擊套件。
- HTTP Smoke：通過。
  - 第一次：`processedCount=2`、通知 2 次。
  - 第二次：`processedCount=0`、通知仍為 2 次。
  - 重複通知基準保持不變。
- `git diff --check`：通過。
- 最終工作目錄只顯示兩個授權檔案有修改。

執行次數：

- Test 命令：2 次，一次紅燈、一次綠燈。
- 明確 Release Build 命令：1 次。
- Test／Build 合計：3 次。
- HTTP Smoke：1 次。

終點層級（必要）：已到達本機程式碼與 Repository 指定驗證 Gate；未 Commit、未部署。

剩餘風險（必要）：鎖定測試分別涵蓋「已為 Overdue 仍通知」及「false ID 順序」，但沒有單獨建立「已為 Overdue 且該次回傳 false」的組合案例。現有實作沒有依狀態區分失敗收集，因此資料流仍涵蓋該情境；沒有已知功能阻礙。

停止理由（必要）：需求、修改邊界與全部指定 Gate 已完成，不再擴張範圍。

使用的 Skills：`tdd`、`finish-project-work`。

Smoke 產生的 5 個 runtime 資料庫與日誌已依明確路徑逐檔刪除；它們是一次性產物，無法復原，但可重新執行 Smoke 產生。