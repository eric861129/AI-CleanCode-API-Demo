# Day 14：簡單設計實驗控制

## 實驗問題

同一個 Codex `gpt-5.6-sol`／`high` Agent，從相同的 Day 13 接受版本出發，分別依最小結構、意圖表達與 Pattern-ready 三種方向整理升級通知規則，會留下什麼設計成本？當第二條已知規則出現時，哪一種結構能用最清楚且局部的修改承接？

本實驗先比較目前設計，再用相同的新規則施壓。所有候選必須先通過相同行為 Gate，Token、Tool Calls、Diff 與概念數量只用於比較同品質結果。

## 固定條件

- 日期：2026-08-20
- Repository：`AI-CleanCode-API-Demo`
- Model：`gpt-5.6-sol`
- Reasoning effort：`high`
- Sandbox：`workspace-write`
- 第一階段：3 種方向各 3 個全新 Session，共 9 個正式 Session
- 第二階段：3 份 Run 01 代表候選各 3 個全新 Session，共 9 個正式 Session
- Baseline Commit：`eb95ef658d5ae5081c1be6e667f7d4e7a8399440`
- Baseline Annotated Tag：`day-14-simple-design-baseline`

## 第一階段：三種設計方向

1. Minimal Structure：保留最少的新概念，只整理目前已存在的規則。
2. Intention-revealing Rule：建立能直接讀出升級條件的具名規則，避免提前建立 Plugin 體系。
3. Pattern-ready：建立明確的 Policy／Strategy 擴充邊界，承擔額外結構成本。

每種方向的 Run 01 預先指定為第二階段代表。Run 02、Run 03 用來觀察同一 Prompt 的輸出穩定度，不依結果改選代表，避免事後挑選最有利候選。

若 Agent 判斷目前的 Production Code 已經是該策略下最簡單的表達，可以保留程式碼不變。主流程會把 No-op 視為有效結果，不強迫候選為了留下 Diff 而重構。

## 第二階段：共同變更壓力

三份代表候選加入相同的新規則：

> 不分 Priority，工作項目逾期滿 72 小時時，都使用 Escalation Notification。

必須同時保留：

- High 且逾期滿 24 小時時使用 Escalation。
- Normal 距離 72 小時仍差 1 ms 時使用一般 Overdue Notification。
- 已是 Overdue 的項目重跑時仍重新通知，ProcessedCount 不重複增加。
- 通知失敗摘要、Exception、Cancellation、通知先於 Save、HTTP Contract 與 SQLite Schema 不漂移。

## 驗證與比較

- 第一階段由 `Day14CurrentBehaviorOracleTests.cs` 驗證既有行為。
- 第二階段由 `Day14SeventyTwoHourEscalationOracleTests.cs` 驗證新規則與邊界。
- 每份候選都重新執行 Restore、Build、完整 Tests、Format、Diff Check 與 HTTP Smoke。
- 比較 Production Diff、修改檔案、類別／Interface／依賴、規則落點、跳轉數、人工修補、Fresh Token、Output Token、Tool Calls 與執行時間。

## 正式結果

18 個正式 Session 都完成主流程 Host Validation。第一階段的 Run 01 在實驗前就固定為第二階段代表，Run 02、Run 03 只用來觀察同一份 Prompt 的輸出穩定度。

### 第一階段：目前需求下的結構成本

| 方向 | 三次共同結果 | Run 01 Diff | 平均 Fresh Input Token | 平均 Output Token | 平均 Tool Calls |
|---|---|---:|---:|---:|---:|
| Minimal Structure | 都保留同一個 Processor，使用區域布林值表達路由判斷 | 1 檔，+9／-7 | 65,856 | 7,769 | 23.3 |
| Intention-revealing Rule | 都在同一個 Processor 建立具名規則方法 | 1 檔，+14／-8 | 77,267 | 9,665 | 28.3 |
| Pattern-ready | 都建立 Policy 擴充邊界，但 Interface、規則組合與相容入口的形狀不同 | 3 檔，+93／-12 | 97,044 | 17,383 | 33.7 |

Pattern-ready 三次的 Diff 分別為 +93／-12、+64／-10、+50／-10。三次都走向 Policy／Strategy，但具體結構比另外兩組更不穩定。

### 第二階段：加入 72 小時規則的修改成本

| 方向 | Production 修改落點 | Run 01 Diff | 平均 Fresh Input Token | 平均 Output Token | 平均 Tool Calls |
|---|---|---:|---:|---:|---:|
| Minimal Structure | Processor 的兩層方法簽章與區域條件 | 2 檔，+51／-8 | 85,781 | 10,498 | 30.7 |
| Intention-revealing Rule | 既有 `RequiresEscalationNotification` 方法 | 2 檔，+51／-3 | 96,946 | 12,947 | 37.3 |
| Pattern-ready | 新增規則類別，並同步 DI 與系列行為基準組合入口；Processor 不變 | 3 檔，+58／-1 | 106,131 | 12,997 | 43.7 |

三組都通過 72 小時等號、少 1 ms、High 24 小時、重跑、通知失敗與既有回歸行為。Token 與 Tool Calls 是本次 Session 的觀察值，不代表各策略在其他任務必然具有相同成本。

## 接受決策

接受 Intention-revealing Rule 的第二階段 Run 01：

- Commit：`fb22f445f383c7977dfac71f35cc028b0ca53e00`
- Annotated Tag：`day-14-simple-design`

Minimal Structure 在本次實驗的 Token 與工具成本最低，兩條規則也能正確運作；但第二條規則加入後，兩個門檻開始沿著 Processor 的方法簽章傳遞，通知判斷仍留在單筆處理流程內。

Pattern-ready 能讓 Processor 在第二階段保持不變，若規則需要獨立部署、執行期組合、不同團隊維護或持續增加，這份成本可能值得支付。目前 Repository 只有兩條已知規則，代表候選卻需要同步 `Program.cs` 與 `CreateSeriesBehaviorBaseline()` 兩個組合入口，也在第一階段產生最高且最不穩定的結構成本。

Intention-revealing Rule 把目前兩條規則集中在一個有名稱的方法裡，新增需求時只修改該規則位置與 Tests。它不是各項指標的最低值，而是目前需求下，表達力、局部修改與結構成本之間最合適的平衡。
