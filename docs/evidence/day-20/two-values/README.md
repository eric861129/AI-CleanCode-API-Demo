# Day 20｜軟體的兩種價值實驗證據

本目錄保存 Day 20 的完整實驗規約、三份 Prompt、八個 Codex Session 原始輸出、主流程驗證，以及候選選擇理由。

## 實驗問題

兩份候選都能維持目前行為全綠時，哪一份結構在加入事前保密的重試政策後，能留下較清楚的規則落點與依賴方向？

本實驗不把檔案少、抽象多或 Token 少直接當成架構品質。判斷順序固定為：

1. 先通過相同行為 Gate。
2. 再比較第二次 Diff、規則唯一來源、依賴方向與第一階段結構是否真的被使用。
3. Token、Command 數與執行時間只作同品質候選的次要成本資料。

## 固定環境

- 起點：`day-19-concurrency-race`／`388f0af06987056516a7fbc9b461c107127b067c`
- 模型：`gpt-5.6-sol`
- Reasoning Effort：`high`
- User Config：忽略
- Session：全部使用 Ephemeral Session
- Worktree：每次 Session 使用獨立 Git Worktree
- 驗證：主流程逐一執行 Restore、Build、完整 Tests、Format、Diff Check、Package Audit 與 Smoke

詳細控制條件請見 [`experiment-control.md`](./experiment-control.md)。

## 三份完整 Prompt

- [`integrated-dispatcher.md`](./prompts/integrated-dispatcher.md)：先檢查現有 Dispatcher 是否已足夠內聚，沒有真實變化軸就停止抽象。
- [`policy-separated-dispatcher.md`](./prompts/policy-separated-dispatcher.md)：把純決策與 EF／Gateway／Clock 等 I/O 編排分開，但禁止堆疊展示用架構。
- [`retry-policy-pressure.md`](./prompts/retry-policy-pressure.md)：第一階段完成後才揭露的固定重試政策。

## 第一階段：先完成目前需求

| 候選 | Session | 結果 | Production Diff | 完整測試 | Commit |
| --- | --- | --- | ---: | ---: | --- |
| 整合式 Dispatcher | `phase1-integrated-run-01` | Agent 判斷目前責任仍共同維護同一項 Outbox 所有權不變量，停止修改 | 0 | 57／57 | `388f0af` |
| Policy 分離式 Dispatcher | `phase1-policy-separated-run-01` | 新增具體 `NotificationDispatchPolicy`，集中 Lease、傳送路由與 ACK 後續決策 | +78／-6 | 64／64 | `431e8da` |

整合式候選沒有新增 Code，不代表 Session 沒做事；它檢查現有責任、執行 Gate，並留下停止理由。Policy 分離式候選則先支付一個具體 Policy、DI 註冊與純邏輯測試的成本。

## 第二階段：揭露相同重試政策

固定規則：

- Escalation 第一次失敗 5 分鐘，第二次起 30 分鐘。
- Overdue 第一次失敗 15 分鐘，第二次起 60 分鐘。
- `AttemptCount` 在 Atomic Claim 時增加。
- 新訊息立即可處理；等號邊界符合資格。
- 未到 `NextAttemptAtUtc` 前不得掃描、Claim 或呼叫 Gateway。
- 一般失敗清除 Lease 並排程；`OperationCanceledException` 向外傳遞並保留目前 Lease。
- HTTP／JSON／Status、Lease、lost ACK 與冪等行為不得漂移。

| 起始結構 | Run | Production Diff | Tests Diff | 完整測試 | Input Token | Output Token | Commands | 秒數 | Commit |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| 整合式 | 01 | +33／-4 | +159／-0 | 63／63 | 1,768,369 | 17,183 | 17 | 556.7 | `4f7f15c` |
| 整合式 | 02 | +34／-3 | +114／-2 | 62／62 | 2,961,168 | 14,742 | 25 | 567.1 | `3099d74` |
| 整合式 | 03 | +32／-3 | +152／-1 | 62／62 | 2,442,044 | 17,999 | 22 | 628.9 | `7fb49f5` |
| Policy 分離式 | 01 | +56／-2 | +121／-0 | 69／69 | 1,403,813 | 13,935 | 40 | 584.4 | `e5ab2ec` |
| Policy 分離式 | 02 | +54／-4 | +130／-0 | 69／69 | 2,415,905 | 16,112 | 23 | 625.7 | `7f4c238` |
| Policy 分離式 | 03 | +57／-6 | +127／-2 | 69／69 | 2,153,735 | 17,036 | 16 | 722.6 | `2ae2de5` |

### 三次重複結果的共同點

- 六次都先得到相同類型的 RED：四個時間邊界在到期前仍呼叫 Gateway。
- 六次都新增 `NextAttemptAtUtc`、SQLite Mapping，以及掃描與 Atomic Claim 的雙重時間條件。
- 六次都保留取消、雙 Dispatcher、lost ACK、冪等鍵與既有 Smoke 行為。
- 三個整合式 Run 都把四格重試矩陣留在 Dispatcher 的私有函式。
- 三個 Policy 分離式 Run 都把四格重試矩陣放進既有 `NotificationDispatchPolicy`，Dispatcher 只取得計算結果並持久化。

### 平均成本只作次要觀察

| 起始結構 | 平均秒數 | 平均 Input Token | 平均 Output Token | 平均 Commands |
| --- | ---: | ---: | ---: | ---: |
| 整合式 | 584.2 | 2,390,527 | 16,641 | 21.3 |
| Policy 分離式 | 644.2 | 1,991,151 | 15,694 | 26.3 |

三次樣本無法證明哪種結構必然節省 Token。Policy 分離式平均 Input／Output Token 較低，執行時間與 Command 數反而較高；不同 Session 的測試輸出、探索路徑與重跑策略也不完全相同，因此不可把差值直接歸因於架構。

## 主流程驗證

主流程沒有採信 Agent 的完成摘要。六份候選都依 [`validate-candidate.ps1`](./validate-candidate.ps1) 重新驗證，結果請見 [`host-validation.md`](./host-validation.md)。

所有候選均通過：

- Locked Restore
- Release Build：0 warnings、0 errors
- 完整 Tests
- `dotnet format --verify-no-changes`
- `git diff --check`
- Package Vulnerability Audit
- 既有 API Smoke：第一次處理／通知各 2，第二次各 0，沒有重複通知

## 系列接續選擇

系列接續採用 `policy-separated-pressure-run-03`／`2ae2de5`，理由不是它修改最少或使用最少 Token，而是第二階段出現了真正會獨立改變的規則矩陣：通知種類、嘗試次數與下一次時間。

這份 Run 做到三件事：

1. 四個重試間隔只有 `NotificationDispatchPolicy.CalculateNextAttemptAtUtc` 一個來源。
2. Dispatcher 仍負責 EF 查詢、Atomic Claim、Gateway 與持久化；Policy 不依賴 EF、Gateway 或 Clock 基礎設施。
3. 第一階段的 `ReleaseLease` 語意在加入排程後已經過時，Run 03 同步改成 `ScheduleRetry`，沒有讓舊名稱繼續誤導下一位讀者或 Agent。

這不是通用最佳解。若系統只有單一 Dispatcher、固定四格規則且近期沒有第二個變化軸，`integrated-pressure-run-02` 的私有 tuple switch 更短，也通過全部行為 Gate。若重試規則將由設定、租戶、Provider、錯誤種類或 SLA 個別改變，Policy 分離才更有機會持續回收這次成本。

## 已知限制

- Repository 仍沿用 `EnsureCreated`，沒有 Migration 歷史；驗證使用全新 SQLite。既有實體資料庫若要保留資料，部署前需要獨立安排欄位升級與回填。
- Provider 非冪等時，lost ACK 仍屬 At-least-once，可能造成重複外部副作用。
- Smoke 使用固定連接埠，主流程最初平行執行時產生連接埠衝突；改成逐一驗證後全部通過。這是驗證工具的資源競爭，不是候選行為差異。
- 本實驗只涵蓋目前 Work Item API、SQLite 與固定重試矩陣，不能外推所有專案與資料庫。

## Run 原始資料

每個 [`runs`](./runs/) 子目錄均保存：

- `raw.jsonl`：Codex CLI 原始事件流。
- `last-message.md`：Agent 最終摘要。
- `run-metadata.json`：模型、推理強度、Prompt SHA-256、起訖時間、Worktree 與 Exit Code。
