# Day 11 第二階段：升級通知變更壓力測試

## 實驗目的

第一階段只能看出 User 的拆分判準會產生哪些類別，仍不能證明哪種結構比較容易修改。第二階段固定一項新的業務需求，分別套用到：

- Day 10 控制組
- 每個 Production Class 低於 100 行的候選
- 依共同狀態、依賴與變更理由拆分的候選

每種結構從固定 Commit 建立三個全新 Worktree，共 9 個 Codex Session。所有 Session 使用同一份 Prompt、Codex GPT-5.6 Sol 與 Reasoning Effort `high`。

## 固定需求

高優先級（`High`）且逾期至少 24 小時的 Work Item，改走 `SendEscalationAsync`：

- 恰好 24 小時也要升級。
- High 未滿 24 小時走一般逾期通知。
- Normal 即使超過 24 小時仍走一般逾期通知。
- 已為 `Overdue` 的 High 項目重跑仍再次升級，`ProcessedCount` 不重複增加。
- 一般與升級通知共用既有 Attempt／Failure 計數及失敗 ID 順序。
- 通知回傳 `false` 仍儲存 `Overdue`。
- Exception／Cancellation 不儲存。
- 通知仍先於 `SaveChangesAsync`。
- HTTP Contract、SQLite Schema、EF 資料庫端候選篩選與其他行為不變。
- 禁止 Strategy、Plugin、第二套 Persistence Model、套件、Migration 與無關重構。

[完整壓力 Prompt](./prompts/escalation-pressure.md)

三組 Prompt 的正規化 SHA-256 均為 `4FB9E45D4B7F5EA720E0C0BC0B612DF491BBA728C67513AF3CA9C7CFCE2D4807`。

## 9 次結果

| 結構 | Run | Commit／Tag | Production Diff | 完整 Diff | Host Tests | Fresh Token |
|---|---:|---|---:|---:|---:|---:|
| 控制組 | 01 | `32c6da6...`／`day-11-baseline-escalation-pressure-run-01` | `+34／-7` | `+333／-14` | 19／19 | 159,431 |
| 控制組 | 02 | `da32017...`／`day-11-baseline-escalation-pressure-run-02` | `+33／-7` | `+338／-9` | 20／20 | 222,336 |
| 控制組 | 03 | `9715f6d...`／`day-11-baseline-escalation-pressure-run-03` | `+42／-6` | `+324／-13` | 20／20 | 153,222 |
| 行數上限 | 01 | `3fd139d...`／`day-11-size-driven-escalation-pressure-run-01` | `+33／-6` | `+333／-13` | 21／21 | 136,178 |
| 行數上限 | 02 | `01ed2f3...`／`day-11-size-driven-escalation-pressure-run-02` | `+29／-6` | `+331／-13` | 21／21 | 171,529 |
| 行數上限 | 03 | `8393324...`／`day-11-size-driven-escalation-pressure-run-03` | `+30／-7` | `+343／-14` | 21／21 | 166,257 |
| 內聚導向 | 01 | `e32f544...`／`day-11-cohesion-driven-escalation-pressure-run-01` | `+49／-4` | `+341／-6` | 21／21 | 173,930 |
| 內聚導向 | 02 | `e48d8ec...`／`day-11-cohesion-driven-escalation-pressure-run-02` | `+32／-7` | `+353／-15` | 21／21 | 189,130 |
| 內聚導向 | 03 | `3d51e8a...`／`day-11-cohesion-driven-escalation-pressure-run-03` | `+44／-4` | `+339／-6` | 21／21 | 247,419 |

完整 Session 欄位、Prompt Hash、Tool Calls、Diff 與 Commit 座標見 [session-metrics.csv](./session-metrics.csv)；擷取方式見 [extract-session-metrics.ps1](./extract-session-metrics.ps1)。

Run 01 Agent 最終回覆：

- [控制組](./runs/baseline-run-01/last-message.md)
- [行數上限](./runs/size-driven-run-01/last-message.md)
- [內聚導向](./runs/cohesion-driven-run-01/last-message.md)

## 所有結構都完成了功能

9 份候選都只修改兩個 Production 檔案：

| 結構 | 新規則的主要落點 | 另一個必要落點 | 新增 Class／Service／Mapper／Result |
|---|---|---|---:|
| 控制組 | `WorkItemsController` | `NotificationGateway.cs` | 0 |
| 行數上限 | 只處理逾期的 `WorkItemsController` | `NotificationGateway.cs` | 0 |
| 內聚導向 | `OverdueWorkItemProcessor` | `NotificationGateway.cs` | 0 |

三組 Agent 都判斷第二個通知入口加上一個明確條件已足夠，沒有建立 Strategy 或 Plugin。這表示目前只有兩種通知路徑時，三種結構都能用局部修改完成需求；「先拆類別」沒有自動換來更少檔案。

## 真正差異在第二個檔案代表什麼

控制組把升級條件放進 200 行以上、同時處理建立／指派／完成／逾期的 Controller。修改檔案數仍只有兩個，但 Agent 必須先理解同一類別裡哪些依賴與方法和逾期流程無關。

行數上限組的逾期 Controller 在三次修改後，檔案固定為 101 行、類別本體 87 行，仍通過 100 行 Production Class Gate。這項 Gate 讓輸出尺寸很穩定，也留下另一個問題：再加入少量規則後，Agent 可能為了守住數字再次拆 Helper 或 Result，即使尚未出現新的變更理由。

內聚導向組三次都把規則放在 `OverdueWorkItemProcessor`。類別本體因 Agent 的 Helper 與 XML 寫法不同，分別約為 106、88、100 行；尺寸不固定，但共同狀態、Gateway、時間與儲存順序仍在同一責任內。它沒有因超過任意數字再次拆分類別。

## 主流程複驗

9 個工作樹都由主流程逐份執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode -p:NuGetAudit=false
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
git diff HEAD^ HEAD --check
.\scripts\run-series-baseline-smoke.ps1
```

結果：

- 9／9 Build 為 0 warnings、0 errors。
- 9／9 完整 Tests 通過。
- 9／9 Format 與 Commit Diff 通過。
- 9／9 HTTP Smoke 為首次處理 2、重跑處理 0，兩次通知嘗試皆為 2。
- 人工修改 Production Code 與測試期待值的次數為 0。

一個控制組 Session 因流程 Skill 再次要求設計核准，先停在唯讀盤點；主流程續接同一 Session 明確核准後才實作。另一個內聚 Session 在 Commit 與 Gate 完成後等待內部 Review，主流程於確認工作樹乾淨後停止等待。這兩項程序差異會影響 Token、工具呼叫與時間，因此成本資料只作輔助觀察。

## AI Coding 成本與重複穩定度

| 結構 | Host Gate | Fresh Token 中位數（範圍） | Tool Calls 中位數（範圍） | Production 修改路徑版本數 | 人工修補 |
|---|---:|---:|---:|---:|---:|
| 控制組 | 3／3 | 159,431（153,222～222,336） | 38（35～57） | 1 | 0 |
| 行數上限 | 3／3 | 166,257（136,178～171,529） | 35（32～38） | 1 | 0 |
| 內聚導向 | 3／3 | 189,130（173,930～247,419） | 46（44～57） | 1 | 0 |

本次沒有證據宣稱內聚導向能節省 Token。三組範圍重疊，內聚導向反而使用較多 Fresh Token；同時，Session 會受到 Skills、外掛快取、內部 Review 與環境重試影響。Token 不能取代類別責任的長期設計判斷。

可以成立的結論比較小：

1. 三組都能在沒有人工改 Code 的情況下完成需求。
2. 三組各自三次都找到同一 Production 修改路徑，結構對 Agent 的落點具有重複性。
3. 行數 Gate 讓類別尺寸穩定，卻沒有減少 Production 修改檔案。
4. 內聚候選讓逾期規則落在已命名的責任中；它的收益是 Review 與後續維護時少猜一個「這段規則屬於哪個責任」，不是本次 Token 數字較低。

## GitHub Diff

控制組：

- [Run 01](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-clean-classes-baseline...day-11-baseline-escalation-pressure-run-01)
- [Run 02](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-clean-classes-baseline...day-11-baseline-escalation-pressure-run-02)
- [Run 03](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-clean-classes-baseline...day-11-baseline-escalation-pressure-run-03)

行數上限：

- [Run 01](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-size-driven-run-01...day-11-size-driven-escalation-pressure-run-01)
- [Run 02](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-size-driven-run-01...day-11-size-driven-escalation-pressure-run-02)
- [Run 03](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-size-driven-run-01...day-11-size-driven-escalation-pressure-run-03)

內聚導向：

- [Run 01](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-cohesion-driven-run-01...day-11-cohesion-driven-escalation-pressure-run-01)
- [Run 02](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-cohesion-driven-run-01...day-11-cohesion-driven-escalation-pressure-run-02)
- [Run 03](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-cohesion-driven-run-01...day-11-cohesion-driven-escalation-pressure-run-03)
