# Day 27｜小週期與持續改進實驗結果

## 相同功能需求

兩條流程都從 `28758b4d...` 開始，替 Notification Outbox 加入預設關閉的重試耗盡機制：

- `EnableExhaustion` 預設為 `false`；
- `MaximumAttempts` 預設為 `3`，開啟功能時必須大於零；
- Provider 回傳 `false` 或非取消例外，而且累計嘗試次數已達上限時，保存為 `Exhausted`、清除 Lease，後續掃描不得再呼叫 Provider；
- 上限那次收到成功 ACK，仍必須保存為 `Sent`；
- 取消、HTTP Contract、SQLite Schema、Lost ACK、冪等鍵與人工重送行為不得改變。

唯一刻意改變的是整合節奏。

## 單次大批整合：第一次完整 Gate 就通過

大批整合候選先完成所有 Production Code 與 Tests，再第一次執行完整 Gate。結果為：

- Release Build：0 warning、0 error；
- Tests：103 成功、0 失敗、0 略過；
- Format：通過；
- Commit：`83cbfdbf...`；
- Diff：8 files，`+337/-19`。

這份候選沒有出現產品 Red。它證明一次完成並不必然失控；當 Agent 已經理解既有 Outbox、Lease、取消與 Lost ACK 語意時，大批整合也可能一次全綠。

代價是第一個可回退座標直到 337 行新增、19 行刪除都完成後才出現。如果最後一項整合測試失敗，Reviewer 面對的是整批差異，而不是已縮小的 Checkpoint。

## 三個小週期：每個紅燈在回答不同問題

### Checkpoint 1：先固定重試決策

Agent 先新增 Policy 測試，第一個 Red 是編譯失敗：Repository 當時還沒有 `NotificationRetryOptions`、`MarkExhausted` 與包含累計次數的新決策介面。

Production Code 加入後，又出現第二個編譯 Red：Dispatcher 仍呼叫舊方法簽章。Agent 沒有順便改完整 Dispatcher，而是暫時保留相容多載，讓 Checkpoint 1 能獨立 Build、Test 與 Commit。

- Gate：95 成功、0 失敗、0 略過；Build／Format 通過。
- Commit：`985382ab...`。
- 範圍：4 files，`+108/-15`。

這個 Checkpoint 固定的是「失敗達上限要選擇 `MarkExhausted`」的純決策，尚未宣稱資料庫流程已完成。

### Checkpoint 2：把決策接進 Dispatcher 與 Persistence

Agent 先寫整合測試：Provider 第一次失敗後，第二次掃描的通知嘗試應為 0。測試真的執行後得到：

```text
Expected: 0
Actual:   1
```

這個 Red 很精準：Policy 已會回答 `MarkExhausted`，Dispatcher 卻還沒使用新決策，所以 Provider 被呼叫第二次。

完成接線後，候選會保存 `Exhausted`、清除 Lease，並保留例外與取消語意。

- Gate：97 成功、0 失敗、0 略過；Build／Format 通過。
- Commit：`8be89e3...`。
- 範圍：4 files，`+130/-18`。

### Checkpoint 3：保護 Toggle、成功 ACK 與設定錯誤

最後一個 Checkpoint 沒有再改主要 Dispatcher 流程，而是補上：

- Toggle 預設關閉時，超過三次仍可繼續重試；
- 上限那次 ACK 成功仍保存為 `Sent`；
- Options 預設值；
- 開啟功能但上限不合法時，應在啟動驗證中失敗；
- `appsettings.json` 的預設設定。

- Gate：101 成功、0 失敗、0 略過；Build／Format 通過。
- Commit：`f58ab96...`。
- 範圍：3 files，`+112/-0`。

三個 Checkpoint 合計 9 files，`+343/-26`。行數與大批整合非常接近，小週期的主要差異不是 Code 變少，而是風險被切成三個能各自驗證與回退的決策座標。

## 主流程用相同 Oracle 重跑兩份候選

Agent 自己寫的測試不能成為唯一判定來源。主流程額外固定三項 Oracle：

1. 開啟 Toggle、第一次失敗即達上限時，狀態變成 `Exhausted`，後續不再呼叫 Provider；
2. 上限那次成功 ACK，狀態仍為 `Sent`；
3. Toggle 關閉時，達上限後維持 `Pending`。

| 候選 | Agent 候選原有測試 | 加入 3 項 Host Oracle 後 | Release Build | Format | Smoke |
| --- | ---: | ---: | --- | --- | --- |
| 單次大批整合 | 103／103 | 106／106 | 0 warning、0 error | 通過 | 首次 2／2，重跑 0／0 |
| 三個小週期 | 101／101 | 104／104 | 0 warning、0 error | 通過 | 首次 2／2，重跑 0／0 |

106 與 104 不能直接比較品質。兩位 Agent 選擇的 Theory 拆法與測試案例數量不同，所以主流程看的是相同 Oracle、Coverage、Mutation 與保護邊界，而不是總數較大者獲勝。

## 持續改進 Gate：Coverage、Mutation 與 Semantic Stability

### Coverage

兩份候選的 `NotificationRetryOptions`、`NotificationDispatchPolicy` 與 `EfCoreNotificationOutboxDispatcher` 都回報 100% Line／Branch Coverage。整體 Repository Coverage 約 84%，不應拿來宣稱所有需求都已驗證；Coverage 只告訴我們哪些程式路徑被執行，不能單獨判斷 Assert 是否正確。

### Mutation Probe

主流程分別對兩份候選做兩項受控破壞：

1. 將 `attemptCount >= MaximumAttempts` 改成 `>`；
2. 將 `EnableExhaustion` 判斷反向。

四次 Probe 都得到預期 Red。第一項會讓「剛好等於上限」錯誤地繼續重試；第二項會讓開關語意顛倒。原始 Code 還原後，兩份候選的 Policy 測試都重新全綠。

### Semantic Stability

Controller、HTTP Contracts、DbContext、WorkItem、NotificationOutbox 與人工重送 Scheduler 的 Git Blob SHA，在起點與兩份候選完全相同。Smoke 也確認既有逾期 API 首次處理 2 筆、重跑為 0，沒有因內部重試上限而偷偷改變 HTTP 回答或原本的重複通知防線。

## 成本比較

| 指標 | 單次大批整合 | 三個小週期 | 解讀 |
| --- | ---: | ---: | --- |
| 執行時間 | 422.911 秒 | 922.326 秒 | 小週期約 2.18 倍 |
| Command Tool Call | 18 | 54 | 小週期為 3 倍 |
| File Change Batch | 3 | 9 | 對應多次 Red／Green／Checkpoint |
| Fresh Input Token | 103,770 | 138,840 | 小週期多約 34% |
| Cached Input Token | 1,747,968 | 4,445,440 | 多次重讀 Repository 與輸出 |
| Output Token | 16,599 | 24,217 | 小週期多約 46% |
| Reasoning Token | 6,431 | 9,900 | 多次判斷停止點與相容性 |

小週期沒有節省 Token，這次反而更貴。它買到的是較早的錯誤定位、較小的未驗證範圍與三個可回退座標。對通知 Provider、狀態轉換與 Persistence 這類高風險需求，我願意支付這個成本；如果只是低風險、局部且一次可驗收的修改，大批整合可能更有效率。

## 為什麼接受小週期版本

我接受 `f58ab96...`，不是因為「三個 Commit 一定比一個 Commit 專業」，而是本需求同時碰到外部副作用、持久化狀態、錯誤路徑與漸進啟用：

- Checkpoint 1 能單獨驗證純決策；
- Checkpoint 2 才接入資料庫與 Provider；
- Checkpoint 3 專門保護 Toggle 與回歸語意；
- 任一層出問題，都有明確的上一個 Green Commit；
- 最終 Policy 自己持有 Retry Options，Dispatcher 只提供 `acknowledged` 與 `attemptCount`，不必同時理解設定來源。

大批整合版本仍是合理候選。若需求局部、回退容易、沒有 Schema／權限／金流／並行／外部副作用，而且完整 Gate 足夠快，我會考慮一次完成，以免把流程成本放大三倍。

## Feature Toggle 何時移除

Toggle 不是永久架構。滿足以下條件後，應建立獨立清理需求：

1. 所有目標環境都已開啟；
2. `Exhausted` 有監控、告警與人工處理方式；
3. 觀察期沒有需要回退；
4. 人工重送是否允許重新啟動 `Exhausted` 已有明確規則；
5. 移除 Toggle 的 Semantic Stability 與 Mutation Gate 仍通過。

屆時刪除舊分支與設定，才能避免 Toggle 從風險控制工具變成永久分支債務。
