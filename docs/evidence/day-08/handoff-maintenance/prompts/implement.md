接續剛才的冷讀，現在實作同一項後續需求。不要讀取 Git branch、log、tag、reflog、commit message 或其他歷史資料；候選身分不屬於任務資訊。

## 新行為

`POST /api/work-items/process-overdue` 的 JSON Response 新增 `failedNotificationWorkItemIds`：

- 型別為工作項目 `Guid` ID 的陣列。
- 只收集 Notification Gateway 回傳 `false` 的工作項目。
- 排列順序必須和該次 Notification Gateway 的實際嘗試順序相同。
- 沒有通知失敗時回傳空陣列，不能省略欄位或回傳 `null`。
- 已經是 `Overdue` 的項目仍須再次通知；若該次回傳 `false`，也要收進陣列。

## 必須保持的既有行為

- Gateway 回傳 `false`：增加失敗統計、繼續處理，整批完成後儲存並回傳 `200 OK`。
- 未知 Exception：原樣向上傳遞給 ASP.NET Core，形成 `500`，不得執行 `SaveChangesAsync`。
- `OperationCanceledException`：原樣向上傳遞，資料不得儲存。
- 每筆仍先修改 EF Core tracked Entity，再呼叫通知；全部通知完成後才執行一次 `SaveChangesAsync`。
- 既有 Route、Status Code、其他 JSON 欄位、通知次數與統計語意保持不變。

## 修改邊界

- 只允許修改：
  - `src/WorkItems.Api/Contracts/WorkItemContracts.cs`
  - `src/WorkItems.Api/WorkItemsController.cs`
- 測試已鎖定，不得修改、刪除或跳過測試。
- 不得新增檔案、套件、Schema、Service、Repository、Interface、Outbox 或架構層。
- 公開 DTO 新增的參數必須補繁體中文 XML 文件。
- 不要 Commit。

完成後執行 Repository 指定的 Locked Restore、Release Build、9 項 Test、Format、NuGet Vulnerability Audit、HTTP Smoke 與 `git diff --check`。若環境工具發生與需求無關的問題，請如實分開回報，不能把未執行的 Gate 寫成通過。

最後回報：實際修改的 symbols、資料如何穿過函式與結果型別、是否修正了冷讀判斷、測試或 Build 共跑幾次、完整驗證結果，以及剩餘風險。
