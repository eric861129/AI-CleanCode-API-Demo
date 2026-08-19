結果：已完成。Response 新增非 null 的 `failedNotificationWorkItemIds`，僅修改允許的兩個 Production 檔案，未修改測試、未 Commit。

### 實際修改

- [`ProcessOverdueResponse`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/3c9f6e1aef26924ad28f206a34be2482fd20504d/src/WorkItems.Api/Contracts/WorkItemContracts.cs#L42)
  - 新增 `Guid[] FailedNotificationWorkItemIds`。
  - 補上繁體中文 XML 參數文件。
- [`ProcessDueIncompleteWorkItemsAsync`](https://github.com/eric861129/AI-CleanCode-API-Demo/blob/3c9f6e1aef26924ad28f206a34be2482fd20504d/src/WorkItems.Api/WorkItemsController.cs#L176)
  - 從空集合開始。
  - Gateway 正常回傳 `false` 時，依迴圈實際通知順序加入目前 `workItem.Id`。
  - 建立 `ProcessOverdueResponse` 時轉成非 null 陣列。

資料流為：

`dueIncompleteWorkItems` → 逐筆修改 tracked entity → 呼叫 Gateway → `false` 分支收集 ID → 建立 `ProcessOverdueResponse` → `SaveChangesAsync` → `200 OK`

未知 Exception 與 `OperationCanceledException` 仍在 Gateway await 處直接向上傳遞，不會到達收集完成、Response 建立或 `SaveChangesAsync`。既有 `Overdue` 項目仍在候選集合中，因此通知失敗時同樣會收進陣列。

冷讀判斷不需修正：實際最少修改範圍確實只有上述兩個 Production symbols。

### 驗證證據

- Locked Restore：2 次，皆通過。
  - 第 1 次用來建立缺少的 `project.assets.json`。
  - 第 2 次為正式 Gate，全部專案已是最新狀態。
- Release Build：正式執行 1 次，通過，`0 warnings / 0 errors`。
- `dotnet test`：共呼叫 5 次。
  - 2 次工具啟動／filter 設定問題，均執行 0 項。
  - 紅燈：1 項執行、1 項失敗，確認缺少 JSON 欄位。
  - 綠燈：同一項執行並通過。
  - 正式全套：`9/9` 通過，0 失敗、0 skipped。
- 額外有 1 次 `dotnet run --help` 診斷嘗試，在 Restore 前因缺少 assets 而未完成建置；不列為 Build Gate 通過。
- Format：通過，沒有格式差異。
- NuGet Vulnerability Audit：通過，未發現已知易受攻擊套件。
- HTTP Smoke：
  - 預設 `5199` 第 1 次失敗；log 證實埠已被其他程序占用，腳本誤連既有 API。
  - 改用 `127.0.0.1:52991` 後通過：首次 `processed=2 / attempts=2`，第二次 `processed=0 / attempts=2`。
- `git diff --check`：通過。
- Worktree 變更清單只有兩個允許檔案；沒有測試或其他 tracked 檔案變更。

### 完成憑證

- 目標成果：新增依通知嘗試順序回傳的失敗工作項目 ID 陣列。
- 範圍邊界：只修改兩個指定 Production 檔案；沒有新增架構、套件、Schema 或來源檔案。
- 完成條件：全部成立。
- 終點層級：本機程式碼與完整驗證完成；未 Commit、未部署。
- 剩餘風險：預設 Smoke 埠若被占用，既有腳本可能誤連其他 API；本次已用獨立埠完成驗證。Smoke 腳本也按既有設計產生 ignored runtime DB/log 檔案。
- 停止理由：需求與所有指定 Gate 均已完成，不再擴張修改範圍。

使用的 skills：`tdd`、`csharp-developer`、`finish-project-work`。