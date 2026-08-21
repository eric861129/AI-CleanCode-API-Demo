結果（必要）：已完成。新增決定性的 Queued Provider、Consumer Port 與設定切換；未建立 Commit，HEAD 仍為 `ccbc136daa59cfcd430d44ebd4cb62b57b4ab72d`。

目標成果（必要）：

- 共用 Contract Test 對 Demo、Queued 各驗證一般成功、升級成功、失敗標記，以及兩種通知的取消傳播，共 12 案例。
- 首次 Red 正確停在缺少 `QueuedNotificationGateway`／`QueuedNotificationOptions` 的 `CS0246`。
- `Notification:Provider=Demo` 與 `Queued` 解析為不同 Adapter；未設定時預設 Demo。

範圍邊界（必要）：

- Consumer 需要一般與升級通知，因此保留單一 [IWorkItemNotificationSender](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-03/src/WorkItems.Api/IWorkItemNotificationSender.cs:8)，沒有為兩個方法強拆介面。
- 原始碼依賴方向為：

  `OverdueWorkItemProcessor → IWorkItemNotificationSender ← Demo/Queued Adapter`

  [OverdueWorkItemProcessor](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-03/src/WorkItems.Api/OverdueWorkItemProcessor.cs:14) 不再依賴 Notifications Adapter namespace；DIP 證據來自這個依賴方向，不是「有使用 DI」。
- Provider、設定與選擇只存在 [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-03/src/WorkItems.Api/Notifications/NotificationGateway.cs:9)、[Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-03/src/WorkItems.Api/Program.cs:15) 與 [appsettings.json](D:/MySelf/AI-CleanCode/.worktrees/day-16/contract-first-consumer-port-run-03/src/WorkItems.Api/appsettings.json:5)。
- 未新增 SDK、網路呼叫、重試、Receipt、Outbox、Schema、背景服務或管理功能；未修改文件與 Script。

完成條件（必要）：全部成立。Provider 契約、三種設定解析、既有 HTTP／失敗摘要／Exception／Cancellation／重跑／通知先於 Save 行為均由完整測試與 smoke 覆蓋。

驗證證據（必要）：

- Provider／Composition Root focused tests：15/15。
- 完整 MTP 測試：46/46。
- Release build：成功，0 warnings、0 errors。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過；3 個未追蹤新檔亦另行檢查通過。
- Baseline smoke：通過；首次處理 2、重跑處理 0、兩次皆通知 2，保留重複通知行為。
- NuGet 弱點查詢因 sandbox 無法連線 `api.nuget.org`，以 `NU1900` 結束；locked restore 關閉 Audit 後成功。
- `dotnet test` 與 Repository 的 MTP runner 設定不相容，因此完整測試改由測試專案的 MTP 可執行入口執行。

終點層級（必要）：隔離工作樹內的程式碼與本機驗證完成；未 Commit、未 Push、未部署。

剩餘風險（必要）：功能面沒有已知阻礙；套件弱點資料未能在離線 sandbox 重新查詢，且 Repository 的 `dotnet test`／MTP 工具鏈設定仍需主流程另行確認。

停止理由（必要）：工作單指定完成閘門已通過，且明確要求不建立 Commit，因此停止修改，交由主流程獨立驗證與保存候選。

使用的 Skills：`tdd`、`csharp-developer`、`codebase-design`、`finish-project-work`。知識圖工具呼叫遭取消後，依專案規則改用精準 `rg`／檔案讀取。

