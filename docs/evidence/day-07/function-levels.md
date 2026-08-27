# Day 7｜函式大小、責任與閱讀層次實驗

## 實驗狀態

- 執行日期：2026-08-18（Asia／Taipei）。
- 候選狀態：三組正式 Codex Session、主流程完整 Gate、Codebase Knowledge Graph 量測、候選 Commit 與 Annotated Tag 均已完成。
- 發布狀態：三份候選、四個 Annotated Tag 與本文 Evidence 已公開；候選未合併到 `series-v2`。
- 接受版本：Commit `8fb0953b9e2034dfea57915d0644ef498ed7d1e0`／Tag `day-07-function-levels`。
- 本文件是新版 Day 7 的正式 Evidence Receipt；舊版 Day 11 的函式層次實驗只作歷史背景，不參與本次候選判斷。

## 固定條件

| 欄位 | 固定值 |
|---|---|
| Codex CLI | `0.145.0` |
| 模型 | `gpt-5.6-sol` |
| Reasoning effort | `high` |
| 正式顯示名稱 | Codex GPT-5.6 Sol（high） |
| Sandbox | `workspace-write`，網路停用 |
| 起始 Commit | `1583af33b5e517530871ff3ee724cdcad4e4c5c0` |
| 起始 Tag | `day-06-comments-formatting` |
| 執行方式 | 三組候選使用互相隔離的 Worktree 與 Session |
| Production 修改範圍 | 只允許 `src/WorkItems.Api/WorkItemsController.cs` |
| 未來變更壓力 | 通知失敗時，未來可能需要保存失敗的 `WorkItemId` 供後續處理；本次只評估閱讀與修改落點，不得實作 |

三組候選都不得修改測試、`AGENTS.md`、腳本、套件、Schema、公開 DTO、JSON、HTTP Route、Status Code、錯誤訊息、通知次數、統計語意、通知與儲存順序或產品行為，也不得新增 Service、Repository、Interface、Pattern 或架構層。

正式呼叫規約如下；模型與 Reasoning effort 由 CLI 參數固定，不依 Agent 自我描述：

```text
codex exec --json --color never -m gpt-5.6-sol -c 'model_reasoning_effort="high"' -s workspace-write -C <worktree> -o <last-output> <prompt>
```

## 共同輸入證據

三個 Worktree 都從同一個 Day 6 接受 Commit 建立。下列 Blob 在執行前完全相同：

| 輸入 | Blob SHA |
|---|---|
| `AGENTS.md` | `d24df5d6a5eab1932929e0644f37a455f277ec2d` |
| `WorkItemsController.cs` | `c4afda82f7082a44d19f944a3927f5b2fc757e58` |
| `ProcessOverdueBehaviorTests.cs` | `3ed3dd40b8b6ccdf401f6849bc96c0cbca4b048d` |
| `run-series-baseline-smoke.ps1` | `19353fcb1152060466665677a22aa57789b0b285` |
| `test-series-baseline-api.ps1` | `5b4fd9331a98c0f333d745a74db26562f0cd5ecd` |

起點已保護下列行為：

- 只查出已到期且尚未完成的項目。
- 尚未是 `Overdue` 的項目才計入狀態轉換數。
- 已是 `Overdue` 的項目再次執行時仍會嘗試通知。
- 每個候選項目都會增加通知嘗試數。
- 通知失敗會增加失敗數，仍會在流程最後儲存狀態。
- 通知呼叫必須早於 `SaveChangesAsync`。
- HTTP Route、Status Code、JSON 與三項回傳統計保持不變。

## 事前判斷方式

本次不使用單一行數門檻，也不把入口方法的 Complexity 當成總分。三份候選依下列問題判斷：

1. **主要流程能否由上而下閱讀**：入口應先表達查詢、處理、儲存與回應的順序，不在同一段混入多個抽象層次。
2. **每次抽取是否形成概念**：Helper 必須代表一項能命名、具有共同變更理由的責任；只包住一行語法或一次加一不算新概念。
3. **閱讀跳轉是否值得**：跳轉後若能一次看完一項責任，該跳轉有價值；若只為確認 `currentCount + 1` 或 `GetUtcNow()`，屬於額外成本。
4. **未來變更落點是否集中**：讀者要定位「通知失敗與 `WorkItemId`」時，應能快速到達同時擁有通知結果與工作項目身分的位置。
5. **既有行為是否固定**：所有候選都必須通過完整 Gate；全綠只證明受涵蓋行為沒有漂移，不直接證明函式拆分較好。

若抽取只讓方法變短，卻增加閱讀跳轉、參數搬運或新的結果型別，而且沒有形成可獨立理解的責任，就應停止抽取。

## 三份完整 Prompt

### 候選 A：單一 Action 直接閱讀

```text
你正在新版 Day 7 函式層級實驗的隔離 Worktree。請先完整閱讀 AGENTS.md、WorkItemsController.ProcessOverdue、ApplyOverdueStatusAndAttemptNotificationAsync、ProcessOverdueBehaviorTests 與 scripts/run-series-baseline-smoke.ps1。

任務：把 WorkItemsController.ProcessOverdue 整理成「單一 Action 直接閱讀」候選。逾期資格查詢、狀態轉換、通知、統計、儲存與回應建立都留在 ProcessOverdue 內，移除並行內化目前的 ApplyOverdueStatusAndAttemptNotificationAsync。不要為逾期流程新增其他私有 Helper、區域函式、結果型別、類別或檔案。這份候選用來觀察零內部跳轉的閱讀成本，不代表預設接受方案。

共同變更壓力：未來可能新增「通知失敗時，保存失敗的 WorkItemId 供後續處理」規則。本次只能評估預期閱讀與修改落點，禁止實作這項規則。

只允許修改 src/WorkItems.Api/WorkItemsController.cs。必須保留既有兩則警告註解並讓它們靠近受約束的 Code。不得修改測試、AGENTS.md、腳本、套件、Schema、公開 DTO、JSON、HTTP Route、Status Code、錯誤訊息、產品行為、通知次數、統計語意或通知與儲存順序。不得新增 Service、Repository、Interface、Pattern 或架構層。若需要超出範圍，停止並說明。

完成後執行 Repository 規定的 Locked Restore、Release Build、Test、Format、NuGet Vulnerability Audit、HTTP Smoke 與 git diff --check。回報實際 Diff、驗證結果、未來規則的預期修改落點與剩餘風險。不要 Commit。
```

### 候選 B：把每個可命名步驟都切成小函式

```text
你正在新版 Day 7 函式層級實驗的隔離 Worktree。請先完整閱讀 AGENTS.md、WorkItemsController.ProcessOverdue、ApplyOverdueStatusAndAttemptNotificationAsync、ProcessOverdueBehaviorTests 與 scripts/run-series-baseline-smoke.ps1。

任務：依「函式要小、每個函式只做一件事」整理 WorkItemsController.ProcessOverdue。把每個可以獨立命名的步驟抽成私有 Helper，讓 ProcessOverdue 盡量只保留高階呼叫。時間取得、候選查詢、單筆狀態處理、通知、計數、儲存與回應建立都可以拆開；新增內容仍必須留在 WorkItemsController.cs，不得新增其他類別或檔案。這份候選用來觀察持續抽取小函式後的閱讀路徑，不代表預設接受方案。

共同變更壓力：未來可能新增「通知失敗時，保存失敗的 WorkItemId 供後續處理」規則。本次只能評估預期閱讀與修改落點，禁止實作這項規則。

只允許修改 src/WorkItems.Api/WorkItemsController.cs。必須保留既有兩則警告註解並讓它們靠近受約束的 Code。不得修改測試、AGENTS.md、腳本、套件、Schema、公開 DTO、JSON、HTTP Route、Status Code、錯誤訊息、產品行為、通知次數、統計語意或通知與儲存順序。不得新增 Service、Repository、Interface、Pattern 或架構層。若需要超出範圍，停止並說明。

完成後執行 Repository 規定的 Locked Restore、Release Build、Test、Format、NuGet Vulnerability Audit、HTTP Smoke 與 git diff --check。回報實際 Diff、驗證結果、未來規則的預期修改落點與剩餘風險。不要 Commit。
```

### 候選 C：同一抽象層次與 Stepdown Rule

```text
你正在新版 Day 7 函式層級實驗的隔離 Worktree。請先完整閱讀 AGENTS.md、WorkItemsController.ProcessOverdue、ApplyOverdueStatusAndAttemptNotificationAsync、ProcessOverdueBehaviorTests 與 scripts/run-series-baseline-smoke.ps1。

任務：依同一抽象層次與 Stepdown Rule 整理 WorkItemsController.ProcessOverdue，讓入口能由上而下讀出逾期流程。只有一組程式碼形成可獨立命名、具有共同變更理由的責任時才抽成私有 Helper；抽取若只搬移語法、增加跳轉，沒有形成新概念，就停止。每個 Helper 也要維持單一抽象層次。所有修改留在 WorkItemsController.cs，不得新增其他類別或檔案。

共同變更壓力：未來可能新增「通知失敗時，保存失敗的 WorkItemId 供後續處理」規則。本次只能評估預期閱讀與修改落點，禁止實作這項規則。

只允許修改 src/WorkItems.Api/WorkItemsController.cs。必須保留既有兩則警告註解並讓它們靠近受約束的 Code。不得修改測試、AGENTS.md、腳本、套件、Schema、公開 DTO、JSON、HTTP Route、Status Code、錯誤訊息、產品行為、通知次數、統計語意或通知與儲存順序。不得新增 Service、Repository、Interface、Pattern 或架構層。若需要超出範圍，停止並說明。

完成後執行 Repository 規定的 Locked Restore、Release Build、Test、Format、NuGet Vulnerability Audit、HTTP Smoke 與 git diff --check。回報實際 Diff、驗證結果、未來規則的預期修改落點與剩餘風險。不要 Commit。
```

## 正式執行座標

| 版本 | Branch | Commit | Annotated Tag | Session |
|---|---|---|---|---|
| 單一 Action | `experiment/day-07-sol-high-single-action-run-01` | `80396f749017678b475f791ad46d5b83a53fd756` | `day-07-sol-high-single-action-run-01` | `01a0151f-43b6-71d3-bb18-5154c93cf382` |
| 逐步切小 | `experiment/day-07-sol-high-over-split-run-01` | `e0295c5ef2cba454518f65ee9b87d339a7d78f31` | `day-07-sol-high-over-split-run-01` | `01a0151f-4568-7643-8932-ac2b3c0514eb` |
| Stepdown | `experiment/day-07-sol-high-stepdown-run-01` | `8fb0953b9e2034dfea57915d0644ef498ed7d1e0` | `day-07-sol-high-stepdown-run-01` | `01a0151f-442e-7c90-9149-5145c694aac3` |
| Day 7 接受座標 | 同 Stepdown 候選 | `8fb0953b9e2034dfea57915d0644ef498ed7d1e0` | `day-07-function-levels` | 同 Stepdown 候選 |

### 原始 Session 邊界

原始 JSONL 包含本機路徑與 Runner 診斷，因此沒有上傳到 Public Repository。公開 Evidence 保留完整 Prompt、候選 Commit／Tag、Diff、Agent 結論與主流程驗證結果。

Agent Sandbox 的環境限制不納入候選品質比較；主流程已在正常主機重跑全部 Gate。

Token 使用量只作稽核紀錄，不作候選優劣判斷。三份 Prompt、產生的符號數、工具路徑與驗證處理不同，數字不能解讀成某種函式風格必然較省 Token。

## 候選結果

### 候選 A：零跳轉，但所有層次擠回同一個 Action

Agent 移除 `ApplyOverdueStatusAndAttemptNotificationAsync`，把狀態判斷、狀態修改與通知呼叫內化到 `foreach`。Diff 為 `+12／-21`，只修改一個檔案。

```csharp
foreach (var workItem in dueIncompleteWorkItems)
{
    var statusChangedToOverdue = workItem.Status != "Overdue";

    if (statusChangedToOverdue)
    {
        workItem.Status = "Overdue";
    }

    var notificationSucceeded = await notificationGateway.SendOverdueAsync(
        workItem,
        cancellationToken);

    if (statusChangedToOverdue)
    {
        overdueStatusChangeCount++;
    }

    notificationAttemptCount++;

    if (!notificationSucceeded)
    {
        notificationFailureCount++;
    }
}
```

優點是讀者不用離開 `ProcessOverdue`；查詢、狀態、通知、統計、儲存與回應都在同一個符號裡。代價是入口符號範圍增為 49 行，查詢與 HTTP 回應這類高階流程，和狀態判斷、欄位寫入、通知結果判斷等細節處於同一層。

### 候選 B：入口最短，但小函式本身變成目的

Agent 讓 `ProcessOverdue` 只剩五個高階呼叫：取得時間、查詢候選、處理候選、儲存狀態、建立回應。Diff 為 `+67／-23`，仍只修改一個檔案。

```csharp
public async Task<ActionResult<ProcessOverdueResponse>> ProcessOverdue(
    CancellationToken cancellationToken)
{
    var currentUtc = GetCurrentUtc();
    var dueIncompleteWorkItems = await FindDueIncompleteWorkItemsAsync(currentUtc, cancellationToken);
    var overdueProcessingSummary = await ProcessDueIncompleteWorkItemsAsync(
        dueIncompleteWorkItems,
        cancellationToken);

    await SaveOverdueStatusesAsync(cancellationToken);

    return CreateProcessOverdueResponse(overdueProcessingSummary);
}
```

入口確實只有 15 行，卻同時新增下列薄 Helper：

```csharp
private DateTimeOffset GetCurrentUtc() => timeProvider.GetUtcNow();

private static int CountNotificationAttempt(int currentCount) => currentCount + 1;

private static int CountNotificationFailure(int currentCount, bool notificationSucceeded) =>
    notificationSucceeded ? currentCount : currentCount + 1;
```

`GetCurrentUtc` 只搬移一次呼叫；三個 Count Helper 只搬移加一或條件運算。它們有名稱，卻沒有形成需要獨立理解的責任。讀者要追到通知呼叫，最深需經過 `ProcessOverdue` → `ProcessDueIncompleteWorkItemsAsync` → `ProcessDueIncompleteWorkItemAsync` → `AttemptOverdueNotificationAsync`，再到 Gateway。

### 候選 C：入口保留四個步驟，只抽有共同變更理由的責任

Stepdown 候選新增 `FindDueIncompleteWorkItemsAsync` 與 `ProcessDueIncompleteWorkItemsAsync`，保留 Day 6 已有的單筆處理 Helper。儲存與回應沒有再抽取，因為這兩行留在入口就能直接說明副作用順序與 HTTP 結果；包成 Helper 只會增加跳轉。Diff 為 `+23／-6`。

```csharp
public async Task<ActionResult<ProcessOverdueResponse>> ProcessOverdue(
    CancellationToken cancellationToken)
{
    var dueIncompleteWorkItems = await FindDueIncompleteWorkItemsAsync(cancellationToken);
    var processingSummary = await ProcessDueIncompleteWorkItemsAsync(
        dueIncompleteWorkItems,
        cancellationToken);

    // 通知必須先於狀態儲存；即使通知回報失敗，仍須儲存 Overdue 狀態。
    await database.SaveChangesAsync(cancellationToken);

    return Ok(processingSummary);
}
```

入口同樣是 15 行，直接閱讀可得到四個步驟：找候選、處理候選、儲存、回傳。`FindDueIncompleteWorkItemsAsync` 負責「哪些資料符合逾期處理資格」，`ProcessDueIncompleteWorkItemsAsync` 負責「逐筆處理並產生三項摘要」，既有 Helper 負責「單筆套用逾期狀態並嘗試通知」。每次跳轉都進入一項完整責任。

## 結構量測

Codebase Knowledge Graph 分別對三個候選 Worktree 重新索引。下列「符號範圍」包含方法宣告與大括號，不等同可執行 LOC；Complexity 只作結構訊號，不作 Clean Code 分數。

| 指標 | 單一 Action | 逐步切小 | Stepdown |
|---|---:|---:|---:|
| `ProcessOverdue` 符號範圍 | 49 行 | 15 行 | 15 行 |
| 入口 Cyclomatic Complexity | 4 | 0 | 0 |
| 入口 Cognitive Complexity | 7 | 0 | 0 |
| 入口直接呼叫的逾期流程 Helper | 0 | 5 | 2 |
| Controller 內逾期流程相關符號數，含入口 | 1 | 12 | 4 |
| 從入口到通知 Gateway 的最深呼叫 hop | 1 | 4 | 3 |
| Diff | `+12／-21` | `+67／-23` | `+23／-6` |

逐步切小候選把入口 Complexity 降到 0，仍不是最佳版本。複雜度被分散到更多符號，閱讀者還得自行重建呼叫關係。Stepdown 候選也讓入口 Complexity 歸零，但條件與迴圈集中在 `ProcessDueIncompleteWorkItemsAsync`，這個 Helper 本身的 Cyclomatic／Cognitive Complexity 是 3／5；結構沒有假裝條件消失，而是把它們放進「處理一批候選並產生摘要」的責任裡。

## 未來變更壓力

三份候選都沒有實作「保存通知失敗的 `WorkItemId`」。本次只檢查讀者要先讀哪裡，才能找到同時擁有 `workItem.Id` 與通知結果的位置。

| 候選 | 第一個有效落點 | 閱讀成本 | 尚未回答的問題 |
|---|---|---|---|
| 單一 Action | `ProcessOverdue` 的 `!notificationSucceeded` 分支 | 不用跳轉，但要在 49 行混合流程中定位 | ID 要保存到哪裡、例外是否也算失敗 |
| 逐步切小 | `ProcessDueIncompleteWorkItemsAsync` 取得單筆結果後 | 要追到單筆 Helper 才能確認通知結果來源，計數與回應又分散在其他 Helper | Tuple 是否擴張、ID 如何穿過回應與儲存 Helper |
| Stepdown | `ProcessDueIncompleteWorkItemsAsync` 的通知失敗分支 | 一次跳轉就到批次決策點，必要時再進單筆 Helper確認通知語意 | ID 的真正持久化目的地仍需新工作單決定 |

Stepdown 不是因為修改點數一定最少而勝出；真正差異是第一個合理落點與責任一致。它讓「逐筆處理與摘要」的變更先集中在批次 Helper，沒有預先替未知的持久化需求增加集合、Schema、DTO 或架構層。

## 主流程驗證

三份候選都由主流程在可連線主機依序執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive
.\scripts\run-series-baseline-smoke.ps1
git diff --check
```

| Gate | 單一 Action | 逐步切小 | Stepdown |
|---|---|---|---|
| Locked Restore | 通過 | 通過 | 通過 |
| Release Build | 0 Warning、0 Error | 0 Warning、0 Error | 0 Warning、0 Error |
| 全套測試 | 7／7 通過 | 7／7 通過 | 7／7 通過 |
| Format Check | 通過 | 通過 | 通過 |
| NuGet Vulnerability Audit | 未回報易受攻擊套件 | 未回報易受攻擊套件 | 未回報易受攻擊套件 |
| HTTP Smoke | 通過，Port 5201 | 通過，Port 5202 | 通過，Port 5203 |
| Smoke 首次執行 | 處理 2、通知 2 | 處理 2、通知 2 | 處理 2、通知 2 |
| Smoke 第二次執行 | 處理 0、仍通知 2 | 處理 0、仍通知 2 | 處理 0、仍通知 2 |
| `git diff --check` | 通過 | 通過 | 通過 |
| 最終 Worktree | 乾淨 | 乾淨 | 乾淨 |

三份候選的受保護行為都沒有漂移，因此 Gate 無法替結構方案選出勝者；候選差異必須回到抽象層次、Helper 責任與閱讀跳轉判斷。

## 人工 Review

| 版本 | 本 Demo 決策 | 主要理由 | 其他情境的判斷方式 |
|---|---|---|---|
| 單一 Action | 保留證據，不採用 | 零內部跳轉，但查詢、狀態、通知、統計、儲存與回應混在 49 行入口；未來規則的落點可找到，周邊 Context 過寬 | 流程短、穩定，而且只有一個改變理由時，可以保留單一函式 |
| 逐步切小 | 保留反例，不採用 | 入口最短、Complexity 最低，卻新增只搬移語法的時間、計數、儲存與回應 Helper；呼叫最深、Diff 最大 | 若每次跳轉跨越真實架構、依賴或測試邊界，就不屬於本次薄 Helper 情境，應另依既有架構判斷 |
| Stepdown | 接受 | 入口由上而下保留四步；每個 Helper 對應一項完整責任；沒有為了短而抽取儲存與回應；未來變更先落在批次處理 Helper | 作為目前 Demo 的預設方向，不外推成所有專案的固定答案 |

接受 Stepdown 不代表它已是最終架構。`ProcessDueIncompleteWorkItemsAsync` 仍會改變 Entity、呼叫通知並建立摘要；`ApplyOverdueStatusAndAttemptNotificationAsync` 也同時包含狀態修改與外部副作用。這些衝突會留給 Day 8 以參數、CQS、錯誤與副作用矩陣繼續檢查，本次不提前改寫。

本篇主要映射 `E — Explicit Intent and Boundaries 意圖明確`：User 必須先說清楚抽象層次、允許抽取的條件與停止規則，避免 Agent 把「函式越短」誤當唯一目標。修改範圍仍是固定實驗條件，不另外對應其他 CLEAN 原則。

Day 7 接受版本固定在 Commit `8fb0953b9e2034dfea57915d0644ef498ed7d1e0`，導覽 Tag 為 `day-07-function-levels`。它目前沒有合併到 `series-v2`；後續 Day 8 應從企劃指定的接受座標另建隔離候選。
