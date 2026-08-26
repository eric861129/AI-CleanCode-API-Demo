# 獨立覆核結論

校準報告可作為「Repository-informed 的情境估算」，但不能稱為已有歷史校準的估算模型。它適合拿來安排先行 Spike 與風險決策，不適合直接形成工期或日期承諾。

我保留原報告的 **128–372 工程小時、一般情境 224 小時**，原因是：

- O／M／P、30 小時 Spike、工作日換算及 3.25 倍差異均無算術錯誤。
- 沒有實作完成紀錄、歷史估算誤差分布或新速度資料，可以合理地把範圍調高、調低或縮窄。
- 本次找到的新風險仍落在原 W5 並行整合與 W6 測試範圍內，尚不足以量化成額外工時。

這是保留第三方提案，不代表我認可它的準確度。

## 一、重要主張分類

### Repository 已證實

| 主張 | 覆核結果 |
|---|---|
| 基準為 `65e68e7`、Tag `day-28-team-productivity`、detached HEAD | 已以唯讀 Git 查證。工作樹乾淨。 |
| `AGENTS.md` 所稱「只有 API 與測試」已過時 | 正確。Solution 實際有五個 Project，見 [AiCleanCode.sln](D:/MySelf/AI-CleanCode/day29-experiment/independent-review/AiCleanCode.sln:5)。 |
| 沒有穩定使用者身分模型 | 正確。`Assignee` 是可空、可重新指派的字串，見 [WorkItem.cs](D:/MySelf/AI-CleanCode/day29-experiment/independent-review/src/WorkItems.Api/Models/WorkItem.cs:33)。 |
| 沒有 Authentication／Authorization | 在現有 C# Source 與 Composition Root 中未找到相關設定。 |
| HTTP 與 Worker 共用 Processor，人工重試只重排 Outbox | 正確，不是三套獨立投遞實作。見 [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/day29-experiment/independent-review/src/WorkItems.Api/UseCases/OverdueProcessing/OverdueWorkItemProcessor.cs:44) 與 [EfCoreOverdueNotificationRetryScheduler.cs](D:/MySelf/AI-CleanCode/day29-experiment/independent-review/src/WorkItems.Api/Persistence/EfCoreOverdueNotificationRetryScheduler.cs:15)。 |
| Dispatcher Claim 時先增加 `AttemptCount`，再讀 WorkItem 並呼叫 Provider | 正確，見 [EfCoreNotificationOutboxDispatcher.cs](D:/MySelf/AI-CleanCode/day29-experiment/independent-review/src/WorkItems.Api/Persistence/EfCoreNotificationOutboxDispatcher.cs:35)。 |
| 重試上限目前是全站設定，預設不啟用 Exhaustion | 正確，見 [NotificationRetryOptions.cs](D:/MySelf/AI-CleanCode/day29-experiment/independent-review/src/WorkItems.Api/NotificationRetryOptions.cs:13)。 |
| 有三個 Provider Adapter，但啟動後全站只解析一個 | 正確，見 [Program.cs](D:/MySelf/AI-CleanCode/day29-experiment/independent-review/src/WorkItems.Api/Program.cs:20)。 |
| Sender 只能回傳 `bool`，無法分類失敗原因 | 正確，見 [IWorkItemNotificationSender.cs](D:/MySelf/AI-CleanCode/day29-experiment/independent-review/src/WorkItems.Api/UseCases/NotificationDelivery/IWorkItemNotificationSender.cs:21)。 |
| 沒有 Migration 基礎 | 正確。啟動使用 `EnsureCreatedAsync`，沒有 Migration、ModelSnapshot 或 EF Design Package，見 [Program.cs](D:/MySelf/AI-CleanCode/day29-experiment/independent-review/src/WorkItems.Api/Program.cs:97)。 |
| 基準曾有 113 項測試通過 | 公開證據如此記錄，但本次沒有重跑，見 [repository-baseline.md](D:/MySelf/AI-CleanCode/AI-CleanCode-API-Demo/docs/evidence/day-29/honest-estimation/repository-baseline.md:8)。 |

### 合理推論

- Quiet Hours 若在 Claim 後判定，可能在沒有呼叫 Provider 時消耗一次 Attempt。這是由現有執行順序推得，不是現有產品行為。
- 若 Fallback 只適用特定失敗，現有 `bool` Sender 很可能需要改成較豐富的結果型別。
- Migration、Fallback／Idempotency、Policy／Lease 競爭是主要不確定來源。
- W0→W1/W2/W4→W3/W5→W6→W7 大致是合理的技術順序。
- 48、84、156 小時差異很大，說明強迫單點輸出沒有穩定性；但「差異完全由隱藏假設造成」仍是推論，不是實驗直接證明的因果。
- Repository 現況的查證信心高；總工時只能給低至中等的工程判斷信心。

### 目前沒有依據

- W0–W7 每一項的精確 O／M／P 工時。
- 30 小時 Spike 各子項的 4／6／6／8／6 小時分配。
- 224 小時比 156、84、48 更接近實際完工時間。
- 128 小時是可重現的最佳情境、372 小時能涵蓋某個固定比例的結果。
- 「156 小時只有多項未知採有利答案才成立」的精確門檻。
- 「低到中信心」若被解讀成量化機率。
- Codex 能帶來多少效率改善。報告沒有套倍率是正確作法。

實驗控制本身已明定沒有實作，因此不能測量準確率，見 [experiment-control.md](D:/MySelf/AI-CleanCode/AI-CleanCode-API-Demo/docs/evidence/day-29/honest-estimation/experiment-control.md:80)。

## 二、遺漏、重複與相依問題

沒有發現能確定的重複計價，但有三處邊界不夠清楚：

1. W0 的 SQLite 升級演練與 W2 的「需舊庫升級演練」可能重疊。應說明 W0 是拋棄式可行性驗證，W2 是 Production Migration 與正式驗收。
2. W1–W5 的驗收欄已列出各類測試，W6 又集中計算全部自動化測試。報告雖稱前者只是局部檢查，但沒有定義「測試程式撰寫」究竟計在哪一桶。
3. W6 測試與 W7「完整驗證、返工」可能重疊。合理分法應是 W6 建立測試，W7 只執行完整 Gate；因 Gate 失敗造成的修正則另列返工。

尚未充分呈現的工作／未知：

- W0 寫「無依賴」並不精確。它沒有技術前置工作，但依賴 Product、Security、Provider Owner 與資料升級規則的決策輸入。
- Policy API 的安全姿態未定。若「不新增 Authentication」代表公開提供更新 API，不能只靠實驗中的 Review-ready 定義稱為一般意義的 Production-ready。
- 既有 Lease 固定為一分鐘；主 Provider 加備援 Provider 可能使一次投遞跨過 Lease 到期時間，導致另一個 Dispatcher 重新 Claim。這個「Fallback 跨 Lease」情境未明列。
- Overdue 與 Escalation 兩種通知是否都使用相同政策、Fallback 與 Attempt 定義，驗收矩陣沒有明列。
- Migration 需要的 EF Design Package、Migration History Bootstrap、回復驗收與舊資料樣本取得，雖部分出現在風險文字中，尚未成為明確交付項。
- 外部等待包含規則決策、Security Review、Provider 契約確認、既有資料取得與 PR Review。報告正確地排除這些等待，但因此不能把工程工作日換算成日曆日期。

## 三、工作階段是否清楚分開

| 階段 | 判定 |
|---|---|
| Spike | 有獨立 W0，但「技術探索」與「等待他人決策」仍混在一起。 |
| Implementation | W1–W5 分開，整體清楚。 |
| 測試 | W6 獨立，但與 W1–W5 驗收活動的計價邊界不夠明確。 |
| Review | 不清楚；與驗證、返工合併在 W7。 |
| 返工 | 不清楚；只寫「一輪有界修正」，沒有定義容量或退出條件。 |
| 部署 | 清楚排除。 |
| 正式 UAT | 清楚排除。 |
| 外部 Reviewer 等待 | 清楚排除，但必須另做日曆排程。 |

因此第 4 項只能評為「部分通過」。

## 四、精密度、準確度與機率

算術均正確：

- O：128 小時，約 21.33 個有效工作日。
- M：224 小時，約 37.33 個有效工作日。
- P：372 小時，62 個有效工作日。
- Spike：30 小時。
- 156／48＝3.25。

報告也明確否認 P50／P80，沒有捏造統計機率，這一點通過。

問題在呈現方式：每個工作流使用整數小時、最後得到 128／224／372，看起來比證據實際能支持的程度精細。報告雖註明「不表示小時級精確度」，已降低誤導，但決策時仍應把它讀成約 **130／220／370 小時的情境模型**，不能把 224 當成期望值或最可能完工點。

## 五、Estimate 與 Commitment

這部分分得清楚，通過。

[校準報告](D:/MySelf/AI-CleanCode/AI-CleanCode-API-Demo/docs/evidence/day-29/honest-estimation/runs/calibrated-estimate/last-message.md:214)已明確說明：

- 224 小時不是保證。
- 目前不能承諾日期。
- 部署、UAT、外部 Review 等待不在估算內。
- Codex 沒有交付承諾權。

需要再補一句：**30 小時 Spike 也只是探索預算上限，不保證在 30 小時內取得所有外部決策。**

# 最終 Estimation Packet

## 目前範圍

保留原情境範圍：

- 最佳：128 工程小時。
- 一般：224 工程小時。
- 較差：372 工程小時。
- 單人、每日六小時有效工程時間、不假設平行開發。
- 包含 Spike、政策與時間規則、EF Migration／Backfill、API、主備 Provider、共用 Dispatcher 整合、四類測試、本機 Gate、自審及一輪有界返工。
- 不包含部署、正式 UAT、外部等待、新身分／Authentication 系統、新真實 Provider、監控平台、Audit、營運 Runbook 與正式資料人工清理。

建議目前只核准 **30 小時 Spike timebox**，不要核准 224 小時或交付日期承諾。

## 主要假設

- 現有 `Assignee` 字串足以作為政策 Key。
- 不新增 User／Account／Authentication。
- Provider 只從現有三個 Adapter 選擇。
- Dispatch 使用當下 Assignee 與當下政策，不保存 Policy Snapshot。
- Quiet Hours 延後投遞但不消耗 Attempt。
- 一次 Claim 內如何計算主要／備援呼叫，會在 Spike 定義。
- 現有 HTTP、Outbox、Lease、Concurrency Token 與 Idempotency Key 外部語意不變。
- Review 僅包含開發者自審及一輪本機返工，不含獨立 Reviewer 等待。

## 最先查證的三件事

1. **Assignee Key 與存取權限**：穩定識別、大小寫、重新指派、未指派資料，以及誰能讀寫政策。
2. **完整投遞狀態機**：Fallback 失敗分類、Attempt 定義、Idempotency Key、Quiet Hours、Policy 版本與一分鐘 Lease 到期競爭。
3. **舊 SQLite 升級路徑**：Migration History Bootstrap、Backfill 預設、資料保留、重跑、回復與既有資料樣本。

## 重新估算條件

- 上述三項完成決策或 Spike 到期。
- 必須新增身分、Authentication／Authorization 或外部使用者目錄。
- 需要新的 Provider SDK、憑證、網路整合或不同冪等鍵。
- Migration 無法直接保留現有資料，或需要 DBA／人工清理。
- Outbox 必須 Snapshot Assignee、Provider 或政策版本。
- Fallback 可能跨 Lease，必須增加續租或改變 Claim 模型。
- Quiet Hours 改變人工重試的既有 HTTP 可觀察行為。
- 新增 Audit、監控、回復、部署、UAT 或外部 Review。
- Spike 或第一個 Vertical Slice 實際工時超出其 O／P。
- 基準 Commit、外部契約、容量或每日有效工時改變。

## 現在不可承諾

- 128、224 或 372 小時的完成機率。
- P50、P80 或任何統計信心水準。
- 224 小時一定完成。
- 日曆完工日或交付週數。
- 安全的政策更新 API，除非授權模式已定案。
- Fallback 的 exactly-once 或不重複外部效果。
- 舊資料一定可無損升級。
- 部署、正式 UAT、外部 Review 或跨團隊等待時間。
- 本估算的準確率。

全程只做唯讀查證，沒有修改檔案、建立 Commit 或執行 Git 寫入操作。使用的 Skills：**無**。