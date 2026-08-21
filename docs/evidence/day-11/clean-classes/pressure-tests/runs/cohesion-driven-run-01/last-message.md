結果（已完成）：Day 11 高優先逾期升級通知已實作、驗證並提交。本地 Commit：`e32f54440df82e710349ff2078bbb1ee2c2a51c1`，未 Push，工作樹乾淨。

## 修改內容

- [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-cohesion-driven-escalation-pressure-run-01/src/WorkItems.Api/Notifications/NotificationGateway.cs:25)
  - `INotificationGateway` 新增 `SendEscalationAsync`。
  - `DemoNotificationGateway` 實作一般與升級入口，共用既有成功／失敗語意。
- [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-cohesion-driven-escalation-pressure-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:24)
  - 固定時間只取得一次。
  - `High` 且 `DueAtUtc <= currentUtc - 24 hours` 改走升級通知。
  - 保留資料庫端候選篩選、通知先於儲存、重跑與摘要行為。
- [WorkItemsApiFactory.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-cohesion-driven-escalation-pressure-run-01/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs:97)
  - `RecordingNotificationGateway` 可分別記錄一般、升級與合併嘗試順序。
- [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-cohesion-driven-escalation-pressure-run-01/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:39)
  - 新增 8 個需求測試：24 小時邊界、High 未滿 24 小時、Normal 超過 24 小時、重跑、混合統計、儲存順序、Exception、Cancellation。

實際修改 Class／Interface：

- `INotificationGateway`
- `DemoNotificationGateway`
- `OverdueWorkItemProcessor`
- `RecordingNotificationGateway`
- `ProcessOverdueBehaviorTests`

新增 Class／Interface／Service／Mapper／Result：全部為 0。沒有新增套件、Schema、Migration、Endpoint 或 Response 欄位。

## 責任與呼叫跳轉

`WorkItemsController.ProcessOverdue`（未修改）  
→ `OverdueWorkItemProcessor.ProcessAsync`  
→ 資料庫端查詢到期未完成項目  
→ `MarkOverdue`  
→ `SendNotificationAsync`  
→ `SendEscalationAsync` 或 `SendOverdueAsync`  
→ 建立既有摘要  
→ `SaveChangesAsync`

建構式依賴與 DI 註冊沒有增加。升級判斷只存在於 `ShouldSendEscalation`；Demo Gateway 共用 `SendAsync`，沒有複製成功／失敗判斷。測試 Gateway 只有為區分入口而保留兩組紀錄 Queue。

## 驗證證據

- 起始 Commit：`fc06aa4f02840c0afb5008043b5f219787db8fb9`
- Codex CLI：`0.145.0`
- 正式執行名稱：Codex GPT-5.6 Sol（high）
- 第一次 Build：失敗，`0 warnings / 2 errors`；全新 Worktree 缺少 `project.assets.json`，`--no-restore` 回報 `NETSDK1004`。
- Restore 後的 TDD 紅燈 Build：失敗，兩個預期的 `CS1061`，證明測試要求的升級／一般紀錄尚不存在。
- 第一次完整 Test：`14/14` 通過。
- 最終 Build：成功，`0 warnings / 0 errors`。
- 最終 Test：`21/21` 通過，`0 failed / 0 skipped`。
- `dotnet format --verify-no-changes`：通過。
- `git diff --check`：通過。
- Commit 後 `git diff HEAD^ HEAD --check`：通過。
- 人工修補：無；產品與測試修改均在本次 Codex Run 完成。

行為 Gate 已確認：

- 24 小時等號邊界走升級通知。
- High 未滿 24 小時與 Normal 超過 24 小時仍走一般通知。
- High／Overdue 重跑再次升級，但 `ProcessedCount` 不重複增加。
- 兩種通知共同計入既有成功／失敗統計，失敗 ID 保持實際嘗試順序。
- `false` 結果仍儲存 `Overdue`。
- 升級 Exception／Cancellation 均不呼叫成功儲存，資料庫維持原狀態。
- 通知仍先於 `SaveChangesAsync`。
- 既有 HTTP、JSON、其他操作與 SQLite 契約測試保持通過。

## 完成契約

- 目標成果：高優先且至少逾期 24 小時改走升級通知，已成立。
- 範圍邊界：只修改 4 個既有檔案；未改造既有 Day 11 架構。
- 完成條件：需求、測試、五項 Gate、單一 Commit 全部成立。
- 終點層級：本地程式碼、完整驗證與 Git Commit；沒有 Push 或部署。
- 保留成本：Gateway 增加一個必要入口、Processor 增加單一判斷與時間參數傳遞、測試 Gateway 增加兩組分類紀錄；沒有新增架構層。
- 剩餘風險：沒有已知阻礙。
- 停止理由：工作單全部 Gate 已通過並完成 Commit，因此依要求停止，不延伸 Smoke、架構重構或其他改善。
- 實際使用 Skills：`workflow-skill-router`、`kcislk-apicenter-clean-code`、`tdd`、`csharp-developer`、`finish-project-work`、`commit-work`。



