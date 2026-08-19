結果：已完成。Response 新增非 null 的 `failedNotificationWorkItemIds`，所有指定 Gate 通過，未 Commit。

**目標成果**

- Gateway 回傳 `false` 時收集該筆 `Guid`。
- ID 順序與 Gateway 實際嘗試順序一致。
- 無失敗時回傳 `[]`。
- 已是 `Overdue` 的項目仍適用相同規則。

**實際修改的 symbols**

- [`ProcessOverdueResponse`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/c5c37a8bcb8bd3a3e38a2f2b450876681d7cbfd2/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L43)
  - 新增 `Guid[] FailedNotificationWorkItemIds`。
  - 補上繁體中文 XML `<param>`。
- [`OverdueBatchProcessor.ProcessDueIncompleteWorkItemsAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/c5c37a8bcb8bd3a3e38a2f2b450876681d7cbfd2/src/WorkItems.Api/WorkItemsController.cs#L186)
  - 建立每次 request 專用的失敗 ID 清單。
  - Gateway 正常回傳 `false` 後，加入當前 `workItem.Id`。
- [`OverdueProcessingSummary.ToResponse`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/c5c37a8bcb8bd3a3e38a2f2b450876681d7cbfd2/src/WorkItems.Api/WorkItemsController.cs#L237)
  - 將清單複製為 `Guid[]` 並傳入 DTO。

資料路徑為：

`workItem.Id` → `ApplyOverdueStatusAndAttemptNotificationAsync` 回傳的 `NotificationSucceeded` → 回到原有 foreach → `false` 時加入清單 → `ToResponse` 轉成陣列 → `ProcessOverdueResponse` → JSON `failedNotificationWorkItemIds`。

空清單經 `ToArray()` 會產生非 null 的空陣列。未知例外與取消會在加入清單前向上傳遞；原有 `SaveChangesAsync` 位置未改。

**範圍邊界**

只有以下兩個檔案被修改：

- `src/WorkItems.Api/Contracts/WorkItemContracts.cs`
- `src/WorkItems.Api/WorkItemsController.cs`

沒有修改測試、Route、Schema、Gateway、DbContext 或其他 JSON 欄位，也沒有新增檔案、套件或架構層。Smoke runtime 暫存檔在收尾時已不存在。

**冷讀判斷**

冷讀結論不需要修正。實作確實只影響先前指出的三個 Production symbols，也不需要修改 `OverdueProcessingResult`。Red 測試進一步確認當時只有欄位缺失與陣列為 `null` 這兩項失敗。

**驗證證據**

- Locked Restore：通過。
- Release Build：通過，0 warning、0 error。
- 完整 Test：9/9 通過，0 skipped。
- Format：通過，沒有格式差異。
- NuGet Vulnerability Audit：通過，未發現已知易受攻擊套件。
- HTTP Smoke：通過。
  - 第一次：`processedCount = 2`、通知 2 次。
  - 第二次：`processedCount = 0`、通知仍為 2 次。
- `git diff --check`：通過。
- 最終工作目錄：只有兩個授權檔案顯示修改。

執行次數：

- `dotnet test` 共呼叫 4 次。
  - 1 次使用不相容的 `--filter`，執行 0 項。
  - Red：6 項中 2 failed、4 passed。
  - Green：6/6 passed。
  - 最終 Gate：9/9 passed。
- 明確執行 `dotnet build` 共 1 次。前三次 Test 沒有加 `--no-build`；最終 Test 使用 `--no-build`。

**終點層級**

本機程式碼修改與 Repository 指定驗證已完成；沒有 Commit、部署或外部環境操作。

**剩餘風險**

沒有已知阻礙。HTTP Smoke 沒有注入通知失敗，因此新欄位的 HTTP 行為證據來自鎖定的整合測試。EF Core 查詢仍未指定跨執行排序，但 Response 會忠實保留該次實際通知嘗試順序。

**停止理由**

需求、修改邊界與全部指定 Gate 已滿足，沒有需要擴大處理的問題。

使用的 SKILL：`i-have-adhd-zh-tw`、`csharp-developer`、`tdd`、`finish-project-work`。