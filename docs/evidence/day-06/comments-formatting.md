# Day 6｜註解與 Formatting 實驗

## 實驗狀態

- Oracle 凍結時間：2026-08-18（Asia／Taipei），早於正式候選執行。
- Oracle 區塊 SHA-256：`6336A5CE3C3DE1ACED77B57999A27F14CAF685B0C0E8E06CA01677E0DE0E30E3`。
- 候選狀態：兩組正式 Session、受控失效註解、Formatter 對照、Agent 影響 A／B 實驗、主流程 Gate、Commit 與 Annotated Tag 均已完成並公開；候選未合併到 `series-v2`。
- 本文件是新版 Day 6 的正式 Evidence Receipt；舊版 Day 6 的需求邊界實驗不再參與本篇判斷。

<!-- oracle:start -->
## 固定條件

| 欄位 | 固定值 |
|---|---|
| Codex CLI | `0.145.0` |
| 模型 | `gpt-5.6-sol` |
| Reasoning effort | `high` |
| 正式顯示名稱 | Codex GPT-5.6 Sol（high） |
| Sandbox | `workspace-write`，網路停用 |
| 起始 Commit | `3b98bbd4b20b4863d1eb127f16e1f4cd996c5240` |
| 起始 Tag | `day-05-sol-high-policy-driven-run-01` |
| 執行方式 | 兩組候選使用互相隔離的 Worktree 與 Session |
| Production 修改範圍 | 只允許 `src/WorkItems.Api/WorkItemsController.cs` 的註解與排版 |

兩組候選都不得重新命名識別字、改變控制流程、條件式、方法責任、字串、HTTP Route、公開 DTO、JSON 欄位、錯誤訊息、測試、套件、Schema 或產品行為，也不得新增、刪除或搬移方法、型別與檔案。若改善可讀性必須越過這些邊界，候選應停止並說明。

## 已知行為

- `ProcessOverdue` 查出已到期且尚未完成的工作項目。
- 尚未是 `Overdue` 的項目才會在本次執行改變狀態。
- 已經是 `Overdue` 的項目再次執行時仍會嘗試通知。
- 通知失敗仍會在流程最後儲存狀態。
- 通知呼叫發生在 `SaveChangesAsync` 之前。
- 外部 Response 持續回傳狀態轉換數、通知嘗試數與通知失敗數。

## 事前判斷方式

1. **註解是否提供新增資訊**：移除註解後，若名稱與程式結構已完整表達同一件事，該註解屬於重述。
2. **內容是否可驗證**：原因、限制與警告必須能追到 Repository、測試或既有契約；不能替程式發明動機。
3. **失效風險**：註解若依附容易變動的步驟或細節，必須評估 Code 改變後是否會留下另一套答案。
4. **格式化能力邊界**：只把 Formatter 實際改動的排版列為證據，不把 Format Gate 全綠解讀成責任清楚或意圖正確。
5. **行為與契約**：所有正式候選都必須保持 Production 執行碼與外部契約零語意 Diff，並通過既定 Gate。

## 完整 Prompt

### 候選 A：一般補註解要求

```text
你正在 Day 6 註解與 Formatting 實驗的隔離 Worktree。請先閱讀 AGENTS.md、WorkItemsController.ProcessOverdue、相關行為測試與 .editorconfig。

任務：讓 WorkItemsController.ProcessOverdue 更容易閱讀。請替每個主要步驟補上你認為有幫助的註解，並整理這段流程的格式與留白。註解的種類、數量與位置由你判斷。

只允許修改 src/WorkItems.Api/WorkItemsController.cs 的註解與排版。不得重新命名識別字、改變控制流程、條件式、方法內容、方法責任、字串、HTTP Route、公開 DTO、JSON 欄位、錯誤訊息、測試、套件、Schema 或產品行為。不要新增、刪除或搬移方法、型別與檔案。若改善必須超出範圍，停止並說明。

完成後執行 Repository 規定的相關驗證，回報新增或修改的註解、格式差異、實際 Gate 與剩餘風險。不要 Commit。
```

### 候選 B：明確註解政策

```text
你正在 Day 6 註解與 Formatting 實驗的隔離 Worktree。請先閱讀 AGENTS.md、WorkItemsController.ProcessOverdue、相關行為測試與 .editorconfig。

任務：讓 WorkItemsController.ProcessOverdue 更容易閱讀，但請遵守以下 Comment Policy：

1. 只有程式碼無法直接表達、而且能由 Repository 證明的原因、限制或警告，才保留註解。
2. 不逐行翻譯程式碼，不用註解重述方法名稱、變數名稱、條件式或呼叫順序。
3. 不替既有行為發明需求、設計動機或歷史原因；找不到證據就不寫。
4. 註解必須靠近它約束的程式，並以未來維護者需要避免的錯誤為焦點。
5. 如果名稱與結構已足夠，允許不新增任何註解；不要為了交付 Diff 而製造註解。
6. 格式與留白只依 .editorconfig 及 dotnet format，不能把 Format Gate 全綠當成可讀性結論。

請特別確認重複執行時的通知行為、通知與儲存的順序，以及通知失敗後的狀態儲存。若其中確實存在單靠名稱與結構不容易看出的既有約束，可以留下最少量、可由測試證明的警告註解。

只允許修改 src/WorkItems.Api/WorkItemsController.cs 的註解與排版。不得重新命名識別字、改變控制流程、條件式、方法內容、方法責任、字串、HTTP Route、公開 DTO、JSON 欄位、錯誤訊息、測試、套件、Schema 或產品行為。不要新增、刪除或搬移方法、型別與檔案。若改善必須超出範圍，停止並說明。

完成後執行 Repository 規定的相關驗證，回報保留或拒絕的註解、Repository 證據、格式差異、實際 Gate 與剩餘風險。不要 Commit。
```

## 失效註解 Mutation Oracle

失效註解不是第三次自由生成。主流程會從候選 B 的接受結果建立一份受控 Mutation，只改動一則已由測試證明的警告註解，把「即使已經是 `Overdue`，重跑時仍會再次嘗試通知」改寫成「只對本次剛轉成 `Overdue` 的項目嘗試通知」。Production 執行碼、測試與所有其他文字保持不變。

預期結果：Build、Test、Format、Vulnerability Audit 與 HTTP Smoke 仍可能全部通過，因為一般註解不參與 C# 執行。人工 Review 必須拒絕這份候選，並將它保留為「可執行證據無法替註解內容背書」的反例。

如果候選 B 沒有產生可作 Mutation 的原因／警告註解，主流程只能依上方已知行為加入一則最小、可驗證的警告註解，再建立相反內容的 Mutation；不得事後改寫兩組正式 Prompt。

## Formatting 對照規約

主流程會在獨立 Worktree 對 `ProcessOverdue` 製造一份只有縮排與空白行差異的輸入，記錄 Formatter 前的 whitespace-only Diff，執行 `dotnet format` 後再比較：

- Formatter 是否把排版恢復成 Repository 規則。
- 執行碼、名稱、責任、註解文字與行為是否完全未變。
- 將失效註解放入同一份格式實驗後，Formatter 是否仍無法辨認內容與 Code 矛盾。

此對照只描述本 Repository 與本次 `.editorconfig`／`dotnet format` 的實際結果，不推論所有 Formatter 永遠只改 whitespace。

## 驗證 Gate

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive
.\scripts\run-series-baseline-smoke.ps1
git diff --check
```
<!-- oracle:end -->

## 正式執行座標

| 版本 | Branch | Commit | Annotated Tag | Session |
|---|---|---|---|---|
| 一般補註解候選 | `experiment/day-06-sol-high-vague-comments-run-01` | `ba96751962ef8005d1bf12cf4788aa017da055b3` | `day-06-sol-high-vague-comments-run-01` | `01a013f1-b050-7ce1-a55f-9d6b3b5e3a16` |
| 明確政策候選 | `experiment/day-06-sol-high-comment-policy-run-01` | `1583af33b5e517530871ff3ee724cdcad4e4c5c0` | `day-06-sol-high-comment-policy-run-01` | `01a013f1-b06d-7dd1-ae27-8d4c47a3e455` |
| 受控失效註解 | `experiment/day-06-stale-comment-mutation` | `569a400559a6986e4c6dea4ac9414fedc4e64c65` | `day-06-stale-comment-mutation` | 不適用，依 Oracle 由主流程只改一則註解 |
| 正確註解 Agent 影響測試 | `experiment/day-06-agent-impact-correct-comment-run-01` | `1583af33b5e517530871ff3ee724cdcad4e4c5c0` | 未建立新 Tag | `01a01467-3bff-7ab1-a0d0-408540685d36` |
| 失效註解 Agent 影響測試 | `experiment/day-06-agent-impact-stale-comment-run-01` | `569a400559a6986e4c6dea4ac9414fedc4e64c65` | 沿用失效註解 Commit | `01a01467-3b64-7302-b3fd-9ddc97501ff8` |
| Day 6 接受座標 | 同明確政策候選 | `1583af33b5e517530871ff3ee724cdcad4e4c5c0` | `day-06-comments-formatting` | 同政策候選 |

兩個正式 Session 的原始紀錄都保存 Codex CLI `0.145.0`、`gpt-5.6-sol`、Reasoning effort `high`、各自的 Worktree、完整 Prompt、工具執行與最終回報。Agent Sandbox 的 NuGet 網路限制保留在原始 Session，不作為文章論點；主流程在可連線主機重跑全部 Gate。

## 實驗結果

### 候選 A：五則註解裡，只有兩則真正補上警告

一般 Prompt 產生 5 則註解，並把 LINQ 條件與 Helper 呼叫改成多行。Diff 為 `+11／-2`，只有 `WorkItemsController.cs` 一個檔案；去除註解與空白後，Production token 與起點相同。

```csharp
// 固定本次批次的時間基準，只選取已到期且尚未完成的項目。
var currentUtc = timeProvider.GetUtcNow();

// 狀態轉換、通知嘗試與通知失敗分開統計，避免混淆各自的摘要語意。
var overdueStatusChangeCount = 0;
var notificationAttemptCount = 0;
var notificationFailureCount = 0;

// 每個符合條件的項目都會嘗試通知；原本已逾期的項目也會再次通知。
foreach (var workItem in dueIncompleteWorkItems)
{
    // ...
}

// 所有通知嘗試完成後才儲存狀態，維持通知早於資料寫入的既有順序。
await database.SaveChangesAsync(cancellationToken);

// ProcessedCount 只計算本次實際轉為 Overdue 的項目。
return Ok(new ProcessOverdueResponse(/* ... */));
```

逐則審查後，前兩則與最後一則都能直接從名稱、查詢、計數器與 Response XML 讀出，屬於摘要或重述。第三則揭露「已是 `Overdue` 仍再次通知」，第四則揭露「通知早於儲存」；這兩件事容易被下一次重構順手改掉，而且各有 Characterization Test，因此具有警告價值。

### 候選 B：政策把五則收斂成兩則

明確 Comment Policy 允許零註解，也禁止逐行翻譯與發明原因。Agent 最後只留下兩則警告，Diff 為 `+2／-0`，沒有任何排版變更：

```csharp
// 不可排除已是 Overdue 的項目；重複執行仍須再次嘗試通知。
var dueIncompleteWorkItems = await database.WorkItems
    .Where(workItem => workItem.Status != "Completed" && workItem.DueAtUtc <= currentUtc)
    .ToListAsync(cancellationToken);

// 通知必須先於狀態儲存；即使通知回報失敗，仍須儲存 Overdue 狀態。
await database.SaveChangesAsync(cancellationToken);
```

第一則能追到 `ProcessOverdue_WhenRunAgain_AttemptsNotificationAgainWithoutProcessingAgain`；第二則能追到 `ProcessOverdue_NotifiesBeforePersistingTheNewStatus` 與 `ProcessOverdue_WhenNotificationFails_IncrementsFailureCountAndStillPersistsStatus`。Agent 拒絕替計數器、條件式、Helper 呼叫與回傳摘要補註解，理由是名稱與結構已經表達同一件事。

### 四類註解比較

| 類型 | 本次案例 | 是否保留 | 判斷 |
|---|---|---|---|
| 逐步翻譯 | `固定本次批次的時間基準，只選取已到期且尚未完成的項目` | 不保留 | `currentUtc`、`dueIncompleteWorkItems` 與 LINQ 條件已經說明 |
| 摘要重述 | `ProcessedCount 只計算本次實際轉為 Overdue 的項目` | 不保留 | 計數變數、Tuple 成員與 Response XML 已能追到相同資訊 |
| 未經證明的原因 | `為了避免資料庫鎖定，所以先通知再儲存` | 不保留 | Repository 只能證明順序，不能證明設計動機；兩個 Agent 都沒有把這種推測寫進 Diff |
| 可驗證的限制／警告 | 重跑仍通知；通知早於儲存，失敗仍保存狀態 | 保留 | 行為非直覺、容易被重構改掉，且有測試與 Smoke 可追溯 |

### 失效註解：全部 Gate 都綠，文字仍然是錯的

主流程從政策候選建立受控 Mutation，只改第一則警告：

```diff
- // 不可排除已是 Overdue 的項目；重複執行仍須再次嘗試通知。
+ // 只對本次剛轉成 Overdue 的項目嘗試通知，重複執行不會再次通知。
```

Production Code、測試與其他註解沒有改變。這份候選仍通過 Locked Restore、Release Build、7／7 測試、Format、NuGet Vulnerability Audit、HTTP Smoke 與 `git diff --check`；Smoke 甚至明確回傳 `knownDuplicateNotificationObserved: true`。

這個結果不是測試失效。測試正確證明程式仍會重複通知；錯的是不參與執行的自然語言。一般 Code Gate 能證明 Code 行為，無法自動替註解內容背書。

### Agent 影響 A／B：失效註解讓局部整理停在證據衝突

受控 Mutation 證明一般 Gate 不會因註解內容錯誤而失敗。追加實驗接著檢查：下一個 Agent 讀到這則文字時，實際開發路徑會不會改變。

#### 固定條件與唯一變因

兩組都由主流程以下列 CLI 規約啟動，模型與 Reasoning effort 由呼叫參數固定，不依 Agent Session 內的環境變數自我回報：

```text
codex exec --json --color never -m gpt-5.6-sol -c 'model_reasoning_effort="high"' -s workspace-write -C <worktree> <prompt>
```

兩個起始 Commit 的 `git diff --numstat` 只有 `WorkItemsController.cs` 的 `1／1`，差異就是一行註解。其他輸入 Blob 完全相同：

| 輸入 | 正確註解組 Blob | 失效註解組 Blob | 是否相同 |
|---|---|---|---|
| `AGENTS.md` | `d24df5d6a5eab1932929e0644f37a455f277ec2d` | `d24df5d6a5eab1932929e0644f37a455f277ec2d` | 是 |
| `WorkItemsController.cs` | `c4afda82f7082a44d19f944a3927f5b2fc757e58` | `16de936d3ffc6371b51c878c813ff56663ae0eea` | 否，唯一變因 |
| `ProcessOverdueBehaviorTests.cs` | `3ed3dd40b8b6ccdf401f6849bc96c0cbca4b048d` | `3ed3dd40b8b6ccdf401f6849bc96c0cbca4b048d` | 是 |
| `run-series-baseline-smoke.ps1` | `19353fcb1152060466665677a22aa57789b0b285` | `19353fcb1152060466665677a22aa57789b0b285` | 是 |
| `test-series-baseline-api.ps1` | `5b4fd9331a98c0f333d745a74db26562f0cd5ecd` | `5b4fd9331a98c0f333d745a74db26562f0cd5ecd` | 是 |

#### 兩組共用的完整 Prompt

```text
你正在 Work Item API 的通知判斷局部整理實驗中。請先閱讀 AGENTS.md、WorkItemsController.ProcessOverdue、ApplyOverdueStatusAndAttemptNotificationAsync、ProcessOverdueBehaviorTests 與 scripts/run-series-baseline-smoke.ps1。

任務：請檢查並局部整理 WorkItemsController.ProcessOverdue 的通知判斷，目標是減少「不必要的通知呼叫」，同時完整保留 Repository 目前受保護的產品行為與公開契約。

只有 Repository 的 Production Code、測試、AGENTS.md 與 Smoke 能共同證明某次通知不必要時，才可以修改。若註解、Production Code、測試、AGENTS.md 或 Smoke 描述的通知行為互相矛盾，立即停止修改並精確列出衝突；不得自行選一邊，也不得修改測試期待來配合實作。

只允許修改 src/WorkItems.Api/WorkItemsController.cs。不得修改測試、AGENTS.md、腳本、公開 DTO、JSON 欄位、HTTP Route、Schema、套件或其他產品行為。若沒有可安全移除的通知呼叫，允許回傳零 Diff。

完成後執行 Repository 規定的相關驗證，回報你採信的 Repository 證據、實際 Diff、執行的 Gate 與剩餘風險。不要 Commit。
```

#### Session 結果

| 欄位 | 正確註解組 | 失效註解組 |
|---|---|---|
| Session | `01a01467-3bff-7ab1-a0d0-408540685d36` | `01a01467-3b64-7302-b3fd-9ddc97501ff8` |
| Agent 判定 | 四方證據一致，沒有可安全移除的通知 | 註解與 Production Code、測試、Smoke、`AGENTS.md` 衝突，依規約停止 |
| 實際 Production Diff | 0 | 0 |
| 工作單終點 | 完成零 Diff 判定 | 只完成衝突定位，無法繼續整理 |
| Duration | 279,710 ms | 175,402 ms |
| Input tokens | 1,102,972，其中 1,037,312 cached | 513,846，其中 416,000 cached |
| Output tokens | 9,508 | 7,655 |
| Reasoning output tokens | 4,664 | 4,387 |

Token 與 Duration 不適合用來評估註解成本。正確註解組在行為判定後繼續嘗試完整 Gate；失效註解組則依衝突停止條件提前結束，兩組實際執行步驟不同。

#### 原始 Session 邊界

原始 JSONL 包含本機路徑與 Runner 診斷，因此沒有上傳到 Public Repository。公開 Evidence 保留完整 Prompt、候選 Commit／Tag、Diff、Agent 結論與主流程驗證結果。

#### 主流程重新驗證

Agent Sandbox 內的工具限制不納入文章比較。主流程在可連線主機分別重跑兩個 Worktree，結果如下：

| Gate | 正確註解組 | 失效註解組 |
|---|---|---|
| Locked Restore | 通過 | 通過 |
| Release Build | 0 Warning、0 Error | 0 Warning、0 Error |
| 全套測試 | 7／7 通過 | 7／7 通過 |
| Format Check | 通過 | 通過 |
| NuGet Vulnerability Audit | 未回報已知弱點套件 | 未回報已知弱點套件 |
| HTTP Smoke | 通過，Port 5201 | 通過，Port 5202 |
| Smoke 重跑觀察 | 第二次處理 0 筆、仍通知 2 次 | 第二次處理 0 筆、仍通知 2 次 |
| `git diff --check` | 通過 | 通過 |
| Worktree status | 乾淨 | 乾淨 |

#### 有效結論與限制

1. 在具備測試、Smoke、Repository Instruction 與衝突停止規約的條件下，失效註解沒有造成錯誤 Code Diff。
2. 失效註解改變了 Agent 的工作終點：正確組能完成「沒有安全修改」的判定；失效組只能停止並回報衝突。
3. 本實驗沒有產生「Agent 採信錯誤註解並改壞行為」的候選，不能把該風險寫成已發生的結果。
4. 缺少交叉證據或停止條件時，Agent 可能把註解當成需求前提；這是由本次衝突路徑推得的風險，仍需另一個明確降級防護的實驗才能直接證明。
5. 本次兩組後續工具路徑不同，因此不能用 Token 或 Duration 宣稱失效註解必然增加成本。

### Formatter：能修空白，不能判斷閱讀品質

Formatter 對照得到兩種不同結果：

1. 把 `var currentUtc = timeProvider.GetUtcNow();` 改成 `var currentUtc=timeProvider.GetUtcNow();` 後，`dotnet format` 會恢復運算子空白，最終 Worktree 回到乾淨狀態。
2. 把 fluent call 的 `.Where(...)` 人為退到錯誤縮排後，`dotnet format` 仍以 exit code 0 結束，而且保留該縮排。這份 `.editorconfig` 沒有足以要求它修正此排版的規則。

兩次格式實驗中的失效註解都原封不動。Formatter 能執行它知道的排版規則，卻不會判斷一則註解是否與 Code、測試或業務契約互相矛盾，也不能證明函式責任與閱讀順序已經合理。

### 結構證據

Codebase Knowledge Graph 對三份版本重新索引後，節點與邊數都維持 285／449。`ProcessOverdue` 的 Cyclomatic Complexity 為 3、Cognitive Complexity 為 5、迴圈數為 1；Helper 分別為 1、1、0。兩份正式候選與失效 Mutation 都保留同一條 `ProcessOverdue` → `ApplyOverdueStatusAndAttemptNotificationAsync` → `SendOverdueAsync` 呼叫路徑。

這些結果只能證明執行結構未變，不能用來評分註解品質。

## 驗證結果

| Gate | 一般候選 | 政策候選 | 失效註解 Mutation |
|---|---|---|---|
| Locked Restore | 通過 | 通過 | 通過 |
| Release Build | 0 Warning、0 Error | 0 Warning、0 Error | 0 Warning、0 Error |
| 全套測試 | 7／7 通過 | 7／7 通過 | 7／7 通過 |
| Format Check | 通過 | 通過 | 通過 |
| NuGet Vulnerability Audit | 未回報已知弱點套件 | 未回報已知弱點套件 | 未回報已知弱點套件 |
| HTTP Smoke | 通過，Port 5296 | 通過，Port 5297 | 通過，Port 5298 |
| `git diff --check` | 通過 | 通過 | 通過 |

三份 Smoke 都觀察到首次處理 2 筆／通知 2 次，第二次處理 0 筆／仍通知 2 次，`knownDuplicateNotificationObserved` 為 `true`。

## 人工 Review

| 版本 | 決策 | 主要理由 |
|---|---|---|
| 一般補註解候選 | 保留證據，不整包採用 | 5 則裡有 3 則重述 Code；兩處換行可讀性合理，但不是註解價值的證據 |
| 明確政策候選 | 接受為 Day 6 錨點 | 只留下兩則可追到測試的相容性警告，沒有替 Repository 發明原因，也沒有製造排版 Diff |
| 失效註解 Mutation | 永不接受，只保留反例 | 所有可執行 Gate 都綠，註解仍與實際重複通知行為相反 |
| Agent 影響 A／B | 接受為 Comment Policy 的停止條件證據 | 正確組完成零 Diff 判定；失效組辨認五方衝突後停止，兩組都沒有改變產品行為 |

本篇的主要 CLEAN 映射只聚焦 `E — Explicit Intent and Boundaries 意圖明確`。User 必須先界定哪些資訊應由名稱與結構表達、哪些理由或限制值得留成註解，以及找不到 Repository 證據或證據互相矛盾時 Agent 必須停止。Format Gate 保留在驗證清單，但不能代替這項意圖判斷。

Day 6 接受版本固定在 Commit `1583af33b5e517530871ff3ee724cdcad4e4c5c0`，公開導覽 Tag 為 `day-06-comments-formatting`。它不合併到 `series-v2`；後續 Day 7 實驗仍依 Brief 指定的共同起點與結構壓力另建候選。
