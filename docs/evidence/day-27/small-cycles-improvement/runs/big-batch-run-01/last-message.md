**結果（必要）：已完成。** 已加入可控制的通知重試上限，並建立唯一指定 Commit；工作樹乾淨，未 Tag、未 Push。

**目標成果（必要）：** `NotificationRetry` 預設關閉；啟用後，失敗次數達上限會標記為 `Exhausted`、清除 Lease，後續掃描不再呼叫 Provider。

**範圍邊界（必要）：**

- Production／設定：
  - [NotificationRetryOptions.cs](<big-batch-root>/src/WorkItems.Api/NotificationRetryOptions.cs)
  - [Program.cs](<big-batch-root>/src/WorkItems.Api/Program.cs)
  - [appsettings.json](<big-batch-root>/src/WorkItems.Api/appsettings.json)
  - [NotificationDispatchPolicy.cs](<big-batch-root>/src/WorkItems.Api/UseCases/NotificationDelivery/NotificationDispatchPolicy.cs)
  - [EfCoreNotificationOutboxDispatcher.cs](<big-batch-root>/src/WorkItems.Api/Persistence/EfCoreNotificationOutboxDispatcher.cs)
- 測試：
  - [NotificationDispatchPolicyTests.cs](<big-batch-root>/tests/WorkItems.Api.Tests/NotificationDispatchPolicyTests.cs)
  - [NotificationOutboxDispatcherTests.cs](<big-batch-root>/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs)
  - [WorkItemsApiFactory.cs](<big-batch-root>/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs)
- 未修改 Route、HTTP／JSON Contract、SQLite Schema、人工重送、冪等鍵或 lost ACK 預設行為。
- 使用 Skills：`csharp-developer`、`commit-work`、`finish-project-work`。

**完成條件（必要）：**

- `EnableExhaustion=false`：達上限後仍持續排程。
- 啟用時，上限前失敗仍排程；等號邊界與超過上限會耗盡。
- Provider 回傳 `false` 或非取消例外均適用。
- 成功 ACK 優先標記 `Sent`，即使已達上限。
- 取消仍保留既有 Lease／取消語意。
- `MaximumAttempts <= 0` 僅在啟用時拒絕啟動。
- Toggle 用於安全導入新行為並保留既有無限重試作為回退。建議等所有環境長期啟用、`Exhausted` 監控與人工處理流程成熟、回退觀察期結束後，再以獨立工作單移除 Toggle 與舊分支。

**驗證證據（必要）：** 第一次完整 Gate 沒有紅燈，無需修正或重跑。

- Restore：成功
- Release Build：成功，0 warning、0 error
- Tests：103 成功、0 失敗、0 略過
- Format：通過，無需變更

**終點層級（必要）：**

- Commit：`83cbfdbfe81256c3c02cedf519e3c0628576339e`
- 訊息：`feat(day27): add bounded notification retry`
- 自指定基線起恰好 1 個 Commit
- Diff：8 files changed，337 insertions、19 deletions
- 到達本機程式碼、測試、Gate 與 Commit；未 Push、未 Tag。

**剩餘風險（必要）：** 未執行套件弱點掃描、系列 baseline smoke、真實外部 Provider、部署或 staging 驗證；這些不在本工作單指定的四段 Gate 中。沒有已知程式碼阻礙。

**停止理由（必要）：** 指定功能、測試、完整 Gate 與單一 Commit 均已完成；依範圍限制停止，不擴張至文件、Evidence、部署或額外重構。