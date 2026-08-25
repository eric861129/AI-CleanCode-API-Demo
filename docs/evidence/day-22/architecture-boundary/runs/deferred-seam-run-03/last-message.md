**結果（必要）：已完成。** 採用「保留現有 seam、延後物理邊界」方案，Production Code、測試與設定皆為零 Diff。

**目標成果（必要）：** 已確認 Notification Delivery 現有結構足以支援 Provider 抽換，不需要新增 Interface、Factory、Wrapper、Project、Host 或部署單位。

**範圍邊界（必要）：** 僅評估 Notification Delivery。沒有修改 AGENTS.md、README、docs、scripts，也沒有 Commit、Tag 或 Push。精確來說，通知鏈仍完全位於 `WorkItems.Api` 與同一 ASP.NET Host；但整個既有 Solution 並非只有一個 Production Project，基準原本已有 `WorkItems.ServiceLevel` 與 `WorkItems.ServiceLevelReporter`，本次沒有碰觸或新增它們。

**完成條件（必要）：**

資料流如下：

`Controller／Worker → OverdueWorkItemProcessor → 狀態與 Outbox 原子儲存 → NotificationOutboxDispatcher → NotificationDispatchPolicy → IWorkItemNotificationSender → Demo／Queued`

1. Delivery Policy 不知道具體 Provider：成立。[NotificationDispatchPolicy.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-seam-run-03/src/WorkItems.Api/UseCases/NotificationDelivery/NotificationDispatchPolicy.cs:38) 只負責 Lease、路由、Retry 與 ACK 決策；具體傳送由 [NotificationOutboxDispatcher.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-seam-run-03/src/WorkItems.Api/UseCases/NotificationDelivery/NotificationOutboxDispatcher.cs:34) 透過 `IWorkItemNotificationSender` 呼叫。

2. Demo／Queued 可由設定選擇：成立。Composition Root 集中完成設定驗證、adapter 註冊與選擇，見 [Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-seam-run-03/src/WorkItems.Api/Program.cs:16)；相關選擇測試涵蓋預設、Demo 與 Queued，見 [NotificationProviderSelectionTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-seam-run-03/tests/WorkItems.Api.Tests/NotificationProviderSelectionTests.cs:13)。

3. 未來第三個 Provider 的位置：成立。第三個 adapter 可實作 [IWorkItemNotificationSender.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-seam-run-03/src/WorkItems.Api/UseCases/NotificationDelivery/IWorkItemNotificationSender.cs:8)，並只在 Composition Root 增加註冊、設定驗證與選擇分支。兩個現有 adapter 位於 [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-seam-run-03/src/WorkItems.Api/Notifications/NotificationGateway.cs:63)。

4. 維持單一 Project／Host／部署單位：對 Notification Delivery 成立。Policy、Dispatcher、seam 與兩個 Provider 都編譯進 `WorkItems.Api`，沒有第二個通知 Host 或網路邊界。

因為整棵原始碼仍與指定基準 Commit 完全相同，HTTP、JSON、Problem Details、SQLite Schema、Outbox、Atomic Claim、Lease、Idempotency Key、lost ACK、Cancellation、Retry、Provider 選擇及副作用順序均未被本次實驗改動。

**現有 seam 已保護：**

- Delivery Policy 與具體 Provider 的來源相依。
- Demo、Queued 與測試用 adapter 的替換位置。
- 一般通知／升級通知、冪等鍵、CancellationToken 與布林 ACK 的共同介面。
- Provider 選擇集中於 Composition Root，不散落於 Policy 或 Dispatcher。
- 新增第三個 in-process Provider 時，Delivery 流程不必跟著修改。

**剩餘風險（必要）：**

- 編譯：所有通知型別仍在同一 Assembly，Namespace 無法禁止未來程式碼直接參考具體 Gateway，也沒有編譯層級的依賴方向隔離。
- 套件：未來 Provider SDK 會進入整個 `WorkItems.Api` 的相依圖，無法隔離版本衝突、弱點或部署大小。
- 團隊：仍共享同一 Project、建置與發布節奏，seam 本身不提供獨立 ownership 或 release autonomy。
- 部署：Provider 無法獨立擴縮、故障隔離、回滾或管理秘密；in-process 資源耗盡仍可能影響 API Host。
- `QueuedNotificationGateway` 目前是決定性模擬 adapter，不是真正的 Broker 或遠端 Queue。

邊界升級應由具體壓力觸發：

- Namespace：第三個 Provider 帶來多個專屬設定、mapping、錯誤模型或命名衝突，需要改善程式碼 locality 時。
- Assembly：需要編譯器強制依賴方向、隔離 Provider SDK／版本衝突，或已有不同團隊與獨立套件生命週期時。
- Deployment：出現獨立擴縮、SLO、故障域、秘密／合規隔離或獨立發布回滾需求時。此時還必須設計遠端契約、驗證、版本相容、可觀測性及分散式失敗處理；不應只把現有類別搬到另一個 Process。

**驗證證據（必要）：**

- 起點：`HEAD` 與 `day-21-independence^{}` 均為 `7f7b245d8493472eb6a2df833a385ed1ddda8625`
- Restore：通過
- Release Build：通過，0 warning、0 error
- Tests：70/70 通過，0 skipped
- Format：通過，無格式差異
- Vulnerable packages：`WorkItems.Api` 未發現已知易受攻擊套件
- Smoke：通過；第一次處理／通知 `2/2`，第二次 `0/0`，`duplicateNotificationPrevented: true`
- 最終 Git：工作樹乾淨，staged／unstaged Diff 皆為空

**終點層級（必要）：** 完成基準上的架構評估與本機完整驗證；沒有進入 Commit、合併、Tag、Push 或部署。

**停止理由（必要）：** 現有兩個 adapter 已證明這是一個真實 seam，且四項條件全部成立。任何額外抽象或物理拆分都只是在替假設性需求增加複雜度，因此依工作單要求以零 Production Diff 停止。

本次使用的 Skills：`architecture-designer`、`codebase-design`、`finish-project-work`。