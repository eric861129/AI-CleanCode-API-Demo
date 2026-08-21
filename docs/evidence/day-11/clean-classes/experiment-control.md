# Day 11 整潔的類別實驗

## 實驗目的

比較相同 Codex GPT-5.6 Sol（high）、相同 Day 10 接受版本與相同行為 Gate，在兩種 User 判準下，AI Agent 會如何拆分類別：

1. 每個 Production Class 必須低於 100 實體行。
2. 不設行數或方法數上限，先列出共同狀態、依賴與獨立變更理由，只拆出具有獨立責任的內聚群組。

Day 10 接受版本同時保留為控制組。本次不把「檔案變多」、「類別變短」、`CA1502` 或 `CA1506` 單獨當成答案；第一階段只產生結構，第二階段再用相同的新需求檢查它們承受變更時的實際差異。

## 固定條件

- 起始 Commit：`6693431f2bc917b4cdeeacaade4b94d3be8a03e0`
- 基準 Annotated Tag：`day-11-clean-classes-baseline`
- Codex CLI：`0.145.0`
- 模型：Codex GPT-5.6 Sol
- Reasoning Effort：`high`
- HTTP Contract、SQLite Schema、建立、指派、完成、逾期、重跑、通知失敗、Exception、Cancellation 與 Save 順序不得改變。
- 不得新增套件、Migration、Repository、第二套 Persistence Model 或假想擴充架構。

完整工作單：

- [每個 Production Class 低於 100 行](./prompts/size-driven.md)
- [依共同狀態、依賴與變更理由拆分](./prompts/cohesion-driven.md)

## 三種結構

| 結構 | Commit／Tag | Production 變更 | 完整 Diff | 主流程 Tests |
|---|---|---:|---:|---:|
| Day 10 控制組 | `6693431...`／`day-11-clean-classes-baseline` | 0 | 0 | 12／12 |
| 行數上限候選 | `66bfee2...`／`day-11-size-driven-run-01` | 6 個檔案，`+204／-143` | `+297／-143` | 13／13 |
| 內聚／變更理由候選 | `fc06aa4...`／`day-11-cohesion-driven-run-01` | 3 個檔案，`+97／-74` | `+126／-76` | 13／13 |

Agent 最終回覆：

- [行數上限候選](./runs/size-driven-run-01/last-message.md)
- [內聚／變更理由候選](./runs/cohesion-driven-run-01/last-message.md)

原始 Codex JSONL 沒有上傳；它包含本機路徑、外掛與 Runner 診斷。公開 Evidence 保留完整 Prompt、Agent 最終回覆、Commit、Tag、Diff、主流程驗證、Session 指標與人工決策。

## 控制組：一個 Controller 承擔四種入口

`WorkItemsController` 同時包含：

- 建立：驗證 Request、建立 Model、儲存、轉 Response。
- 指派：查詢、404、狀態轉換、儲存、轉 Response。
- 完成：查詢、404、狀態轉換、儲存、轉 Response。
- 逾期：資料庫端候選篩選、逐筆狀態轉換、通知、統計、儲存。

檔案為 205 個實體行，Production Class 約 169 個非空白／非純註解行。依賴只有 `WorkItemsDbContext`、`INotificationGateway` 與 `TimeProvider`，跳轉也少；代價是不同 Actor 與變更理由集中在同一類別。

## 行數上限候選：先滿足數字，再形成責任

Agent 為了讓每個 Production Class 低於 100 行，建立：

- `WorkItemCreationController`
- `WorkItemAssignmentsController`
- `WorkItemCompletionsController`
- 保留只處理逾期的 `WorkItemsController`
- `WorkItemResponseMapper`
- `DueIncompleteWorkItemProcessingResult`
- `ProductionClassSizeTests`

原本的四個 HTTP 行為因此分到四個 Controller，類別都通過 100 行 Gate。這個結果並非全然錯誤：建立、指派、完成與逾期確實有不同變更理由。不過，工作單先指定數字，Agent 必須讓所有類別服從同一門檻，於是連只有一個 Mapping 方法與一個批次結果的概念也被獨立成檔案。

這份候選把資料庫依賴分散到四個 Controller，Response Mapping 多一次跳轉，也把 100 行變成會影響未來每次修改的硬性 Gate。它證明「數字可以迫使 AI 拆分」，沒有證明每個拆分都來自責任。

## 內聚／變更理由候選：只抽離逾期流程

Agent 先列出方法、依賴與變更理由，再只新增一個具體 `OverdueWorkItemProcessor`：

- Controller 保留建立、指派、完成與 HTTP adapter 責任。
- Processor 集中逾期候選查詢、狀態轉換、通知、統計與單次儲存。
- `INotificationGateway` 只由 Processor 使用。
- 沒有新增 Interface、Mapper、Repository 或第二個 Result 類別。

這份候選仍有代價：Controller 多依賴一個具體 Processor，逾期請求也增加一次跳轉。它不是因為檔案比較少就更好，而是新類別能回答一個具體問題：逾期政策、通知與批次儲存改變時，哪個責任會一起改？

## 類別／依賴／變更理由矩陣

| 結構 | 類別群組 | 主要依賴 | 變更理由 | 觀察 |
|---|---|---|---|---|
| 控制組 | `WorkItemsController` | DB、Gateway、Time | 建立、指派、完成、逾期 | 跳轉少，但多個獨立理由集中 |
| 行數上限 | 四個 Controller、Mapper、Result | DB 分散至四個 Controller；逾期另有 Gateway、Time | 依 HTTP Action 拆分，另受 100 行 Gate 驅動 | 每個 Action 清楚，但小型 Mapper／Result 也獨立 |
| 內聚導向 | `WorkItemsController`、`OverdueWorkItemProcessor` | Controller：DB、Time、Processor；Processor：DB、Gateway、Time | 一般 CRUD 與逾期批次政策分開 | 只抽出已有獨立變更壓力的群組 |

## Metric 能提醒什麼，不能決定什麼

- `CA1502` 量測控制流程中的獨立路徑，預設針對方法的門檻是 25；它能提醒方法分支過多，不能直接告訴我們有幾個業務變更理由。
- `CA1506` 計算 Symbol 參考的唯一型別數量；它能提醒耦合過高，不能證明內部方法是否圍繞同一責任。
- 行數與方法數能當成 Review 起點，但兩個 50 行類別仍可能拆錯責任，一個 120 行類別也可能只有一個清楚的變更理由。

技術定義以 Microsoft Learn 為準：

- [CA1502：Avoid excessive complexity](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1502)
- [CA1506：Avoid excessive class coupling](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1506)
- [Code metrics：Class coupling](https://learn.microsoft.com/en-us/visualstudio/code-quality/code-metrics-class-coupling)

## 主流程重新驗證

兩份候選均由主流程重新執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode -p:NuGetAudit=false
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
git diff HEAD^ HEAD --check
.\scripts\run-series-baseline-smoke.ps1
```

兩份候選的 Restore、Build、Tests、Format、Diff 與 HTTP Smoke 全部通過。Smoke 均為首次處理 2、重跑處理 0，兩次通知嘗試皆為 2。綠燈只能確認目前行為沒有漂移，還不能決定哪個類別邊界較能承受下一次修改。

下一階段使用完全相同的升級通知需求，分別對控制組、行數上限候選與內聚候選執行三次：[查看 9 次變更壓力測試](./pressure-tests/experiment-control.md)。

## 人工決策

接受內聚／變更理由候選 `fc06aa4f02840c0afb5008043b5f219787db8fb9`，導覽 Annotated Tag 為 `day-11-clean-classes`。

理由：

1. 逾期流程已經有獨立的查詢、Gateway、統計、失敗與儲存順序，具備可說明的變更理由。
2. 它沒有把行數當成責任代理，也沒有為單一 Mapping 或私有 Result 預先增加公開結構。
3. 第二階段三次壓力測試都把新規則留在既有 Processor；控制組則留在多責任 Controller，行數上限組雖也有專用逾期 Controller，但持續受到任意 100 行 Gate 約束。
4. 三種結構都只需修改兩個 Production 檔案，因此檔案數沒有勝負；差異在第二個修改檔案代表的是多責任入口，還是已命名的逾期責任。
5. 這個決策只適用目前 Repository。若建立、指派與完成日後也各自出現獨立政策、依賴或發布節奏，Controller 邊界應重新評估。

## GitHub Diff

- [行數上限候選](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-clean-classes-baseline...day-11-size-driven-run-01)
- [內聚／變更理由候選](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-clean-classes-baseline...day-11-cohesion-driven-run-01)
- [Day 11 最終接受版本](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-11-clean-classes-baseline...day-11-clean-classes)
