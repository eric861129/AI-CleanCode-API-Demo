# Day 27｜小週期與持續改進實驗規約

## 實驗問題

同一個 Codex Agent 從相同 Commit 完成相同的通知重試上限需求時，一次累積完整修改與分成三個可驗證 Checkpoint，會如何影響失敗發現時間、回退範圍、Commit 語意與最後的品質改善？

## 固定條件

- 起點：`day-25-harm-behavior-structure^{}`。
- Commit：`28758b4d9345e890e22a650d3bd7e38933982b42`。
- 模型：Codex GPT-5.6 Sol（high）。
- 兩條 Run 都在隔離 Worktree 執行。
- 兩條 Run 取得相同的完整功能需求、停止條件與最終 Gate。
- 不允許新增 NuGet 套件、Migration、Route、公開 JSON 欄位或外部服務。
- 主流程以相同 Oracle、受控 Mutation 與 Semantic Diff 重新驗證。

## 相同功能需求

為既有 Notification Outbox 加入可控制的通知重試上限：

- 新增 `NotificationRetry` 設定區段。
- `EnableExhaustion` 預設為 `false`，用來控制新行為是否啟用。
- `MaximumAttempts` 預設為 `3`；啟用新行為時必須大於零。
- Feature Toggle 關閉時，維持目前失敗後持續排程重試的行為。
- Feature Toggle 開啟後，Provider 回傳 `false` 或拋出非取消例外，而且本次累計嘗試次數大於或等於上限時，將 Outbox 狀態改為 `Exhausted`。
- 進入 `Exhausted` 時清除 Lease，不再安排下一次處理；後續掃描不得再次呼叫 Provider。
- Provider 成功 ACK 時仍標記為 `Sent`，即使本次已達上限。
- `OperationCanceledException` 維持既有取消語意，不得改成 `Exhausted`。
- 既有人工重送端點、HTTP Contract、SQLite Schema、冪等鍵與 lost ACK 行為保持不變。

## 唯一流程變因

### Big-batch Run

- 先完成全部 Production Code、Tests 與設定修改。
- 修改期間不得執行 Build、Test、Format 或 Commit。
- 全部編輯完成後才第一次執行完整 Gate。
- 修正最終 Gate 發現的問題後，建立一個功能 Commit。

### Small-cycle Run

- 一開始取得完整需求，不以逐步揭露需求製造資訊差異。
- Checkpoint 1：Options、Policy Decision 與純邏輯測試。
- Checkpoint 2：Dispatcher／Persistence 整合與行為測試。
- Checkpoint 3：設定驗證、語意穩定案例與必要清理。
- 每個 Checkpoint 都要執行適用的 Build、完整 Tests、Format，通過後才能 Commit。
- 失敗時只修正或回退目前 Checkpoint，不得順便改動已通過的無關部分。

## 第一層：小週期結果

分開記錄：

- 第一次紅燈出現在哪個階段。
- 紅燈發生時尚未 Commit 的檔案與行數。
- 每個 Commit 的單一語意與 Diff 大小。
- 可回退的最大修改面積。
- Gate 次數、工具呼叫與執行時間。
- Feature Toggle 的預設狀態與移除條件。

## 第二層：持續改進結果

兩條 Run 完成功能後，主流程再分別執行：

- 完整測試與固定 Host Oracle。
- Coverage 缺口檢查；若環境沒有可用工具，清楚標示未執行，不用測試數量代替。
- 受控 Mutation：重試上限等號邊界與 Feature Toggle 關閉行為。
- Semantic Diff：確認 HTTP Contract、SQLite Schema、取消、成功 ACK、lost ACK 與冪等鍵沒有漂移。
- 只針對本次觸及區域進行清理 Review。

## 判讀限制

- 兩條 Run 各執行一次，不能外推所有模型、Repository 或團隊。
- Token、工具呼叫與時間只描述本次 Session。
- Commit 較多不直接代表風險較低；每個 Checkpoint 必須具有可驗證語意。
- Coverage 只能指出執行範圍，Mutation 與 Oracle 也不能代表全部品質。
- Feature Toggle 必須有啟用目的與移除條件，不能因方便整合而永久保留。
