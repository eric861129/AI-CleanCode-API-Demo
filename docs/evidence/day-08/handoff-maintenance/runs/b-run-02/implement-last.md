結果：已完成。JSON Response 現在固定包含 `failedNotificationWorkItemIds`，且所有指定 Gate 均通過。

## 實際修改

- [`ProcessOverdueResponse`](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/fb150555d8fe702b5f6eb971c257c419be803305/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L42>)
  - 新增非 nullable 的 `Guid[] FailedNotificationWorkItemIds`。
  - 補上繁體中文 XML 文件，說明依通知嘗試順序排列。

- [`WorkItemsController.ProcessDueIncompleteWorkItemsAsync`](<https://github.com/eric861129/AI-CleanCode-API-Demo/blob/fb150555d8fe702b5f6eb971c257c419be803305/src/WorkItems.Api/WorkItemsController.cs#L176>)
  - 每次呼叫 Gateway 後，只有回傳 `false` 才加入目前 `workItem.Id`。
  - 依循既有同步 `foreach`／`await` 流程，因此陣列順序就是實際嘗試順序。
  - 全部處理後以 `ToArray()` 建立 Response；沒有失敗時為空陣列，不會是 `null`。

資料流為：

`dueIncompleteWorkItems` → 修改 tracked Entity → 呼叫 Gateway → `false` 分支加入 ID → 建立 `ProcessOverdueResponse` → `SaveChangesAsync` → `200 OK`

Exception 與取消仍在 Gateway `await` 處原樣中斷，因此不會到達 Response 建立或 `SaveChangesAsync`。

## 冷讀判斷

不需要修正。冷讀時判斷最少只需修改上述兩個 Production symbols，實作結果與此一致；`ProcessOverdue` action、Gateway、Entity、DbContext 均未修改。

## 完整驗證結果

- Locked Restore：通過，執行 1 次。
- Release Build：通過，執行 1 次；0 warnings、0 errors。
- Test：通過，執行 1 次；9/9 成功、0 失敗、0 略過。
- Format `--verify-no-changes`：通過，執行 1 次。
- NuGet Vulnerability Audit：通過，沒有發現易受攻擊套件。
- HTTP Smoke：通過，執行 1 次。
  - 首次處理 2 筆、通知 2 次。
  - 第二次處理 0 筆，但仍再次通知 2 次。
- `git diff --check`：通過。
- Current-worktree 檢查：只有兩個允許檔案被修改，沒有未追蹤檔案。
- 沒有 Commit。

Build 與完整 Test 合計執行 2 次；若將 HTTP Smoke 也計入測試性執行，合計 3 次。

## 完成契約

- 目標成果：新增失敗通知 ID 陣列，保持既有控制流程與外部行為。
- 範圍邊界：只修改兩個指定檔案；未新增檔案、套件、Schema 或架構層。
- 完成條件：新欄位、空陣列、失敗限定、嘗試順序及既有例外／儲存語意均成立。
- 終點層級：本機程式碼與 Repository 全套驗證完成；未 Commit、部署或發布。
- 剩餘風險：現有測試沒有單獨組合「原本已是 `Overdue` 且 Gateway 回傳 `false`」的案例；Production 路徑仍會無條件通知並進入相同 `false` 分支，但這一組合缺少獨立測試案例。
- 停止理由：本次允許範圍及全部指定 Gate 已完成，不再擴張修改。

使用 Skills：`csharp-developer`、`finish-project-work`。