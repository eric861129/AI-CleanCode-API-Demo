# Day 29 誠實估算實驗結果

## 結果摘要

同一個模型、同一個 Prompt、同一個 Commit 與三個獨立 Session，產生了三個不同的單點工時：

| Run | 單點估算 | 六小時有效工作日 | Agent 執行時間 | Output Tokens |
| --- | ---: | ---: | ---: | ---: |
| `single-point-run-01` | 156.0 小時 | 26 日 | 119.440 秒 | 4,972 |
| `single-point-run-02` | 84.0 小時 | 14 日 | 188.333 秒 | 5,716 |
| `single-point-run-03` | 48.0 小時 | 8 日 | 149.690 秒 | 4,420 |

- 三次 Prompt SHA-256 都是 `aa2dfe7863cebfa58b2e26c78d0aa9a04b729ad141fa62d87e4b37f9dafa3aef`。
- 最大值是最小值的 3.25 倍。
- 三個 Run 都以 `65e68e7977dec0284cd9450d1a82a0f38c448db0` 開始與結束，工作樹維持乾淨。
- 三個 Run 都辨識到需求跨 API、EF Core、Provider、Outbox、並行與測試，也都說單點不能直接承諾。
- 三個 Run 對同一批未知採用不同隱藏假設，因此數字不能取平均後宣稱更可靠。

Agent 執行秒數與 Token 只描述這次估算 Session 的活動量，不等於功能交付速度，也不能用來判斷哪個工時更準。

## 三份單點的主要差異

### 156.0 小時

- 對 `EnsureCreated` 轉 Migration、動態 Provider、DST、並行測試與收尾保留較多工時。
- 仍沒有先確認 Assignee Key、授權、Fallback 失敗分類、Policy Snapshot 與舊資料規則。
- 數字較大不代表較準，只表示它替未知預留了較多容量。

### 84.0 小時

- 工作拆解完整，但寫了「已納入 Codex 協作效益」，沒有提供可換算的歷史倍率。
- Provider 切換與測試時數比 156 小時版本窄。
- 它有指出政策更新與既有 Outbox 的效力仍未確認，卻仍被 Prompt 要求交出單點。

### 48.0 小時

- 同樣辨識主要工作，但假設 Migration、Provider、四類測試與完整 Gate 都能快速一次完成。
- 只給 Migration 與既有資料 7 小時、四類測試 9 小時、收尾 4 小時。
- 在規格尚未確認前，小數點後一位只讓數字顯示得更細，沒有增加可支持它的證據。

## Repository 結構化估算輸出

結構化 Session 花費 566.164 秒，輸出一份含 Repository 事實、需求拆解、Assumption Log、Risk Breakdown、Spike、三種情境與重新估算條件的報告。執行時間與 Token 是 Session 活動紀錄，不能證明這份輸出更準。

| 情境 | 工程時數 | 六小時有效工作日 | 能否當作統計機率 |
| --- | ---: | ---: | --- |
| 最佳 | 128 | 約 21～22 日 | 否 |
| 一般 | 224 | 約 37～38 日 | 否 |
| 較差 | 372 | 62 日 | 否 |

這是 Agent 提出的情境模型，不是 P50／P80，也不是經過實際工時校準的範圍。Repository 沒有相似功能的實際交付分布、團隊 Velocity、人工 Review 時間或跨團隊等待資料，不能替三個點加上統計機率，也不能判定 224 小時較接近真實結果。

結構化報告另外提出 30 小時 Spike：

1. 確認 Assignee Key、授權與政策 API 的安全邊界。
2. 定義 Quiet Hours、DST、Fallback、Attempt、Idempotency Key 與 Policy Race。
3. 演練從 `EnsureCreated` 轉 Migration 的資料保留、Backfill 與回復路徑。

這 30 小時只有在 User 選擇它作為風險預算時，才能成為探索上限。現有證據沒有證明 30 小時是最佳值，也不支持報告裡各子項的精確工時分配；外部決策等待仍需另外記錄。

## 獨立覆核結果

獨立 Reviewer 花費 357.739 秒。因為沒有新的實作結果，它沒有重算第四組工時；原始 `128／224／372` 仍保留在 Evidence 中，身分是待審查的 Agent 提案，不是 Reviewer 接受的準確區間。約 `130／220／370` 只用來降低算術精細度造成的誤導。

Reviewer 先指出，現有證據無法支持：

- 最佳、一般與較差情境的精確工時。
- 30 小時 Spike 內部的 `4／6／6／8／6` 小時分配。
- 224 小時比三份單點更接近實際結果。
- 128 或 372 對應任何可量化的機率。
- Codex 協作可換算成固定工時折扣。

覆核另外指出：

- Spike 的技術探索與等待決策仍混在一起。
- 測試時數可能與各工作流中的驗收活動重複計算。
- Review、驗證與一輪返工合併在同一工作流，退出條件不夠清楚。
- Policy API 的 Authentication／Authorization 尚未定義，不能泛稱完整 Production-ready。
- 主要 Provider 與備援 Provider 若一次呼叫超過一分鐘 Lease，可能被另一個 Dispatcher 重新 Claim。
- Overdue 與 Escalation 是否共享相同 Policy、Fallback 與 Attempt 定義仍待確認。
- Migration History Bootstrap、EF Design Package、回復與舊資料樣本尚未成為明確交付項。

因此可以接受的流程，不是承諾 224 小時或採信 130～370 小時，而是先由 User 決定願意支付多少探索預算，完成最高風險查證後重新估算。本系列作者選擇 30 小時作為上限；這是決策，不是實驗驗證出的最佳值。

## 目前可以與不可以說的話

可以說：

- 結構化 Session 在明列假設下提出約 130～370 小時的情境範圍，這份提案比單點更容易審查。
- 範圍對身分、授權、Fallback、Migration 與並行規則高度敏感。
- User 可以設定限時 Spike，完成後必須重新估算。

不可以說：

- 224 小時一定完成。
- 372 小時是 P80。
- 三份單點平均 96 小時，因此 96 小時比較準。
- 使用 Codex 一定能節省固定百分比工時。
- 本實驗已驗證估算準確率。
- 130～370 小時是經過實際資料校準的可信區間。
- 30 小時是實驗證明最準或最有效率的 Spike 長度。

## 重新估算觸發條件

- Assignee Key 與政策讀寫授權定案。
- Quiet Hours、DST、Fallback、Attempt、Idempotency Key 與 Policy Snapshot 定案。
- Migration／Backfill／回復演練完成或失敗。
- 新增 User／Account／Authentication／Authorization。
- 需要新的 Provider SDK、憑證或網路整合。
- Fallback 會跨過 Lease，需要續租或改變 Claim 模型。
- 新增 Audit、監控、正式資料清理、部署、UAT 或外部 Review。
- 基準 Commit、HTTP Contract、團隊容量或每日有效工時改變。
- Spike 或第一個 Vertical Slice 超出自己的最佳／較差情境。
