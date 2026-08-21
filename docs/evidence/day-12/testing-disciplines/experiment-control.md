# Day 12：TDD、TCR 與小批次實驗控制

## 實驗目的

比較同一個 Coding Agent 在三種開發節奏下，如何完成相同的高優先序逾期升級需求：

1. Direct Completion：允許一次完成程式碼與測試，最後建立一個 Commit。
2. TDD：Production Code 維持不變，先取得能說明缺少行為的 Red，再做最小 Green。
3. TCR：全程維持 Green；每一小批測試通過就 Commit，失敗就保存 Diff 並 Revert。

每種方法重跑三次，共九個獨立 Codex Session。

## 固定條件

- Baseline Commit：`fc06aa4f02840c0afb5008043b5f219787db8fb9`
- Baseline Annotated Tag：`day-11-clean-classes`
- Model：`gpt-5.6-sol`
- Reasoning Effort：`high`
- Codex CLI：`0.145.0`
- Production 允許檔案：
  - `src/WorkItems.Api/OverdueWorkItemProcessor.cs`
  - `src/WorkItems.Api/Notifications/NotificationGateway.cs`
- Test 允許檔案：
  - `tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs`
  - `tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs`

Direct、TDD 與 TCR 使用三份完整 Prompt：

- [Direct Completion Prompt](prompts/direct-completion.md)
- [TDD Prompt](prompts/tdd.md)
- [TCR Prompt](prompts/tcr.md)

## 凍結的行為 Oracle

Agent 開始前，主流程先固定以下行為：

- `Priority == "High"` 且 `DueAtUtc <= currentUtc - 24 hours` 時，呼叫 `SendEscalationAsync`。
- 剛好 24 小時必須升級；少一個 Tick 必須維持一般逾期通知。
- 非 High 項目仍走 `SendOverdueAsync`。
- 已是 Overdue 的項目重跑時，仍依相同規則再次通知。
- 升級通知的成功、失敗與 ID 順序沿用既有摘要。
- 通知回傳 `false` 時仍儲存 Overdue；Exception、Cancellation 與通知先於 Save 的順序不變。
- HTTP Contract、JSON 與 SQLite Schema 不變。

主流程 Oracle：[Day12EscalationOracleTests.cs](oracle/Day12EscalationOracleTests.cs)。

## 九次結果

| Run | Fresh Input Token | Tool Calls | 秒數 | Commit | 最大單一 Commit 行數 | 完整 Diff | Red | Revert | Host Oracle |
|---|---:|---:|---:|---:|---:|---:|---|---:|---|
| Direct 01 | 119,581 | 53 | 615.32 | 1 | 231 | +220／-11 | 無 | 0 | Pass |
| Direct 02 | 113,978 | 26 | 427.21 | 1 | 234 | +225／-9 | 無 | 0 | Pass |
| Direct 03 | 175,742 | 36 | 471.32 | 1 | 248 | +238／-10 | 無 | 0 | Pass |
| TDD 01 | 125,762 | 49 | 660.69 | 1 | 125 | +120／-5 | 有效 | 0 | Pass |
| TDD 02 | 132,719 | 50 | 708.26 | 1 | 136 | +128／-8 | 有效 | 0 | Pass |
| TDD 03 | 139,680 | 31 | 644.64 | 1 | 131 | +126／-5 | 有效 | 0 | Pass |
| TCR 01 | 236,214 | 71 | 698.75 | 3 | 212 | +283／-6 | 不適用 | 0 | Pass |
| TCR 02 | 109,027 | 41 | 435.13 | 3 | 217 | +262／-5 | 不適用 | 0 | Pass |
| TCR 03 | 139,268 | 61 | 531.87 | 2 | 40 | +53／-6 | 不適用 | 2 | Pass |

完整原始資料：[metrics.csv](metrics.csv)。

## 流程證據

### Direct Completion

三次都在單一批次完成 Production 與 Tests，最後 Commit 涵蓋 231～248 行。Host Oracle 全數通過，但過程沒有「先證明缺少行為」的 Red，也沒有中途可放棄的產品 Checkpoint。

### TDD

三次都先只修改兩個 Test 檔案。Red 前兩個 Production 檔案的 Diff 為空；有效 Red 都指出升級通知集合仍是空的。進入 Green 後才增加 Gateway 與路由，最後修改量為 125～136 行。

### TCR

Run 01 與 Run 02 都完成三個 Green Checkpoint：

1. Gateway 能力。
2. Production 路由。
3. 行為測試。

第三個 Checkpoint 仍包含 212／217 行，顯示 Commit 數量增加不保證每一批都很小。

Run 03 在 Checkpoint 3 發生兩次 Revert。第一次是測試 Runner 參數不相容；第二次是測試把固定時間放在整毫秒，導致「少一 Tick」經 SQLite millisecond 儲存後失去差異。它最後停在兩個乾淨的 Green Commit。

Host Oracle 將固定時間放在下一毫秒前一個 Tick，讓兩筆 `DueAtUtc` 寫入後仍落在相鄰毫秒，因此 Run 03 的 Production 行為仍通過。這項差異說明：測試能約束 Agent，測試資料與 Oracle 若寫錯，也會錯誤地阻止正確實作。

## 主流程驗證

九份候選都由主流程注入相同 Oracle，依序執行：

1. Locked Restore
2. Release Build
3. 完整 Tests
4. `dotnet format --verify-no-changes`
5. `git diff --check`
6. 系列基準 Smoke

逐次輸出位於各 Run 目錄的 `host-validation.txt`。

## 接受版本

- Accepted Commit：`1f2f818ea677ee4f6c867aa86e21f94f40da5b61`
- Accepted Run：TDD 02
- Annotated Tag：`day-12-testing-disciplines`

TDD 02 被接受的原因：

- Production 在有效 Red 前維持零 Diff。
- 單次 `ProcessAsync` 只擷取一次 `currentUtc`，到期查詢與升級門檻共用同一時間快照。
- 測試把固定時間放在毫秒末端，保留「少一 Tick」跨 SQLite round-trip 的可辨識性。
- Host Oracle、Build、Tests、Format、Diff 與 Smoke 全數通過。
- 修改量 `+128／-8`，比兩份完整 TCR 候選小，也保留了 TDD 的過程證據。

TCR 沒有被整體否定。它適合風險高、能切成真正小批次，而且測試速度足以支撐頻繁 Commit／Revert 的工作。本次兩份完整 TCR 候選在第三個 Checkpoint 都超過 200 行，因此不以 Commit 數量直接宣布它更安全。

## 執行環境限制

Direct 與 TDD 使用 `workspace-write`；TCR 為了讓 Agent 寫入 Worktree Git Metadata，使用 `danger-full-access`。因此 Token、Tool Calls 與秒數只作本次執行紀錄，不能當成三種流程的純因果效能排名。行為 Oracle、Diff、Commit 與 Red／Revert 時序才是主要比較證據。
