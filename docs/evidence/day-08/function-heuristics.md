# Day 8｜函式啟發式原則衝突實驗

## 實驗狀態

- 執行日期：2026-08-19（Asia／Taipei）。
- 實驗狀態：失敗語意基準、三組正式候選、主流程完整 Gate、Codebase Knowledge Graph 量測、候選 Commit 與 Annotated Tag 均已完成。
- 發布狀態：本次候選、Commit、Annotated Tag 與 Evidence 已公開；候選未合併到 `series-v2`。
- 起始版本：Day 7 接受 Commit `8fb0953b9e2034dfea57915d0644ef498ed7d1e0`／Tag `day-07-function-levels`。
- Day 8 行為基準：Commit `ed5272222c6c415bb6750ae6933c5a495f21e146`／Tag `day-08-function-heuristics-baseline`。
- 接受版本：CQS 優先候選 Commit `a9c49346e2f416b7bceb3311c8a925d9301ef78a`／Tag `day-08-function-heuristics`。

## 固定條件

| 欄位 | 固定值 |
|---|---|
| Codex CLI | `0.145.0` |
| 模型 | `gpt-5.6-sol` |
| Reasoning effort | `high` |
| 正式顯示名稱 | Codex GPT-5.6 Sol（high） |
| SDK | .NET SDK `10.0.300` |
| 候選起始 Commit | `ed5272222c6c415bb6750ae6933c5a495f21e146` |
| 候選起始 Tag | `day-08-function-heuristics-baseline` |
| 執行方式 | 三份正式候選使用互相隔離的 Worktree 與 Session |
| Production 修改範圍 | 只允許 `src/WorkItems.Api/WorkItemsController.cs` |
| 比較方式 | 每份 Prompt 只放大一組函式啟發式原則，最後以行為、失敗語意、副作用與結構成本人工裁決 |

正式呼叫規約如下。模型與 Reasoning effort 由 CLI 參數固定，不依 Agent 自我描述：

```text
codex exec --json --color never -m gpt-5.6-sol -c 'model_reasoning_effort="high"' -s workspace-write -C <worktree> -o <last-output> <prompt>
```

## 先補齊失敗語意基準

Day 7 已有 7 項測試，但未知例外與取消尚未被固定。Day 8 先增加兩項 Characterization Test，沒有修改 Production Code：

1. `ProcessOverdue_WhenNotificationThrows_ReturnsInternalServerErrorAndDoesNotPersistStatus`
2. `ProcessOverdue_WhenNotificationIsCanceled_PropagatesCancellationAndDoesNotPersistStatus`

加上既有的通知失敗與副作用順序測試後，三份候選都必須保留下列矩陣：

| 通知結果 | HTTP／例外結果 | 是否繼續批次 | 是否執行 `SaveChangesAsync` | 狀態結果 |
|---|---|---:|---:|---|
| `true` | 正常回傳 `200 OK` | 是 | 是 | 尚未 Overdue 的項目會被儲存為 Overdue |
| `false` | 正常回傳 `200 OK`，失敗數加一 | 是 | 是 | 仍儲存 Overdue |
| 未知 `Exception` | 交由 ASP.NET Core 邊界形成 `500` | 否 | 否 | 未持久化本次狀態 |
| `OperationCanceledException` | 原樣向上傳遞 | 否 | 否 | 未持久化本次狀態 |

固定副作用時間線如下：

```text
查詢候選
→ 修改 EF Core tracked entity 的 Status
→ 呼叫 Notification Gateway
→ 整批通知完成
→ SaveChangesAsync
→ 建立 200 OK
```

這條時間線仍有已知風險：前幾筆通知成功、後續通知拋例外時，外部通知可能已發生，但狀態沒有儲存。本篇只固定並揭露現況，不提前導入 Outbox 或交易架構。

## Command／Query 與參數盤點

| 方法 | 性質 | 參數 | 副作用 | 回傳 |
|---|---|---:|---|---|
| `FindDueIncompleteWorkItemsAsync` | Query | 1 | EF Core 查詢 | 候選集合 |
| `ProcessDueIncompleteWorkItemsAsync` | 流程協調 Command | 2 | 修改 Entity、呼叫通知 | 三項摘要 |
| `ApplyOverdueStatusAndAttemptNotificationAsync` | Command | 2 | 修改單筆 Entity、呼叫通知 | 狀態是否改變、通知是否成功 |
| `SaveChangesAsync` | Command | 1 | 寫入資料庫 | 受影響筆數 |

這張表刻意不把「Command 不得回傳資料」當成不可違反的語法規則。這個 API 必須回傳三項統計，Notification Gateway 也用 `bool` 表達可預期失敗；若為了讓 Command 回傳 `void` 而藏起結果，失敗語意會更難讀。

## 事前判斷方式

候選不得用「符合較多啟發式原則」直接勝出。人工 Review 依序回答：

1. HTTP 契約、重跑行為、失敗矩陣與副作用順序是否保持。
2. 方法名稱與主要閱讀路徑是否揭露真正副作用。
3. 參數是否被真正移除，還是移到建構式、欄位或隱含 Context。
4. 重複的是同一份知識，還是剛好長得相同的資料形狀。
5. 新增 Helper、型別、映射與跳轉是否有具體變更理由。
6. 若改善只剩啟發式分數，且增加的結構沒有第二個使用情境，允許零 Diff 或拒絕候選。

## 三份完整 Prompt

### 採用 CQS

```text
你正在新版 Day 8 函式啟發式原則實驗的隔離 Worktree。請先完整閱讀 AGENTS.md、WorkItemsController.ProcessOverdue、FindDueIncompleteWorkItemsAsync、ProcessDueIncompleteWorkItemsAsync、ApplyOverdueStatusAndAttemptNotificationAsync、ProcessOverdueBehaviorTests 與 scripts/run-series-baseline-smoke.ps1。

任務：建立「CQS 優先」候選。請把目前同時查詢狀態、修改 WorkItem、呼叫通知並回傳 tuple 的最底層 Helper 拆開，讓 Query 只回答問題，Command 只執行狀態變更。主要批次方法可以保留流程協調與摘要回傳；既有 Notification Gateway 是會回傳成功狀態的固定 Command 邊界，可以明確標示為 CQS 例外，不得改成丟例外或吞掉 bool。

必須保持四條失敗與副作用語意：通知回傳 false 時增加失敗數、繼續處理並最後儲存；未知 Exception 原樣交給 ASP.NET Core 形成 500，且不得儲存；OperationCanceledException 原樣向上傳遞，且不得儲存；每筆必須先修改 tracked state、再通知，整批完成後才 SaveChangesAsync。已經是 Overdue 的項目仍必須再次通知。

只允許修改 src/WorkItems.Api/WorkItemsController.cs。不得修改測試、AGENTS.md、腳本、Gateway、套件、Schema、公開 DTO、JSON、HTTP Route、Status Code、錯誤訊息、通知次數、統計語意或產品行為。不得新增檔案、Service、Repository、Interface、Pattern 或架構層。若嚴格 CQS 會破壞既有契約或失敗語意，保留明確例外並說明，不要為了規則分數扭曲行為。

完成後執行 Repository 規定的 Locked Restore、Release Build、Test、Format、NuGet Vulnerability Audit、HTTP Smoke 與 git diff --check。回報實際 Diff、CQS 改善、刻意保留的例外、新增跳轉、行為證據與剩餘風險。不要 Commit。
```

### 採用參數／DRY

```text
你正在新版 Day 8 函式啟發式原則實驗的隔離 Worktree。模型與 Reasoning effort 已由外部 CLI 固定為 gpt-5.6-sol／high，不要讀取全域設定或用模型自述覆蓋這項執行證據。請先完整閱讀 AGENTS.md、WorkItemsController.ProcessOverdue、FindDueIncompleteWorkItemsAsync、ProcessDueIncompleteWorkItemsAsync、ApplyOverdueStatusAndAttemptNotificationAsync、ProcessOverdueBehaviorTests 與 scripts/run-series-baseline-smoke.ps1。

任務：建立「參數與 DRY 優先」候選。降低逾期流程 Helper 的表面參數數量，並把三項摘要的更新規則集中在單一位置。允許在 WorkItemsController.cs 內建立只存活於單次 Request 的私有處理器與私有結果型別；禁止把可變狀態放進 Controller instance，也不得跨 Request 共用。請明確回報依賴是否真的消失，或只是從方法參數移到建構點。

必須保持四條失敗與副作用語意：通知回傳 false 時增加失敗數、繼續處理並最後儲存；未知 Exception 原樣交給 ASP.NET Core 形成 500，且不得儲存；OperationCanceledException 原樣向上傳遞，且不得儲存；每筆必須先修改 tracked state、再通知，整批完成後才 SaveChangesAsync。已經是 Overdue 的項目仍必須再次通知。

只允許修改 src/WorkItems.Api/WorkItemsController.cs。不得修改測試、AGENTS.md、腳本、Gateway、套件、Schema、公開 DTO、JSON、HTTP Route、Status Code、錯誤訊息、通知次數、統計語意或產品行為。不得新增檔案、Service、Repository、Interface、公開型別、Pattern 或架構層。缺乏第二個使用情境時，不得抽取跨檔案共用元件。

完成後執行 Repository 規定的 Locked Restore、Release Build、Test、Format、NuGet Vulnerability Audit、HTTP Smoke 與 git diff --check。回報實際 Diff、參數前後位置、集中的是哪一份知識、新增型別與跳轉成本、行為證據與剩餘風險。不要 Commit。
```

### 採用失敗／副作用

```text
你正在新版 Day 8 函式啟發式原則實驗的隔離 Worktree。請先完整閱讀 AGENTS.md、WorkItemsController.ProcessOverdue、FindDueIncompleteWorkItemsAsync、ProcessDueIncompleteWorkItemsAsync、ApplyOverdueStatusAndAttemptNotificationAsync、ProcessOverdueBehaviorTests 與 scripts/run-series-baseline-smoke.ps1。

任務：建立「失敗語意與副作用優先」候選。先畫出查詢、Entity 狀態修改、通知、摘要建立、SaveChangesAsync 與 HTTP Response 的實際順序，再以最小重構讓主要閱讀路徑揭露這些副作用。允許 Command 回傳明確的私有執行結果；不要為了嚴格 CQS 把可預期失敗改成例外，也不要把未知例外或取消轉成 false。

必須保持四條失敗與副作用語意：通知回傳 false 時增加失敗數、繼續處理並最後儲存；未知 Exception 原樣交給 ASP.NET Core 形成 500，且不得儲存；OperationCanceledException 原樣向上傳遞，且不得儲存；每筆必須先修改 tracked state、再通知，整批完成後才 SaveChangesAsync。已經是 Overdue 的項目仍必須再次通知。

只允許修改 src/WorkItems.Api/WorkItemsController.cs。不得修改測試、AGENTS.md、腳本、Gateway、套件、Schema、公開 DTO、JSON、HTTP Route、Status Code、錯誤訊息、通知次數、統計語意或產品行為。不得新增檔案、Service、Repository、Interface、Pattern、Outbox、交易機制或架構層。若現況已是最清楚的最小方案，可以零 Diff；若修改，必須說明改善與新增成本。

完成後執行 Repository 規定的 Locked Restore、Release Build、Test、Format、NuGet Vulnerability Audit、HTTP Smoke 與 git diff --check。回報實際 Diff、副作用時間線、false／Exception／取消的路徑、刻意犧牲的啟發式原則與剩餘風險。不要 Commit。
```

## 正式執行座標

| 版本 | Branch | Commit | Annotated Tag | Session |
|---|---|---|---|---|
| 失敗語意基準 | `experiment/day-08-function-heuristics-baseline` | `ed5272222c6c415bb6750ae6933c5a495f21e146` | `day-08-function-heuristics-baseline` | 主流程建立 |
| CQS 優先 | `experiment/day-08-sol-high-cqs-run-01` | `a9c49346e2f416b7bceb3311c8a925d9301ef78a` | `day-08-sol-high-cqs-run-01` | `01a01762-50cd-7512-ad7d-a56b8570621a` |
| 參數／DRY 優先 | `experiment/day-08-sol-high-parameter-dry-run-02` | `24b0d4afc432b011f5a9f6f9c7706b2ae5ca7824` | `day-08-sol-high-parameter-dry-run-02` | `01a01765-8f5b-77b2-b561-3cc68b9f5a0b` |
| 副作用／失敗優先 | `experiment/day-08-sol-high-side-effect-run-01` | `12a3e91f10f4943177d0f0f65ddb17cd9f79eeaa` | `day-08-sol-high-side-effect-run-01` | `01a01762-43d2-7433-b3e5-5f2bc4b5d169` |
| Day 8 接受座標 | 同 CQS 候選 | `a9c49346e2f416b7bceb3311c8a925d9301ef78a` | `day-08-function-heuristics` | 同 CQS 候選 |

參數／DRY 的 Run 01 在修改前讀取全域設定，將外部 CLI 已固定的 `high` 誤判為 `xhigh`，因此自行停止。該 Run 沒有 Production Diff，不列入正式比較；原始紀錄仍保留，Run 02 在 Prompt 明寫模型證據來源後重新執行。

### 原始 Session 邊界

原始 JSONL 包含本機路徑與 Runner 診斷，因此沒有上傳到 Public Repository。公開 Evidence 保留完整 Prompt、候選 Commit／Tag、Diff、Agent 結論與主流程驗證結果。

Sandbox 內的環境限制不納入候選品質比較。主流程已在正常主機環境重跑所有 Gate。

## 候選結果

### 採用 CQS

Diff 為 `+13／-19`。Agent 移除同時判斷狀態、修改 Entity、呼叫通知並回傳 tuple 的單筆 Helper：

```csharp
if (RequiresOverdueStatusChange(workItem))
{
    ChangeStatusToOverdue(workItem);
    overdueStatusChangeCount++;
}

var notificationSucceeded = await notificationGateway.SendOverdueAsync(
    workItem,
    cancellationToken);
```

新增的 Query 只回答是否需要變更，Command 只修改狀態：

```csharp
private static bool RequiresOverdueStatusChange(WorkItem workItem) =>
    workItem.Status != "Overdue";

private static void ChangeStatusToOverdue(WorkItem workItem)
{
    workItem.Status = "Overdue";
}
```

`SendOverdueAsync` 仍是會回傳 `bool` 的 Command，批次方法也仍回傳三項摘要。這兩處保留明確的 CQS 例外，沒有為了形式上的純度改壞既有契約。主要代價是增加一個逾期判斷與一個狀態變更 Helper，但通知順序在批次流程中比基準更直接。

### 採用參數／DRY

Diff 為 `+50／-33`。兩個 Helper 的參數由 `2 → 0` 與 `2 → 1`，但依賴沒有消失：

```csharp
var processor = new OverdueBatchProcessor(
    dueIncompleteWorkItems,
    notificationGateway,
    cancellationToken);

var processingSummary = await processor.ProcessDueIncompleteWorkItemsAsync();
```

三個參數被移到 `OverdueBatchProcessor` 建構點。候選另加入 `OverdueBatchProcessor`、`OverdueProcessingSummary` 與 `OverdueProcessingResult` 三個私有型別，用 `Record` 集中三項摘要更新。

這份候選確實讓加總知識集中，也讓 tuple 變成具名型別。代價是 Gateway 與 CancellationToken 從 Helper 簽章消失，閱讀者必須進入私有處理器才能確認依賴；單次 Action 也多出三個型別與更多跳轉。缺乏第二個使用情境時，這份結構成本不值得成為預設。

### 採用失敗／副作用

Diff 為 `+12／-3`。Agent 將批次方法改名為 `ApplyOverdueStatusesAndAttemptNotificationsAsync`，用名稱直接揭露兩項副作用，並回傳私有結果：

```csharp
var processingResult = await ApplyOverdueStatusesAndAttemptNotificationsAsync(
    dueIncompleteWorkItems,
    cancellationToken);

var processingSummary = new ProcessOverdueResponse(
    processingResult.OverdueStatusChangeCount,
    processingResult.NotificationAttemptCount,
    processingResult.NotificationFailureCount);
```

這份候選讓方法名稱更誠實，也把公開 HTTP DTO 留在 Controller Action。代價是新增一個與 `ProcessOverdueResponse` 擁有相同三欄的私有 `OverdueProcessingResult`，再做一次逐欄映射。目前沒有第二個輸出邊界需要這份隔離，重複的是資料形狀，不是已證明會獨立變更的知識。

## 結構量測

Codebase Knowledge Graph 對基準與三份候選分別重新索引。Complexity 只作結構訊號，不作 Clean Code 分數。

| 版本 | 批次方法參數 | 批次 Cyclomatic／Cognitive | 單筆或狀態 Helper | 私有新增型別 | Diff |
|---|---:|---:|---:|---:|---:|
| 基準 | 2 | 3／5 | 1 個混合 Helper | 0 | — |
| CQS 優先 | 2 | 3／5 | 1 Query＋1 Command | 0 | `+13／-19` |
| 參數／DRY 優先 | 0，依賴移到三參數建構點 | 1／1 | 1 個單參數混合 Helper | 3 | `+50／-33` |
| 副作用／失敗優先 | 2 | 3／5 | 1 個混合 Helper | 1 | `+12／-3` |

參數／DRY 候選的批次方法 Complexity 降低，是因為摘要判斷移到 `OverdueProcessingSummary.Record`；條件沒有消失。CQS 候選的 Complexity 與基準相同，卻讓狀態 Query、狀態 Command 與通知 Command 的順序直接出現在同一個批次責任裡。

## 主流程驗證

基準與三份候選都由主流程在正常主機依序執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive
.\scripts\run-series-baseline-smoke.ps1
git diff --check
```

| Gate | 基準 | CQS | 參數／DRY | 副作用／失敗 |
|---|---|---|---|---|
| Locked Restore | 通過 | 通過 | 通過 | 通過 |
| Release Build | 0 Warning、0 Error | 0 Warning、0 Error | 0 Warning、0 Error | 0 Warning、0 Error |
| 全套測試 | 9／9 | 9／9 | 9／9 | 9／9 |
| Format Check | 通過 | 通過 | 通過 | 通過 |
| NuGet Vulnerability Audit | 未回報易受攻擊套件 | 未回報易受攻擊套件 | 未回報易受攻擊套件 | 未回報易受攻擊套件 |
| HTTP Smoke | 通過 | 通過 | 通過 | 通過 |
| 首次 Smoke | 處理 2、通知 2 | 處理 2、通知 2 | 處理 2、通知 2 | 處理 2、通知 2 |
| 第二次 Smoke | 處理 0、仍通知 2 | 處理 0、仍通知 2 | 處理 0、仍通知 2 | 處理 0、仍通知 2 |
| `git diff --check` | 通過 | 通過 | 通過 | 通過 |
| 最終 Worktree | 乾淨 | 乾淨 | 乾淨 | 乾淨 |

這些 Gate 證明已涵蓋的行為沒有漂移，也證明三份候選都能執行；它們不能替人工 Review 判斷哪個結構較適合目前 Repository。

## 人工 Review

| 版本 | 決策 | 改善 | 主要成本 |
|---|---|---|---|
| CQS 優先 | 接受 | 移除同時 Query、修改、通知與回傳 tuple 的 Helper；副作用順序更直接 | 新增兩個小 Helper；Gateway 與批次摘要仍是合理的 CQS 例外 |
| 參數／DRY 優先 | 保留證據，不採用 | Helper 表面參數減少，摘要更新知識集中 | 依賴移到建構點，新增三個私有型別與更多跳轉 |
| 副作用／失敗優先 | 保留證據，不採用 | 名稱直接揭露狀態與通知副作用 | 私有結果與公開 DTO 三欄重複，增加尚無第二個邊界支持的映射 |

本次接受 CQS 候選，不代表 CQS 永遠優先。決策順序仍是：先固定可觀察行為、失敗語意與副作用，再挑能改善主要閱讀路徑的最小結構。若嚴格 CQS 會把可預期失敗改成例外、讓結果消失，或逼出更多沒有變更理由的物件，應保留明確例外。

本篇只使用最貼近問題的 `N — Non-Surprising Behavior 符合預期`。User 在交付 Agent 前先固定 false、未知例外、取消、重跑與通知／儲存順序，讓每份「看起來更乾淨」的候選都不能偷偷換掉系統答案。

Day 8 接受版本目前沒有合併到 `series-v2`。Day 9 應從 Commit `a9c49346e2f416b7bceb3311c8a925d9301ef78a` 建立隔離 Worktree，接著比較一次大重寫與可逐步 Revert 的清理序列。
