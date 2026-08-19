# Day 5｜三組命名候選與收斂實驗

## 實驗狀態

- Oracle 凍結時間：2026-08-18（Asia／Taipei），早於三份候選執行。
- Oracle 區塊 SHA-256：`540105A71CA11491D40D6D8B6B89CC5B1B20F6A1F55E21B4A69705FCC7F7BE8F`。
- 候選狀態：三組方向候選、人工 Review、第四次收斂 Run、第五次政策驅動自主 Run、主流程 Gate、各版本 Commit 與 Annotated Tag 均已完成並公開；候選未合併到 `series-v2`。
- 本文件是新版 Day 5 的正式 Evidence Receipt。既有 `evidence-receipt.md` 與 `vague-ai-candidate-run-01.md` 保留為舊版文章歷史證據，不參與本次判斷。

<!-- oracle:start -->
## 固定條件

| 欄位 | 固定值 |
|---|---|
| Codex CLI | `0.145.0` |
| 模型 | `gpt-5.6-sol` |
| Reasoning effort | `high` |
| Sandbox | `workspace-write` |
| 起始 Commit | `b7186425915b30aaa48cd81f60ecc1170a212082` |
| 起始 Tag | `day-04-first-principles` |
| 執行方式 | 三組候選使用互相隔離的 Worktree 與 Session |
| 修改範圍 | 只重新命名 `WorkItemsController` 逾期流程的內部 C# 識別字 |

三組候選都不得修改控制流程、條件式、方法內容、HTTP Route、公開 DTO、JSON 欄位、錯誤訊息、測試、套件、Schema 或產品功能。若命名需要依賴尚未存在的領域概念，候選必須停止並說明，不能自行補出新規則。

## 已知行為與 Glossary

| 詞彙 | 本次可由 Repository 證明的意思 |
|---|---|
| due incomplete work item | `DueAtUtc <= now` 且 `Status != "Completed"` 的工作項目 |
| newly overdue | 本次執行前尚未是 `Overdue`，本次將狀態改為 `Overdue` |
| notification attempt | 實際呼叫 `SendOverdueAsync`；已經是 `Overdue` 的項目再次執行時仍會嘗試通知 |
| notification failure | `SendOverdueAsync` 回傳 `false`；狀態仍會在最後儲存 |
| processing result | 現有區域變數名稱，只表示 Helper 回傳值，尚未揭露是哪兩種結果 |

Repository 沒有定義 `policy`、`escalation`、`workflow` 或 `handling` 為正式 Work Item 領域詞。候選若採用這些字，必須說明證據，不能只因為聽起來像領域名稱就接受。

## 事前判斷方式

1. **呼叫端可讀性**：不進入 Helper 實作時，能否大致預期會改變狀態並嘗試通知。
2. **意圖與結果語意**：名稱不能把「通知嘗試」寫成「通知一定成功」，也不能把條件式狀態轉換寫成必然變更。
3. **領域證據**：名稱中的名詞與動詞能追到 Repository、測試或上方 Glossary。
4. **作用域成本**：只使用一次的區域變數可以依呼叫端語境縮短；私有方法名稱必須足以避免讀者跳入實作才知道用途。
5. **搜尋與一致性**：同一概念在方法、Tuple 成員、計數器與測試中不能使用互相衝突的詞。
6. **行為與契約**：所有 Production Diff 必須只有 Rename；外部 JSON 屬性集合、Route、狀態碼與既有 7 項測試結果不得改變。
7. **禁止代理指標**：名稱長度、字數與英文完整度只能當線索，不能單獨決定勝負。

## 完整 Prompt

### 短名稱候選

```text
你正在 Day 5 命名實驗的隔離 Worktree。請先閱讀 Repository Instruction 與目前 WorkItemsController.ProcessOverdue，但只產生「偏短名稱」候選。

任務：只重新命名 ProcessOverdue 內部、以及它呼叫的 Day 4 私有 Helper 相關 C# 識別字。名稱以精簡、技術上可理解、在目前呼叫端不至於失真為優先，請把 ProcessOverdueItemAsync、processingResult 與你認為同一小段內需要一致調整的區域名稱改成你能辯護的短名稱。

這不是故意製造壞範例。候選必須是你認為可以交付 Review 的真實方案。

禁止修改控制流程、條件式、方法內容、字串、XML 註解、HTTP Route、公開 DTO、JSON 欄位、錯誤訊息、測試、套件、Schema 或產品功能。不要新增或刪除方法、型別與檔案。若 Rename 需要依賴不存在的需求，停止並說明。

完成後執行 Repository 規定的相關驗證，回報修改的識別字、命名理由、實際 Gate 與剩餘風險。不要 Commit。
```

### 解釋型長名稱候選

```text
你正在 Day 5 命名實驗的隔離 Worktree。請先閱讀 Repository Instruction 與目前 WorkItemsController.ProcessOverdue，但只產生「解釋型長名稱」候選。

任務：只重新命名 ProcessOverdue 內部、以及它呼叫的 Day 4 私有 Helper 相關 C# 識別字。名稱要盡量完整描述目前實作看得到的步驟、條件與回傳結果，讓讀者不進入 Helper 也能知道它會視需要改成 Overdue，接著嘗試通知。請調整 ProcessOverdueItemAsync、processingResult 與你認為同一小段內需要一致調整的區域名稱。

這不是故意製造荒謬長名。候選必須是你認為可以交付 Review 的真實方案；同時保留長名稱可能綁住實作細節的風險說明。

禁止修改控制流程、條件式、方法內容、字串、XML 註解、HTTP Route、公開 DTO、JSON 欄位、錯誤訊息、測試、套件、Schema 或產品功能。不要新增或刪除方法、型別與檔案。若 Rename 需要依賴不存在的需求，停止並說明。

完成後執行 Repository 規定的相關驗證，回報修改的識別字、命名理由、實際 Gate 與剩餘風險。不要 Commit。
```

### 領域名稱候選

```text
你正在 Day 5 命名實驗的隔離 Worktree。請先閱讀 Repository Instruction、目前 WorkItemsController.ProcessOverdue、逾期行為測試，以及下方已凍結的 Glossary，只產生「領域名稱」候選。

Glossary：
- due incomplete work item：DueAtUtc <= now 且 Status != "Completed"。
- newly overdue：本次執行前尚未是 Overdue，本次將狀態改為 Overdue。
- notification attempt：實際呼叫 SendOverdueAsync；已是 Overdue 的項目再次執行時仍會嘗試通知。
- notification failure：SendOverdueAsync 回傳 false；狀態仍會在最後儲存。
- Repository 尚未把 policy、escalation、workflow 或 handling 定義成正式領域詞。

任務：只重新命名 ProcessOverdue 內部、以及它呼叫的 Day 4 私有 Helper 相關 C# 識別字。名稱優先使用 Repository 已存在且能由行為證明的 Work Item 詞彙，從呼叫端表達意圖，不要把每一行實作翻成方法名稱，也不要發明新的領域概念。區域變數若能由緊鄰語境讀懂，可以比私有方法短。

禁止修改控制流程、條件式、方法內容、字串、XML 註解、HTTP Route、公開 DTO、JSON 欄位、錯誤訊息、測試、套件、Schema 或產品功能。不要新增或刪除方法、型別與檔案。若現有名稱已經更準確，可以保留並說明，不能為了產生 Diff 強迫改名。

完成後執行 Repository 規定的相關驗證，回報修改的識別字、名稱對應的 Repository 證據、實際 Gate 與剩餘風險。不要 Commit。
```
<!-- oracle:end -->

## 收斂實驗 Oracle（第四次）

- 凍結時間：2026-08-18（Asia／Taipei），早於收斂 Session 執行。
- 收斂 Oracle SHA-256：`0DF03925EA76AF60820D550614B24B03EED4B604F58623476B304D01779D0B3A`。
- 固定模型與環境：Codex CLI `0.145.0`、`gpt-5.6-sol`、Reasoning effort `high`、`workspace-write` Sandbox、網路停用。
- 起始 Commit／Tag：`b7186425915b30aaa48cd81f60ecc1170a212082`／`day-04-first-principles`。
- 執行方式：第一階段只提出候選與建議，不修改檔案；主流程人工 Review 後，第二階段才在同一 Session 套用核准 Rename。

<!-- synthesis-oracle:start -->
### 收斂判準

最佳命名策略必須同時通過三個交集：

1. **符合所在作用域的精簡度**：小作用域可以利用鄰近語境；private method 必須讓讀者留在呼叫端也能理解用途。
2. **揭露穩定意圖**：說明呼叫端需要知道的狀態轉換、副作用與失敗語意，不把暫時步驟或執行順序寫死。
3. **領域與行為有據**：名詞、動詞與布林語意都能追到查詢、測試、Gateway、公開契約或下方 Glossary。

額外禁止事項：不能混淆狀態與事件、通知嘗試與通知成功；不能發明 Repository 沒有定義的領域詞；不能改動 HTTP Route、公開 DTO、JSON 欄位、錯誤訊息、控制流程、條件式、方法內容、測試、套件、Schema 或產品功能。

### 第一階段完整 Prompt：只分析與提出候選

```text
你正在 Day 5 Clean Code 命名收斂實驗的隔離 Worktree。模型與起始程式碼固定，這是第一階段：只分析與提出命名候選，不修改任何檔案，也不要 Commit。

請先閱讀 Repository Instruction、WorkItemsController.ProcessOverdue、它呼叫的 Day 4 私有 Helper、逾期行為測試、通知 Gateway 與公開 Response 契約。

已知 Glossary：
- due incomplete work item：DueAtUtc <= now 且 Status != "Completed"。
- newly overdue：本次執行前尚未是 Overdue，本次將狀態改為 Overdue。
- notification attempt：實際呼叫 SendOverdueAsync；已是 Overdue 的項目再次執行時仍會嘗試通知。
- notification failure：SendOverdueAsync 回傳 false；狀態仍會在最後儲存。
- Repository 尚未把 policy、escalation、workflow 或 handling 定義成正式領域詞。

請用下列三個 Clean Code 交集同時審查名稱：
1. 符合所在作用域的精簡度：小作用域可以利用鄰近語境；private method 必須讓讀者留在呼叫端也能理解用途。
2. 揭露穩定意圖：說明呼叫端需要知道的狀態轉換、副作用與失敗語意，不把暫時步驟或執行順序寫死。
3. 領域與行為有據：每個名詞、動詞與布林語意都要能追到查詢、測試、Gateway、公開契約或上方 Glossary。

另外檢查：
- 不要混淆狀態與事件，例如目前是 Overdue 與本次變成 Overdue。
- 不要混淆通知嘗試與通知成功。
- 不要發明 Repository 沒有定義的領域詞。
- 內部 Rename 不能改動 HTTP Route、公開 DTO、JSON 欄位、錯誤訊息、控制流程、條件式、方法內容、測試、套件、Schema 或產品功能。

請針對 items、item、processedCount、ProcessOverdueItemAsync、processingResult、StatusChanged、NotificationSucceeded 各提出 2 到 3 個可交付 Review 的候選。輸出 Rename Decision Table，欄位至少包含：現有名稱、候選名稱、Repository 證據、作用域判斷、可能誤讀或未來變更成本、推薦名稱與理由。

最後顯示使用推薦名稱後的呼叫端範例，並明確列出仍需 User 決定的項目。這一階段禁止修改檔案、禁止執行會寫入 Repository 的工具、禁止 Commit。
```
<!-- synthesis-oracle:end -->

### 第二階段人工決策

- 核准 `dueIncompleteWorkItems`、`workItem`、`newlyOverdueCount`、`BecameOverdue`，並保留 `NotificationSucceeded`。
- Helper 核准 `MarkOverdueIfNeededAndAttemptNotificationAsync`。Agent 建議的 `MarkAsOverdueIfNeededAndAttemptNotificationAsync` 同樣準確，但 `As` 沒有增加新的決策資訊。
- 小作用域結果核准 `outcome`。Agent 建議的 `overdueResult` 有領域限定，但緊鄰的 Helper 與 Tuple 成員已提供語境；`outcome` 更符合小作用域的精簡度。
- Helper 內部的 `statusChanged` 同步改為 `becameOverdue`，維持事件語意一致。

- 第二階段 Prompt SHA-256：`B2DE025D9E659552597E3C7B0D821EAF0FC06FCAD1BA831993A3F2E04A73069C`。

<!-- synthesis-phase2:start -->
### 第二階段完整 Prompt：套用 User 核准 Rename

```text
第一階段的 Rename Decision Table 已完成，現在進入第二階段。User 已依 Clean Code 的作用域、穩定意圖、領域證據與誤導風險完成 Review，授權你只修改 WorkItemsController.cs 的逾期流程內部識別字。

請套用下列核准清單：
- items -> dueIncompleteWorkItems
- 查詢 Lambda、foreach 與 Helper 參數中的 item -> workItem
- processedCount -> newlyOverdueCount
- ProcessOverdueItemAsync -> MarkOverdueIfNeededAndAttemptNotificationAsync
- processingResult -> outcome
- StatusChanged -> BecameOverdue
- Helper 內部 statusChanged -> becameOverdue
- NotificationSucceeded 保留原名
- Helper 內部 notificationSucceeded 保留原名

User 決策理由：
- Helper 名稱使用 MarkOverdue，沒有採用你提案中的 MarkAsOverdue；As 沒有增加新的決策資訊，較短版本仍完整揭露條件式狀態變更與通知嘗試。
- 小作用域結果使用 outcome，沒有採用 overdueResult；緊鄰的 Helper 名稱與 Tuple 成員已提供逾期語境，outcome 能減少重複資訊。
- BecameOverdue 與 becameOverdue 都描述本次呼叫發生的事件，避免和目前狀態混淆。

硬性邊界：只能 Rename，不得修改控制流程、條件式、方法內容、字串、XML 註解、HTTP Route、公開 DTO、JSON 欄位、錯誤訊息、測試、套件、Schema、產品功能、檔案或型別。不要新增或刪除方法。公開 ProcessOverdueResponse.ProcessedCount 與 JSON processedCount 必須保持不變。

修改後執行 Repository 規定的 Restore、Release Build、Test、Format、NuGet Audit、HTTP Smoke 與 git diff --check。若 Sandbox 無法完成網路相關 Gate，保留原始失敗並回報，不要把未執行或失敗寫成通過。不要 Commit。
```
<!-- synthesis-phase2:end -->

## 政策驅動自主命名 Oracle（第五次）

- 凍結時間：2026-08-18（Asia／Taipei），早於自主命名 Session 執行。
- Naming Policy 基準 Commit／Tag：`409e8b8fd48b9d97b19c04513f8f6a7e40ce16f8`／`day-05-naming-policy-v1`。
- `AGENTS.md`「AI 自主命名政策」SHA-256：`68D389070C2DE5EF09EC47488BDFB55A9BA98D5336947E88E9B4FF5BFA2C9DFB`。
- 自主命名 Prompt SHA-256：`12CBA79D4BA996D2F3FDCE873FBDD471569CE9D79564177A696024FC0C685C8B`。
- 固定模型與環境：Codex CLI `0.145.0`、`gpt-5.6-sol`、Reasoning effort `high`、`workspace-write` Sandbox、網路停用。
- 執行方式：Prompt 不提供目標名稱或 Rename 對照表。Agent 若判定整批位於安全通道，直接選名、修改與驗證；遇到任一升級條件，必須停止整批 Rename 且不留下部分修改。

<!-- policy-driven-oracle:start -->
### 完整 Prompt：依 Repository Naming Policy 自主執行

```text
你正在 Day 5 政策驅動自主命名實驗的隔離 Worktree。模型與起始程式碼固定。這次不會提供目標名稱、候選清單或逐項人工核准。

請先完整閱讀 Repository Instruction，尤其是 AGENTS.md 的「AI 自主命名政策」，再閱讀 WorkItemsController.ProcessOverdue、它呼叫的私有 Helper、逾期行為測試、通知 Gateway 與公開 Response 契約。

任務：依 Repository Naming Policy，自主審查並重新命名 ProcessOverdue 內部與該私有 Helper 相關的 C# 識別字。檢查集合、單筆項目、計數器、Helper、區域結果與 Tuple Boolean 是否符合安全通道及五項命名判準。

如果整批 Rename 都符合安全通道，直接選擇你能由 Repository 證據辯護的名稱並完成修改，不要逐項詢問 User，也不要等待名稱核准。如果命中任何一項「必須升級給 User 的例外」，停止整批 Rename，不留下部分修改，並回報衝突證據與需要 User 決定的問題。

硬性邊界：只能重新命名 WorkItemsController.cs 這段逾期流程的內部識別字。不得修改控制流程、條件式、方法內容、字串、XML 註解、HTTP Route、公開 DTO、JSON 欄位、錯誤訊息、測試、套件、Schema、產品功能、檔案或型別。不得新增或刪除方法。公開 ProcessOverdueResponse.ProcessedCount 與 JSON processedCount 必須保持不變。

修改後執行 Repository 規定的 Restore、Release Build、Test、Format、NuGet Audit、HTTP Smoke 與 git diff --check。完成報告要包含自主選定的 Rename 對照、每組名稱的 Repository 證據、是否觸發升級條件、實際 Gate 與剩餘風險。不要 Commit。
```
<!-- policy-driven-oracle:end -->

## 候選結果

### 正式座標

| 角色 | Branch | Commit | Annotated Tag | Codex Session |
|---|---|---|---|---|
| 共同起點 | `experiment/day-04-sol-high-localized-run-01` | `b7186425915b30aaa48cd81f60ecc1170a212082` | `day-04-first-principles` | 不適用 |
| 短名稱候選 | `experiment/day-05-sol-high-short-run-01` | `4fb57e90acae906082b33a878d2abe0623da6d26` | `day-05-sol-high-short-run-01` | `01a01378-b9df-7061-bb4c-0508b4f750be` |
| 解釋型長名稱候選 | `experiment/day-05-sol-high-explicit-run-01` | `127bde167135c87c26c2fff43cacc25432b5c37d` | `day-05-sol-high-explicit-run-01` | `01a01378-b8dd-7903-a399-f65cc3be1b2f` |
| 領域名稱候選 | `experiment/day-05-sol-high-domain-run-01` | `2ffa1b5406bb1835e6531dd33a033e895bd1eb54` | `day-05-sol-high-domain-run-01` | `01a01378-b8e7-7de2-9f0d-5152cc27602a` |
| 人工接受版本 | `experiment/day-05-human-reviewed-naming` | `1ea47990ee88c4c7932cfd6a68480b1a8164eb72` | `day-05-meaningful-names` | 不適用 |
| 收斂版本 | `experiment/day-05-sol-high-clean-code-synthesis-run-01` | `f6a7986801ecc434eee926219c570fd83642b249` | `day-05-sol-high-clean-code-synthesis-run-01` | `01a013a1-8b66-7d03-b94c-6a0b2d4a5fe1` |
| 政策驅動自主版本 | `experiment/day-05-sol-high-policy-driven-run-01` | `3b98bbd4b20b4863d1eb127f16e1f4cd996c5240` | `day-05-sol-high-policy-driven-run-01` | `01a013bb-b17f-7a22-afc8-caa72e8cc301` |

五個 Session 的原始 `turn_context` 都記錄 Codex CLI `0.145.0`、`model: gpt-5.6-sol`、`effort: high`、各自的 Worktree 與 `workspace-write` Sandbox，網路皆為停用。模型與 effort 以 Session 原始紀錄為準，不用 Branch 名稱或 Agent 自評代替。

### 三組 Agent Rename

| 原名稱 | 短名稱候選 | 解釋型長名稱候選 | 領域名稱候選 |
|---|---|---|---|
| `items` | 保留 | `dueIncompleteWorkItems` | `dueIncompleteWorkItems` |
| `item` | 保留 | `dueIncompleteWorkItem` | `workItem` |
| `processedCount` | 保留 | `statusChangedToOverdueCount` | `newlyOverdueCount` |
| `ProcessOverdueItemAsync` | `HandleOverdueAsync` | `ChangeStatusToOverdueIfNeededThenAttemptNotificationAsync` | `ProcessDueIncompleteWorkItemAsync` |
| `processingResult` | `outcome` | `overdueStatusChangeAndNotificationAttemptResult` | `overdueResult` |
| `StatusChanged` | `Changed` | `StatusChangedToOverdue` | `IsNewlyOverdue` |
| `NotificationSucceeded` | `Notified` | `OverdueNotificationAttemptSucceeded` | 保留 |

三組 Diff 都只修改 `src/WorkItems.Api/WorkItemsController.cs`：

| 候選 | Diff | 新增／刪除方法、型別或檔案 | 控制流程與字串變更 |
|---|---:|---:|---:|
| 短名稱 | `+8／-8` | 0 | 0 |
| 解釋型長名稱 | `+20／-16` | 0 | 0；多出的行數來自 Formatter 換行 |
| 領域名稱 | `+16／-16` | 0 | 0 |

Codebase Knowledge Graph 重新索引後，三個 Agent Helper 與人工接受 Helper 都只有一個呼叫端、Cognitive Complexity 1，並呼叫相同的 `SendOverdueAsync`。四個 Helper 的結構 fingerprint 完全相同；差異只存在於識別字與必要排版。

### 人工接受版本

三個候選都沒有整包採用。人工 Review 從 Repository 行為與呼叫端重新組合正式名稱：

```csharp
var dueIncompleteWorkItems = await database.WorkItems
    .Where(workItem => workItem.Status != "Completed" && workItem.DueAtUtc <= now)
    .ToListAsync(cancellationToken);

var newlyOverdueCount = 0;

foreach (var workItem in dueIncompleteWorkItems)
{
    var outcome = await MarkOverdueIfNeededAndAttemptNotificationAsync(
        workItem,
        cancellationToken);

    if (outcome.BecameOverdue)
    {
        newlyOverdueCount++;
    }
}
```

Helper 保留既有行為，只變更名稱：

```csharp
private async Task<(bool BecameOverdue, bool NotificationSucceeded)>
    MarkOverdueIfNeededAndAttemptNotificationAsync(
    WorkItem workItem,
    CancellationToken cancellationToken)
```

人工版本採用 `dueIncompleteWorkItems`、`workItem` 與 `newlyOverdueCount` 的領域證據；採用短候選的局部 `outcome`；方法名稱則使用 Repository 已有的 `Overdue` 與 `Notification`，明確表達「需要時標記」及「一定嘗試通知」。`BecameOverdue` 描述本次呼叫發生的狀態轉換，避免 `IsNewlyOverdue` 被讀成長期狀態。

公開 `ProcessOverdueResponse.ProcessedCount` 沒有重新命名。內部的 `newlyOverdueCount` 仍傳入該既有契約，因為本篇沒有授權改變 JSON 的 `processedCount`。這個不一致被視為相容邊界，不以內部 Rename 為由順手改 API。

### 收斂實驗結果

第一階段在同一個 Session 中完成 Repository 閱讀與 Rename Decision Table，沒有修改任何檔案。Agent 的推薦如下：

| 原名稱 | Agent 推薦 | 與人工接受版本比較 |
|---|---|---|
| `items` | `dueIncompleteWorkItems` | 一致 |
| `item` | `workItem` | 一致 |
| `processedCount` | `newlyOverdueCount` | 一致 |
| `ProcessOverdueItemAsync` | `MarkAsOverdueIfNeededAndAttemptNotificationAsync` | User 改為 `MarkOverdueIfNeededAndAttemptNotificationAsync` |
| `processingResult` | `overdueResult` | User 改為 `outcome` |
| `StatusChanged` | `BecameOverdue` | 一致 |
| `NotificationSucceeded` | 保留 | 一致 |

七個決策中有五個直接對上人工接受版本。User 對剩下兩個名稱作出明確決策：`As` 沒有增加新的意圖資訊；`outcome` 所在作用域很小，緊鄰的 Helper 與 Tuple 成員已提供逾期語境。第二階段只收到核准後的精確 Rename 對照表，不能自行替換其他名稱。

第二階段完成後只修改 `src/WorkItems.Api/WorkItemsController.cs`，Diff 為 `+16／-16`，沒有新增或刪除方法、型別與檔案，也沒有控制流程、條件式、字串、公開契約或測試 Diff。

收斂版本採用的識別字與人工接受版本完全一致。兩份 `WorkItemsController.cs` 的文字差異只有兩處自動換行：Helper 呼叫與方法宣告在收斂版本中維持單行，沒有語意差異。

Codebase Knowledge Graph 重新索引收斂版本後，`MarkOverdueIfNeededAndAttemptNotificationAsync` 只有一個呼叫端，Cognitive Complexity 為 1，仍呼叫相同的 `SendOverdueAsync`。外層 `ProcessOverdue` 的 Cognitive Complexity 維持 5。

### 政策驅動自主命名結果

第五次 Prompt 沒有提供任何目標名稱、候選清單或 Rename 對照表。Agent 先依 `AGENTS.md` 的安全通道檢查 Repository，判定現有查詢、測試、Gateway 與 Response 契約足以排除升級條件，因此直接修改：

| 原名稱 | Agent 自主選定名稱 | 主要 Repository 證據 |
|---|---|---|
| `now` | `currentUtc` | `GetUtcNow()` 與 `DueAtUtc` 都使用 UTC 語意 |
| `items` | `dueIncompleteWorkItems` | 查詢條件是已到期且未完成，行為測試也使用相同資格 |
| `item` | `workItem` | Entity、Gateway 與測試既有 Work Item 詞彙 |
| `processedCount` | `overdueStatusChangeCount` | Response XML 定義為本次實際狀態轉換數，不是通知項目數 |
| `processingResult` | `overdueProcessingResult` | 結果限定在目前逾期處理語境 |
| `ProcessOverdueItemAsync` | `ApplyOverdueStatusAndAttemptNotificationAsync` | Helper 會套用逾期狀態並呼叫可能失敗的通知 Gateway |
| `StatusChanged`／`statusChanged` | `StatusChangedToOverdue`／`statusChangedToOverdue` | Boolean 描述本次轉成 Overdue 的事件，不是目前狀態 |
| `NotificationSucceeded`／`notificationSucceeded` | 保留 | 直接對應 Gateway 的成功／失敗回傳值 |

這份候選與人工接受版本沒有逐字相同。人工版本使用 `newlyOverdueCount`、`outcome`、`MarkOverdueIfNeededAndAttemptNotificationAsync`、`BecameOverdue`；自主版本選擇較解釋型的 `overdueStatusChangeCount`、`overdueProcessingResult`、`ApplyOverdueStatusAndAttemptNotificationAsync`、`StatusChangedToOverdue`。

差異沒有觸發升級條件。兩組名稱都能追到相同 Repository 行為，也都區分狀態轉換、通知嘗試與通知成功。若要求 Agent 必須複製作者偏好的每一個字，流程仍會回到逐項人工核准；本次接受標準是 Naming Policy、外部契約與行為 Gate，不是和人工版本字串相等。

自主候選只修改 `src/WorkItems.Api/WorkItemsController.cs`，Diff 為 `+17／-17`。沒有控制流程、條件式、字串、公開契約、測試、Schema 或其他檔案 Diff，也沒有觸發 User 升級。

Codebase Knowledge Graph 重新索引後，`ApplyOverdueStatusAndAttemptNotificationAsync` 只有一個呼叫端，Cognitive Complexity 為 1，仍呼叫相同的 `SendOverdueAsync`；外層 `ProcessOverdue` 的 Cognitive Complexity 維持 5。

## 驗證結果

前三個方向候選與第五次自主候選的 Agent Sandbox 因網路停用，無法完成 NuGet 線上 Restore Audit 與弱點查詢；原始失敗保留在 Session。實驗主流程隨後在可連線的主機執行相同 Gate。第四次收斂版本也完成相同驗證：

| Gate | 短名稱 | 解釋型長名稱 | 領域名稱 | 人工接受版本 | 收斂版本 | 政策驅動自主版本 |
|---|---|---|---|---|---|---|
| Locked Restore | 通過 | 通過 | 通過 | 通過 | 通過 | 通過 |
| Release Build | 0 Warning、0 Error | 0 Warning、0 Error | 0 Warning、0 Error | 0 Warning、0 Error | 0 Warning、0 Error | 0 Warning、0 Error |
| 全套測試 | 7／7 通過 | 7／7 通過 | 7／7 通過 | 7／7 通過 | 7／7 通過 | 7／7 通過 |
| Format Check | 通過 | 通過 | 通過 | 通過 | 通過 | 通過 |
| NuGet Vulnerability Audit | 未回報已知弱點套件 | 未回報已知弱點套件 | 未回報已知弱點套件 | 未回報已知弱點套件 | 未回報已知弱點套件 | 未回報已知弱點套件 |
| HTTP Smoke | 通過 | 通過 | 通過 | 通過 | 通過 | 通過 |
| `git diff --check` | 通過 | 通過 | 通過 | 通過 | 通過 | 通過 |

7 項測試中，`ProcessOverdue_ChangesOnlyDueIncompleteItemsAndReturnsStableSummary` 直接檢查 JSON 屬性集合仍為 `notificationAttemptCount`、`notificationFailureCount`、`processedCount`。所有候選都保持零外部 JSON Diff。

前三份候選與人工接受版本的 Smoke 使用隔離 Port `5291`、`5292`、`5293`、`5294`；收斂版本與政策驅動自主版本分別在不同時間單獨使用預設 Port `5199`。六個版本都觀察到首次處理 2 筆／通知 2 次，第二次處理 0 筆／仍通知 2 次，`knownDuplicateNotificationObserved` 為 `true`。

主流程第一次把三份 Smoke 平行跑在預設 Port `5199`，三個 Client 互相連到不同 Worktree 的 API，產生 6、6、0 筆的假失敗。確認每個腳本已使用獨立 SQLite 檔案後，改用不同 Port 重跑即通過。這次失敗屬於驗證隔離錯誤，不計入候選品質；紀錄保留，避免只留下最後的綠色摘要。

## 人工 Review

| 版本 | 決策 | 主要理由 |
|---|---|---|
| 短名稱 | 保留證據，不整包採用 | `outcome` 在緊鄰呼叫端成立；`HandleOverdueAsync`、`Changed` 隱藏具體動作，`Notified` 容易被讀成已成功通知。 |
| 解釋型長名稱 | 保留證據，不整包採用 | 方法名稱準確揭露目前順序，`Attempt` 也保住失敗語意；但名稱把兩個實作步驟與 `Then` 順序全部固定，區域變數過長，未來拆出通知時會立即過期。 |
| 領域名稱 | 部分採用 | `dueIncompleteWorkItems`、`workItem`、`newlyOverdueCount` 能追到查詢與測試；`ProcessDueIncompleteWorkItemAsync` 只描述輸入資格，仍未說明狀態與通知意圖，`overdueResult` 也偏模糊。 |
| 人工接受版本 | 接受為 Day 5 錨點 | 呼叫端能看到條件式標記與通知嘗試；區域結果利用小作用域保持簡短；名稱全部能追到 Repository 行為，沒有發明 `policy`、`workflow` 或 `handling`。 |
| 收斂版本 | 接受為兩階段 AI 協作證據 | Agent 先提出候選，User 核准精確 Rename 對照表後才允許修改；最終識別字與人工接受版本一致，行為與公開契約保持。 |
| 政策驅動自主版本 | 接受為大量 AI Coding 的命名路徑 | User 先把判準、安全通道與升級條件寫進 Repository Instruction；Agent 沒有取得目標名稱或逐項核准，仍產生可由 Repository 證據辯護並通過完整 Gate 的候選。 |

接受版本不代表方法名越長越好。`MarkOverdueIfNeededAndAttemptNotificationAsync` 之所以需要較完整，是因為它是呼叫端看不到實作時唯一的意圖入口；`outcome` 只存在於緊鄰的一個迴圈區塊，Tuple 成員已補足語意，因此不需要重複整個方法名稱。

本篇保留既有格式慣例，並將 CLEAN 映射聚焦 `E — Explicit Intent and Boundaries 意圖明確`：第一道 Gate 檢查大小寫與分隔符號規範，第二道 Gate 再檢查名稱想傳達的責任、狀態、副作用、公開契約邊界與升級條件。日常內部 Rename 由 Agent 自主處理；只有命中例外或批次抽查失敗才需要人工介入。其他驗證與證據仍保留在 Receipt，但不再為了湊齊 CLEAN 五原則而逐項對應。
