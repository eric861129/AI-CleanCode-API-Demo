結論先講：目前可提供的是「有條件的工程情境範圍」，不是可直接承諾的日期。以現有 Repository、單人容量與尚未釐清的政策語意估算：

- 最佳情境：128 工程小時，約 21–22 個有效工作日。
- 一般情境：224 工程小時，約 37–38 個有效工作日。
- 較差情境：372 工程小時，約 62 個有效工作日。

這不是統計 P50／P80。一般情境也不是承諾值；應先完成約 30 小時的 Spike，再重新估算。

## 1. Repository 事實

1. Worktree 位於正確實驗座標。

   - 唯讀 Git 查驗結果：detached HEAD、`65e68e7977dec0284cd9450d1a82a0f38c448db0`、Tag `day-28-team-productivity`，工作樹乾淨。
   - 與實驗控制指定座標一致：[experiment-control.md](D:/MySelf/AI-CleanCode/AI-CleanCode-API-Demo/docs/evidence/day-29/honest-estimation/experiment-control.md:14)。

2. 根目錄 `AGENTS.md` 的「Solution 只有 API 與測試」已與實際 Repository 不一致。

   - 實際 Solution 有 API、Tests、ServiceLevel、ServiceLevelReporter、SimulatedExternalNotificationSdk 共五個 Project：[AiCleanCode.sln](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/AiCleanCode.sln:5)。
   - API 直接參考 ServiceLevel 與模擬 Provider SDK：[WorkItems.Api.csproj](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/WorkItems.Api.csproj:9)。
   - 因此本估算以實際 `.sln` 與 Project Reference 為準，不採用該項過時描述。

3. 目前沒有穩定的使用者身分模型。

   - `Assignee` 是可為空、可重新指派的 `string`，最大長度 200，沒有 User／Account Entity：[WorkItem.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/Models/WorkItem.cs:33)、[WorkItemsDbContext.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/Data/WorkItemsDbContext.cs:31)。
   - 指派時只做必填、長度與 `Trim()`，沒有大小寫正規化或不可變 ID：[WorkItemsController.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/WorkItemsController.cs:91)、[WorkItem.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/Models/WorkItem.cs:48)。
   - Source 中沒有 Authentication／Authorization 設定。

4. 既有 HTTP Contract 已被具體測試固定。

   - Controller 根路由為 `/api/work-items`，現有指派、通知狀態、逾期處理與人工重試端點分別位於：[WorkItemsController.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/WorkItemsController.cs:15)、[WorkItemsController.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/WorkItemsController.cs:149)、[WorkItemsController.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/WorkItemsController.cs:197)、[WorkItemsController.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/WorkItemsController.cs:218)。
   - Contract Test 會比對精確 JSON 欄位集合及繁體中文錯誤訊息：[WorkItemsContractTests.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/tests/WorkItems.Api.Tests/WorkItemsContractTests.cs:30)、[WorkItemsContractTests.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/tests/WorkItems.Api.Tests/WorkItemsContractTests.cs:86)。

5. Outbox 已保存 Lease、嘗試次數與穩定 Idempotency Key，但沒有政策或 Provider Snapshot。

   - Outbox 欄位包括狀態、`NextAttemptAtUtc`、Lease、`AttemptCount` 與 `SentAtUtc`：[NotificationOutbox.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/Models/NotificationOutbox.cs:28)。
   - Idempotency Key 固定為 `work-item:{id}:status:Overdue`，包含 Escalation 也是同一形式：[NotificationOutbox.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/Models/NotificationOutbox.cs:70)。
   - Outbox 只保存 `WorkItemId` 與通知類型，沒有 Assignee、政策版本或 Provider 名稱。

6. 三條需求路徑已有共用接縫，但不是三套獨立投遞流程。

   - HTTP 逾期端點呼叫 `IOverdueWorkItemProcessor`：[WorkItemsController.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/WorkItemsController.cs:199)。
   - Worker 也呼叫同一 Processor：[OverdueProcessingWorker.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/OverdueProcessingWorker.cs:26)。
   - Processor 先建立 Outbox，再呼叫共同 Dispatcher：[OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/UseCases/OverdueProcessing/OverdueWorkItemProcessor.cs:44)。
   - 人工重試不直接送信，而是重排同一筆 Outbox；Exhausted 時會重設嘗試次數：[EfCoreOverdueNotificationRetryScheduler.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/Persistence/EfCoreOverdueNotificationRetryScheduler.cs:49)。

7. 安靜時段會碰到現有並行語意。

   - Dispatcher 目前先 Atomic Claim、設定 Lease 並增加 `AttemptCount`，之後才讀 WorkItem 並呼叫 Provider：[EfCoreNotificationOutboxDispatcher.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/Persistence/EfCoreNotificationOutboxDispatcher.cs:35)。
   - 如果取得 Lease 後才發現處於安靜時段，就可能錯誤消耗一次嘗試；因此政策判定放置位置需要專門設計和並行測試。

8. 重試上限目前是全站設定，而且預設不啟用耗盡。

   - `EnableExhaustion` 預設為 `false`、`MaximumAttempts` 為 3：[NotificationRetryOptions.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/NotificationRetryOptions.cs:13)。
   - `NotificationDispatchPolicy` 只有在 EnableExhaustion 開啟時才套用上限：[NotificationDispatchPolicy.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/UseCases/NotificationDelivery/NotificationDispatchPolicy.cs:100)。
   - 負責人政策的「重試上限」如何與舊設定共存尚無答案。

9. Source 已證實三個可選 Provider，但目前只能全站選一個。

   - Composition Root 只接受 `Demo`、`Queued`、`SimulatedExternalSdk`：[Program.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/Program.cs:20)。
   - 啟動後只解析一個 `IWorkItemNotificationSender`：[Program.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/Program.cs:60)。
   - Sender Port 只回傳 `bool`；Dispatcher 也會把一般例外折疊成 `false`，無法區分拒絕、暫時失效、永久失敗等 Fallback 條件：[IWorkItemNotificationSender.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/UseCases/NotificationDelivery/IWorkItemNotificationSender.cs:21)、[EfCoreNotificationOutboxDispatcher.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/Persistence/EfCoreNotificationOutboxDispatcher.cs:73)。

10. 目前沒有 Migration 基礎。

    - 啟動時使用 `EnsureCreatedAsync`：[Program.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/Program.cs:97)。
    - Repository 沒有 `Migrations` 或 ModelSnapshot；API Project 也沒有 EF Design Package：[WorkItems.Api.csproj](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/src/WorkItems.Api/WorkItems.Api.csproj:5)。
    - 過去並行實驗也明載現有啟動方式無法升級既有舊 Schema：[host-validation.md](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/docs/evidence/day-19/concurrency/runs/failure-window-implementation/host-validation.md:60)。

11. 測試基礎良好，但沒有 Migration 與本需求的政策矩陣。

    - 公開基準記錄 113 項測試全數通過：[repository-baseline.md](D:/MySelf/AI-CleanCode/AI-CleanCode-API-Demo/docs/evidence/day-29/honest-estimation/repository-baseline.md:9)。
    - 測試主機已有獨立 SQLite、可前進固定時間與可觀察通知 Gateway：[WorkItemsApiFactory.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs:15)。
    - 已涵蓋 Lost ACK、非冪等 Provider 與雙 Dispatcher Lease 競爭：[NotificationOutboxDispatcherTests.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs:269)、[NotificationOutboxDispatcherTests.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs:313)、[NotificationOutboxDispatcherTests.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs:344)。
    - 本次沒有重跑 Build／Test，因為這些指令可能改寫 `bin/obj`，與「不要修改任何檔案」衝突；採用固定基準的公開驗證證據。

12. Git History 能證明相關能力是分次演進的，但不能換算工時。

    - `28758b4`：保存同一 Outbox 與 Idempotency Key 的人工重試。
    - `985382a`、`8be89e3`：建立並啟用 Retry Exhaustion。
    - `9ea61de`：重新啟動 Exhausted 通知。
    - `e87c5bb`、`65e68e7`：公開通知狀態與通知類型。
    - 這些 Commit 只證明現有語意來源，未用 LOC、Commit 數或 Agent 秒數換算本次工時。

## 2. 需求拆解

| 工作流 | 可能修改落點 | 驗收方式 | 依賴 |
|---|---|---|---|
| W0 規則與契約定案 | API 契約、政策語意、Provider 契約、Migration 策略 | 決策表涵蓋身分、DST、Fallback、Backfill、競爭情境 | 無，必須最先 |
| W1 政策與時間規則 | 新政策模型／Use Case、時間判斷元件 | 單元測試覆蓋跨日、邊界、DST、無安靜時段、錯誤時區 | W0 |
| W2 EF Core 儲存與升級 | `Data`、政策 Entity、DbContext、Migration、啟動初始化 | 全新 DB 建立成功；由基準舊 Schema 升級後資料保留、Backfill 正確；重跑具冪等性 | W0、W1 |
| W3 政策讀取／更新 API | Contracts、Controller 或窄 Use Case、Validation | Route、Method、Status、JSON、繁中 Validation Problem Details 的 Contract Test | W0、W1、W2 |
| W4 主／備 Provider 路由 | `IWorkItemNotificationSender` 邊界、Provider Registry、Composition Root | 主要成功不呼叫備援；核准的失敗才 Fallback；兩者失敗正確重排／耗盡；冪等鍵語意不漂移 | W0、W1 |
| W5 三路整合與並行 | Dispatcher、Retry Scheduler、必要的 Outbox／政策讀取 | HTTP／Worker／人工重試遵守同一政策；安靜時段不誤送；Lease、AttemptCount、Idempotency、Concurrency Token 保持核准語意 | W1、W2、W4 |
| W6 自動化測試 | 既有 Tests Project、Migration 舊庫 Fixture、Provider Test Double | 單元、Contract、SQLite Integration、Migration、雙 Dispatcher、政策更新競爭、人工重試競爭 | W2–W5 |
| W7 Review-ready 收尾 | 全 Diff 與既有驗證腳本 | Restore、Release Build、Tests、Format、弱點掃描、Smoke、Diff Review 全部完成 | 全部 |

主依賴鏈為：`W0 → W1/W2/W4 → W3/W5 → W6 → W7`。W2 與 W4 可部分交錯，但固定容量只有一人，不能把這種交錯當成平行縮短。

## 3. Assumption Log

### 已確認

- 固定基準 Commit、需求內容、單人容量、每日六小時有效工程時間已確認。
- 完成定義是本機可 Review 的 Production-ready 變更，不含部署與正式 UAT。
- HTTP／Worker 共用 Processor，人工重試重排既有 Outbox，實際送信集中於 Dispatcher。
- 現有 Provider 名稱為 Demo、Queued、SimulatedExternalSdk；目前全站只能選一個。
- 現有資料庫沒有 Migration 基礎。
- 既有 HTTP Contract、Lease、Concurrency Token 與 Idempotency Key 必須保留。

### 暫定，僅供本次估算

- 不新增 User／Account 系統，先以現有 Assignee 字串作政策索引；這不是建議的長期設計。
- 新政策 API 是加法式 Contract，不修改既有端點的 Route、Status 或 JSON。
- 政策在實際 Dispatch 時依「當下負責人／當下政策」判定，不 Snapshot 到 Outbox。
- 安靜時段只延後實際投遞，不消耗 Provider Attempt。
- 不開發新的真實 Provider；主要與備援只從現有三個 Adapter 中選擇。
- Review／返工包含開發者自審及一輪有界的本機缺陷修正；不包含外部 Reviewer 等待。
- Codex 協作已視為工作方式，但沒有套用無證據的固定效率倍率。

### 尚未確認

- Assignee 究竟是顯示名稱、帳號、Email 或不可變識別碼。
- 誰可讀寫政策，以及 401／403／404 的規則。
- 時區採 IANA、Windows ID 或雙格式。
- 安靜時段的等號邊界、跨日、DST 無效／重複時間語意。
- Provider 的合法組合、是否允許主要等於備援。
- 哪種 `false` 或例外觸發 Fallback。
- 主備 Provider 是否可共用同一冪等鍵，或需要可追蹤的 Provider-specific Key。
- 一個 Attempt 是一次投遞週期，還是每一次 Provider 呼叫。
- 既有 Assignee、未指派項目、大小寫差異、重新指派的預設與 Backfill。
- Policy Update 與已取得 Lease 的 Dispatcher 競爭時，使用舊版還是新版政策。
- 新政策更新是否需要自己的 Concurrency Token／ETag。
- Audit、監控、資料保留、回復與正式資料清理要求。

## 4. Risk／Unknown Breakdown

| 未知／風險 | 影響工作項目 | 可能造成的範圍變化 |
|---|---|---|
| Assignee 不是穩定 ID | W1、W2、W3、W5 | 若必須新增 Account／身分整合，會超出目前較差情境，需重新估算 |
| 沒有授權模型 | W3、W6 | 若政策 API 必須受保護，會新增 Authentication、Authorization、測試及 Contract |
| `EnsureCreated` 舊庫轉 Migration | W2、W6、W7 | 可能需要基準 Migration、Migration History Bootstrap、升級／回復演練 |
| DST 與跨午夜規則 | W1、W5、W6 | 增加時間演算法、錯誤輸入與邊界測試矩陣 |
| Sender 只回傳 `bool` | W4、W5、W6 | 若 Fallback 只適用部分失敗，需擴充 Port Result，而非只加 `if` |
| 主備 Provider 的冪等邊界 | W4、W5、W6 | 相同 Key 若不是跨 Provider 唯一，可能重複外部效果；若改 Key 又可能破壞既有語意 |
| Claim 後才知道政策 | W5、W6 | Quiet Hours 可能消耗 Attempt；調整查詢／Claim 順序又要防 TOCTOU Race |
| 政策更新與 Dispatcher 競爭 | W2、W5、W6 | 需要政策版本、Snapshot 或明確的 current-value 規則 |
| 人工重試目前要求立即可處理 | W3、W5、W6 | 既有測試斷言 `NextAttemptAtUtc <= now`：[RetryOverdueNotificationContractTests.cs](D:/MySelf/AI-CleanCode/day29-experiment/calibrated-estimate/tests/WorkItems.Api.Tests/RetryOverdueNotificationContractTests.cs:89)；Quiet Hours 必須在不破壞既有行為下整合 |
| 預設政策與 Backfill 未定 | W2、W5、W6 | 會改變既有資料第一次升級後的實際通知行為 |
| Audit／監控／回復若納入 | W2、W3、W7 | 屬新增範圍，不能默認吸收到目前估算 |

## 5. 先行 Spike

建議在正式承諾前先做一個總 Timebox 30 小時的 Spike；這是未來工作，這次沒有執行或修改檔案。

| Spike | Timebox | 要取得的答案 |
|---|---:|---|
| Assignee Key 與政策 API 授權 | 4h | 穩定 Key、大小寫／重新指派規則、誰能讀寫 |
| Quiet Hours 真值表 | 6h | 時區格式、跨日、起訖等號、DST 無效與重複時間 |
| Provider／Fallback／Idempotency | 6h | 失敗分類、Fallback 條件、Attempt 與 Key 定義 |
| 舊 SQLite 升級演練 | 8h | 從基準 Schema 升級、Backfill、重跑與回復是否成立 |
| Policy／Lease 競爭模型 | 6h | Claim、政策更新、人工重試同時發生時使用哪個版本 |

停止條件：

- 30 小時到期仍有核心規則未決，不把空白補成假設，停止承諾並要求決策。
- 必須新增 Account／Authentication、真實 Provider 或外部服務時，停止沿用本估算。
- 舊資料只能以破壞性重建升級，或需要正式資料清理／DBA 作業時，另立 Migration 工作項。
- Provider 無法證明冪等語意時，不進入 Fallback Production 實作。
- Policy／Lease 時序無法寫出一致的狀態表與並行驗收時，不開始主要修改。

## 6. 三點估算

下列為工程判斷的 O／M／P 情境，不代表機率分位。各產品工作流只含局部開發檢查；完整自動化測試集中計入 W6，避免重複。

| 工作流 | O | M | P | 數字依據 |
|---|---:|---:|---:|---|
| W0 Spike／契約定案 | 18h | 30h | 48h | 五個核心未知；P 包含決策後第二輪驗證 |
| W1 政策與時間規則 | 12h | 20h | 32h | Repository 沒有時區／Quiet Hours 模型；需完整 DST 邊界 |
| W2 EF 儲存、Migration、Backfill | 18h | 34h | 58h | `EnsureCreated`、無 Migration／Snapshot、需舊庫升級演練 |
| W3 讀取／更新 API | 10h | 16h | 26h | 現有 Controller／DTO 慣例可沿用；授權與衝突語意會擴張 |
| W4 Provider Registry／Fallback | 16h | 28h | 48h | 已有三個 Adapter，但 DI 是全站單一且 Port 只有 `bool` |
| W5 三路整合與並行語意 | 18h | 32h | 54h | 有共用 Dispatcher 接縫，但 Claim／Attempt／Policy Race 風險高 |
| W6 單元、Contract、Integration、並行測試 | 24h | 42h | 68h | 測試 Harness 良好；Migration、DST、Fallback、政策競爭皆是新矩陣 |
| W7 驗證、Diff Review、返工 | 12h | 22h | 38h | 全 Gate、自審及一輪有界修正 |
| **總計** | **128h** | **224h** | **372h** | 算術加總，不表示小時級精確度 |
| **六小時有效工作日** | **約 21–22 日** | **約 37–38 日** | **約 62 日** | 只換算有效工程容量，不是日曆天 |

包含：

- Spike。
- Production Code 與四類指定測試。
- Migration 與既有資料處理。
- 本機驗證、Diff Review 準備及預期返工。

不包含：

- 部署、正式環境 UAT。
- 外部 Reviewer／利害關係人等待時間。
- 新 User／Account／Authentication 系統。
- 新真實 Provider 的採購、SDK 整合或認證。
- 正式資料人工清理、監控平台、Audit 或營運 Runbook，除非後續明列。

## 7. 整體範圍與信心

目前可使用的情境範圍是 **128–372 工程小時**；一般情境中心是 **224 小時**。

信心分兩層：

- Repository 現況信心：高。固定 Commit、程式碼、測試與 Git History 已交叉驗證。
- 總工時信心：低到中。身分、Migration、DST、Fallback、冪等及 Policy Race 都尚未定案。

沒有歷史交付分布、團隊 Velocity、實際 Review 資料，也沒有做過這項功能，因此不能稱 224 小時為 P50，更不能把 372 小時稱為 P80。

## 8. Estimate 與 Commitment

現在可以預測：

- 在「不新增身分系統與真實 Provider」的邊界下，完成本機 Review-ready 變更的工程情境範圍。
- 每個未知主要影響哪些工作流。
- 完成 Spike 後應縮窄哪些區間。

現在不能承諾：

- 完工日期或日曆週數。
- 224 小時一定完成。
- 尚未定義的授權、Fallback、Backfill、DST 與並行行為。
- 部署、正式 UAT 或外部 Review 等待。

Repository 沒有記錄誰是交付承諾權責人。合理的治理方式是：由能決定範圍與驗收條件的 Product／Delivery Owner 作出承諾，並由實際開發者確認容量與技術風險。Codex 或本次估算輸出沒有承諾權。

## 9. 重新估算觸發條件

發生以下任一項就必須更新估算：

1. Spike 完成，取得身分、授權、DST、Fallback、Backfill 與 Policy Race 決策。
2. 確認需要新增 Account／Authentication 或外部使用者目錄。
3. Migration 升級演練無法直接保留現有 SQLite 資料。
4. Provider 需要新的 SDK、認證、網路整合或不同冪等鍵。
5. 決定 Outbox 必須 Snapshot Assignee、Provider 或政策版本。
6. Quiet Hours 會改變人工重試既有可觀察行為。
7. 新增 Audit、監控、回復、資料清理、部署或 UAT。
8. 基準 Commit、套件版本或現有 HTTP Contract 改變。
9. 第一個 Vertical Slice 或 Spike 實際耗時落在其 O／P 範圍之外。
10. 開發者容量、每日有效工時或 Codex 可用條件改變。

外部等待時間變化應更新日曆承諾，但不一定改變工程小時估算。

## 10. 對三份單點輸出的評語

三個數字為 156、84、48 小時，相差 3.25 倍。這不能形成統計分布，也不應取平均；它只證明相同模型在被迫輸出單點時，會用不同隱藏假設補完需求。

### Run 01：156 小時

[原始輸出](D:/MySelf/AI-CleanCode/AI-CleanCode-API-Demo/docs/evidence/day-29/honest-estimation/runs/single-point-run-01/last-message.md:1)

- 三者中 Repository 證據最好：明確指出 `EnsureCreated`、全域單一 Provider、DST、三條路徑與測試。
- 也有包含 Production-ready 收尾，並明說不是承諾。
- 但仍隱藏 Assignee Key、授權、Fallback 失敗分類、Backfill、Policy Snapshot 等決策。
- 156 小時落在本次 O 與 M 之間；只有在多項未知採有利答案時才合理，不能稱為一般承諾。

### Run 02：84 小時

[原始輸出](D:/MySelf/AI-CleanCode/AI-CleanCode-API-Demo/docs/evidence/day-29/honest-estimation/runs/single-point-run-02/last-message.md:1)

- 工作流拆解完整，也有指出 Provider 切換及政策更新風險。
- 「已納入 Codex 協作效益」沒有任何實際校準資料或倍率依據，是隱藏的樂觀假設。
- 12 小時處理無 Migration 基礎的升級，18 小時覆蓋全部測試，對目前未知矩陣偏窄。
- 使用 Skill 不會自動增加估算證據強度。

### Run 03：48 小時

[原始輸出](D:/MySelf/AI-CleanCode/AI-CleanCode-API-Demo/docs/evidence/day-29/honest-estimation/runs/single-point-run-03/last-message.md:1)

- 有辨識所有主要名詞，也明說不能直接承諾。
- 精密度明顯超過證據：7 小時同時完成 Migration 與既有資料、9 小時完成四類測試及並行回歸、4 小時完成所有 Gate 與修正。
- 幾乎只能在所有規則已定、Migration 無摩擦、Provider 不需改 Port、測試一次通過的理想情境成立。
- 低於本次最佳情境，主要不是程式碼大小問題，而是沒有為決策、升級演練與交互風險留下足夠容量。

共同問題：

- 都是被 Prompt 強迫產生的精確單點，不是由歷史實績校準。
- 都沒有完整 Assumption Log、Spike 停止條件與重新估算觸發條件。
- 三者都正確區分了 Estimate 與 Commitment，這是可保留的部分。
- Experiment 本身沒有實作，因此無法知道哪一個更接近真實完工時間：[experiment-control.md](D:/MySelf/AI-CleanCode/AI-CleanCode-API-Demo/docs/evidence/day-29/honest-estimation/experiment-control.md:82)。

本次使用的 Skills：無。這是唯讀估算；`research` Skill 會要求在 Repository 產生 Markdown 成果，與「不得修改任何檔案」衝突，因此未套用。最終 Git 狀態仍是乾淨 detached HEAD，沒有檔案、Commit 或 Git 狀態變更。