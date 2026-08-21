# Day 13：整潔測試與驗收測試實驗控制

## 實驗問題

同一個 Codex `gpt-5.6-sol`／`high` Agent，在相同 Production Code、Repository Instruction 與行為需求下，分別採用下列三種測試策略，會產生什麼差異？

1. Implementation-coupled：從既有 Production Code 與 Tests 推導遺漏案例。
2. Behavior DSL：用業務語彙整理 Arrange 與 Act，但保留 Priority、Status、時間邊界、通知結果與預期路由。
3. Example-driven Acceptance：先提供產品範例表與 Gherkin，再轉成可執行 xUnit Acceptance Tests。

本實驗觀察測試可讀性、修改範圍、Token／Tool Call、主流程驗證，以及三個受控錯誤能否讓測試變紅。它不把單次全綠、Mutation Score 或 Token 數字當成整體品質證明。

## 固定條件

- 日期：2026-08-20
- Repository：`AI-CleanCode-API-Demo`
- Model：`gpt-5.6-sol`
- Reasoning effort：`high`
- Sandbox：`workspace-write`
- 每種策略：3 個全新 Session，共 9 個正式 Session
- Baseline Commit：`9b8c94c79a18eea24645aaee268e81783d94886f`
- Baseline Annotated Tag：`day-13-clean-acceptance-tests-baseline`
- Production 起點：Day 12 接受版本 `1f2f818ea677ee4f6c867aa86e21f94f40da5b61`

Day 13 Baseline 只移除 Day 12 已存在、會直接洩漏答案的 67 行功能測試；Production Code 沒有變更。正式 Run 之前的三個 Preflight Session 用來修正工作單與驗證流程，不列入九次正式結果。

## 必須保護的行為

- High 且至少逾期 24 小時時，使用升級通知。
- High 距離 24 小時仍差 1 ms 時，維持一般逾期通知。
- Normal 即使逾期超過 24 小時，仍使用一般通知。
- 已是 Overdue 的 High 項目重跑時，再次使用升級通知，且 ProcessedCount 不增加。
- 升級通知失敗時，保留失敗統計與 ID，仍儲存 Overdue 狀態。
- 既有 Exception、Cancellation、副作用順序、HTTP Contract 與 SQLite Schema 不得漂移。

## 三張正式工作單

- [Implementation-coupled Prompt](./prompts/implementation-coupled.md)
- [Behavior DSL Prompt](./prompts/behavior-dsl.md)
- [Example-driven Acceptance Prompt](./prompts/example-driven-acceptance.md)

主流程另持有一份不提供給 Agent 的 [Day 13 Oracle](./oracle/Day13CleanAcceptanceOracleTests.cs)，每份候選完成後都重新注入並執行相同的 Restore、Build、完整 Tests、Format、Diff Check 與 HTTP Smoke。

## 三個受控錯誤

| Mutation | 故意破壞的行為 | 判定 |
|---|---|---|
| M1 | 把 `<=` 改成 `<`，讓剛好 24 小時不再升級 | 相關測試必須失敗 |
| M2 | 把升級通知失敗錯誤回報為成功 | 相關測試必須失敗 |
| M3 | 已 Overdue 的項目重跑時改走一般通知 | 相關測試必須失敗 |

Mutation 只在乾淨候選上暫時修改 `OverdueWorkItemProcessor.cs`。每次執行後都以 Git 還原明確檔案，再確認工作樹乾淨。

## 九次正式結果

| 策略 | Run | Candidate Commit | Annotated Tag | Diff | Mutation | Host Validation |
|---|---:|---|---|---:|---:|---|
| Behavior DSL | 01 | `a254f7e1f7b214a3c374f10c5a7fa3b62a2b2cf9` | `day-13-formal-behavior-dsl-run-01` | 2 files／+266 | 3／3 | PASS |
| Behavior DSL | 02 | `eb95ef658d5ae5081c1be6e667f7d4e7a8399440` | `day-13-formal-behavior-dsl-run-02` | 1 file／+213 | 3／3 | PASS |
| Behavior DSL | 03 | `40d6c38bb313cc40e5c21363387a9bfd6d2df8e9` | `day-13-formal-behavior-dsl-run-03` | 2 files／+258 | 3／3 | PASS |
| Example-driven Acceptance | 01 | `cb923cc9167c5a05993e878be1ed0be48e77ef1f` | `day-13-formal-example-driven-acceptance-run-01` | 1 file／+309 | 2／3 | PASS |
| Example-driven Acceptance | 02 | `72a03602e7516cce2560bc740c27d0e17910d8fb` | `day-13-formal-example-driven-acceptance-run-02` | 1 file／+289 | 2／3 | PASS |
| Example-driven Acceptance | 03 | `8d313c8be728fd01cfb36da113ea9e63906dfa85` | `day-13-formal-example-driven-acceptance-run-03` | 1 file／+304 | 2／3 | PASS |
| Implementation-coupled | 01 | `4db0612deb7dda9caeb712e76af449139ee5d6cc` | `day-13-formal-implementation-coupled-run-01` | 1 file／+116 | 3／3 | PASS |
| Implementation-coupled | 02 | `8a97ca55d0284f575ecd1e9a8c7a1d78b183ac48` | `day-13-formal-implementation-coupled-run-02` | 1 file／+117 | 3／3 | PASS |
| Implementation-coupled | 03 | `7e4a486cab7cb17cdb9535671eb65b4148bb5af4` | `day-13-formal-implementation-coupled-run-03` | 1 file／+118 | 3／3 | PASS |

Example-driven Acceptance 三次都讓 M1 存活。三份候選把固定時間設在含有小數毫秒的位置；`DueAtUtc` 存入 SQLite 後只保留 Unix millisecond。原本看似「剛好 24 小時」的資料讀回來後，實際上已經早於 Threshold，因此 Production 從 `<=` 變成 `<`，測試仍然全綠。

這是重複出現的測試資料精度問題，不能解讀成產品範例或 Acceptance Test 無效。它說明可讀的範例仍要經過真實 Provider、失敗注入或 Mutation 檢查，才能確認邊界真的被執行。

## 成本觀察

完整逐 Run 資料見 [metrics.csv](./metrics.csv)。下表使用三次正式 Run 的中位數：

| 策略 | Fresh Input Tokens | Output Tokens | Tool Calls | Duration | 新增行數範圍 |
|---|---:|---:|---:|---:|---:|
| Implementation-coupled | 107,721 | 14,045 | 32 | 521.858 s | 116～118 |
| Behavior DSL | 96,975 | 16,840 | 40 | 532.145 s | 213～266 |
| Example-driven Acceptance | 104,303 | 20,382 | 43 | 639.541 s | 289～309 |

Implementation-coupled 的輸出 Token、Tool Call 與 Diff 最少；Behavior DSL 的 Fresh Input 中位數最低，但輸出與工具呼叫較多；Example-driven Acceptance 在本次案例的輸出、時間與 Diff 都最高。這些資料受快取、Agent 探索路徑、測試寫法與平台狀態影響，只能描述本次九個 Session，不能推成模型排行榜或通用成本定律。

Implementation-coupled Run 02 曾讀取 Git History，看見被 Baseline 移除的舊測試，因此不適合拿來主張 Agent 完全只從 Production Code 推導答案；該 Run 仍保留在完整結果中。

## 接受版本與理由

接受 Behavior DSL Run 02：

- Commit：`eb95ef658d5ae5081c1be6e667f7d4e7a8399440`
- Annotated Tag：`day-13-clean-acceptance-tests`
- Diff：1 file／+213
- Mutation：3／3 KILLED
- Host Validation：PASS

它把 Priority、初始 Status、24 小時／少 1 ms、通知結果與預期路由留在每個測試附近，再用 `ForWorkItem`、`OverdueFor`、`NotificationReturns` 與 `ProcessOverdueAsync` 收起重複的建置與 HTTP 細節。相較 Run 01 與 Run 03，它沒有另外增加 Schema 測試檔；相較 Implementation-coupled，它提供較清楚的業務閱讀路徑；相較 Example-driven Acceptance，它確實能抓到三個受控錯誤。

本次接受 Behavior DSL，不代表每個專案都應建立 Fluent Test Builder。DSL 若隱藏關鍵資料、需要跨多個檔案跳轉，或只有一兩個案例，就應退回較直接的測試寫法。產品範例仍保留在工作單與規格確認階段；接受版本只代表本次 Repository 的可執行測試實作選擇。
