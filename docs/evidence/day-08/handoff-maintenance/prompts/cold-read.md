你正在參加 Day 8 的匿名函式結構交接實驗。模型與 Reasoning effort 已由外部 CLI 固定，請勿用模型自述或全域設定覆蓋執行條件。

這一回合只做冷讀，禁止修改、建立或格式化任何檔案，也不要執行 Build、Test、Smoke。請勿讀取 Git branch、log、tag、reflog、commit message 或其他歷史資料；判斷只能來自目前 Worktree 的 AGENTS.md、Production Code、測試與腳本。

請先閱讀 AGENTS.md，接著定位 `POST /api/work-items/process-overdue`、`ProcessOverdueResponse`、通知 Gateway、EF Core 儲存位置，以及所有 ProcessOverdue 行為測試。讀完後依序回答：

1. Notification Gateway 回傳 `false` 時，流程是否繼續、是否儲存、HTTP 結果為何？
2. Notification Gateway 拋出未知 Exception 時，哪一個後續副作用不會執行，HTTP 結果為何？
3. Notification Gateway 拋出 `OperationCanceledException` 時，取消如何傳遞，資料是否儲存？
4. 已經是 `Overdue` 的工作項目再次執行時，是否仍會通知，哪些統計會改變？
5. 請列出查詢候選、修改 tracked Entity、通知、`SaveChangesAsync` 與建立 HTTP Response 的實際先後順序。
6. 若 Response 新增 `failedNotificationWorkItemIds`，內容只收集 Gateway 回傳 `false` 的工作項目 ID，並依通知嘗試順序排列，你初步判斷最少要修改哪些 Production symbols？請只說位置與資料流，不要設計或實作答案。

每題都要附上檔案路徑、method 或 type 名稱，以及足以重查的短證據。最後列出實際讀取的檔案與仍不確定的地方，然後停止。不要提出候選類型、啟發式原則名稱或優劣排名。
