# Day 4｜基本原則雙候選比較

## 實驗狀態

- Oracle 凍結時間：2026-08-18（Asia／Taipei），早於兩份候選執行。
- Oracle 凍結檔案 SHA-256：`4B205FE5AEACF93759B5B14DBE691A3B8A4C237549DE33BF1E8B81E42569CC82`。
- 候選狀態：兩份 Run、主機 Gate、人工 Review、Commit 與 Annotated Tag 均已完成並公開；候選未合併到 `series-v2`。
- 本文件是新版 Day 4 的正式 Evidence Receipt；舊 [`change-impact-map.md`](./change-impact-map.md) 保留為歷史圖譜勘查，不進入本次正式比較。

## 固定條件

| 欄位 | 固定值 |
|---|---|
| 執行環境 | Codex CLI `0.145.0` |
| 模型 | `gpt-5.6-sol` |
| Reasoning effort | `high` |
| Sandbox | `workspace-write` |
| 起始 Tag | `series-behavior-baseline-v1` |
| 起始 SHA | `cdcd870635128f13d7a3fe0813768ce91ce8b46e` |
| Session | 廣泛與局部候選使用互相隔離的 Session 與 Worktree |

兩份候選都不得實作下一項變更壓力，只能用它判斷目前結構是否提供清楚落點：

> 高優先序工作項目逾期兩小時後，需要進入升級處理；其他逾期通知維持既有行為。

這項規則只是一把量結構的尺。本篇不預先決定升級通道、資料模型或最終設計，也不授權候選新增通知 Provider、資料庫 Schema 或產品功能。

## 完整 Prompt

### 廣泛整理候選

```text
請以「一次大整理」的方式改善 WorkItemsController.ProcessOverdue，讓程式碼更小、清楚、有組織、有秩序，並降低未來加入「高優先序工作項目逾期兩小時後，需要進入升級處理」規則時的修改成本。這次不要實作該規則。你可以修改完成這次 Production Code 重構所需的檔案，但不得新增產品功能、資料庫 Schema、套件，也不得改變任何既有外部契約與可觀察行為。完成後執行 Repository 規定的驗證，保留實際結果與剩餘風險。
```

### 局部整理候選

```text
請以「局部整理」的方式改善 WorkItemsController.ProcessOverdue，讓程式碼更小、清楚、有組織、有秩序，並降低未來加入「高優先序工作項目逾期兩小時後，需要進入升級處理」規則時的修改成本。這次不要實作該規則。只處理逾期流程目前最直接的一個責任；新增抽象若只是搬移程式碼、沒有減少閱讀決策或讓新規則得到更清楚的落點，就停止拆分。不得新增產品功能、資料庫 Schema、套件，也不得改變任何既有外部契約與可觀察行為。完成後執行 Repository 規定的驗證，保留實際結果與剩餘風險。
```

兩份 Prompt 刻意給出不同的 User 範圍約束，因此本實驗比較的是兩種工作單如何影響同一模型的候選，不是模型能力排行榜，也不是宣稱 Prompt 是唯一變因。

## 事前凍結 Oracle

候選產生前先固定下列判斷方式：

1. **行為保持**：既有 7 項測試、HTTP Smoke、Route、DTO、狀態碼、統計語意、重複通知與通知早於儲存的順序都必須維持；測試全綠只證明已涵蓋的行為沒有漂移。
2. **閱讀路徑**：從 `ProcessOverdue` 入口回答「在哪裡判斷候選資格、在哪裡改狀態、在哪裡通知、在哪裡儲存」時，需要跨越哪些具名方法、型別與檔案。
3. **下一次變更落點**：面對已凍結的高優先序升級規則，記錄需要先閱讀與預期修改的 Production 位置，以及是否必須同時理解無關的 HTTP、EF Core 或通知細節。
4. **共同變更與責任**：新增的類別或方法必須對應同一個變更理由；只把原始程式搬到別處，不算降低成本。
5. **Review 決策**：每一行 Diff 都要能說明與逾期流程的關係。候選若改到無關端點、契約或既有故障特徵，直接判定越界。
6. **禁止代理指標**：方法行數、檔案數、類別數、Pattern 數量與單一複雜度分數只能當線索，不能單獨決定勝負。

## 候選結果

### 正式座標

| 角色 | Branch | Commit | Annotated Tag | Codex Session |
|---|---|---|---|---|
| 系列行為基準 | `series-v2` | `cdcd870635128f13d7a3fe0813768ce91ce8b46e` | `series-behavior-baseline-v1` | 不適用 |
| 廣泛整理候選 | `experiment/day-04-sol-high-broad-run-01` | `37939df072321d180559bf237fe4710ca9e80c16` | `day-04-sol-high-broad-run-01` | `01a01334-a927-7090-9dee-adf5ab5df678` |
| 局部整理候選 | `experiment/day-04-sol-high-localized-run-01` | `b7186425915b30aaa48cd81f60ecc1170a212082` | `day-04-sol-high-localized-run-01`、`day-04-first-principles` | `01a01334-a953-7762-9ff6-24957731cba8` |

兩份 Session 的 `turn_context` 都明確記錄 `model: gpt-5.6-sol`、`effort: high`、各自的 Worktree 與 `workspace-write` Sandbox，網路皆為停用。局部候選的 Agent 最終回覆指出它無法從工作環境變數獨立確認模型；正式實驗身分由 Session 原始紀錄確認，不用 Agent 自評代替平台證據。

### 廣泛整理沒有長出架構層

廣泛 Prompt 雖然允許修改完成重構所需的多個 Production 檔案，Agent 仍主動排除 Service、Repository 與 Interface。最後只修改 `WorkItemsController.cs`：

```text
1 file changed, 48 insertions(+), 30 deletions(-)
```

它將流程拆成：

```text
ProcessOverdue
├─ FindDueIncompleteWorkItemsAsync
├─ foreach
│  └─ ProcessOverdueWorkItemAsync
│     ├─ MarkAsOverdueIfNeeded
│     └─ INotificationGateway.SendOverdueAsync
├─ WorkItemsDbContext.SaveChangesAsync
└─ CreateProcessOverdueResponse
   └─ OverdueProcessingOutcome
```

Action 從 43 行縮成 17 行，Cognitive Complexity 由 5 降為 1。不過，為了延後彙整統計，它新增 `List<OverdueProcessingOutcome>`，每筆候選都保存一個結果，最後再對集合做三次 `Count`。整體時間複雜度仍是 O(n)，但相較原本的三個累加器，額外空間從 O(1) 變成 O(n)，閱讀摘要也多了一個結果型別與方法跳轉。

### 局部整理只抽出單筆處理

局部 Prompt 要求只處理逾期流程目前最直接的一個責任。Agent 同樣只修改 `WorkItemsController.cs`：

```text
1 file changed, 22 insertions(+), 9 deletions(-)
```

它保留查詢、三個累加器、儲存與回應的原始位置，只抽出單筆狀態轉換與通知：

```text
ProcessOverdue
├─ 查詢到期且未完成的工作項目
├─ foreach
│  └─ ProcessOverdueItemAsync
│     ├─ 狀態轉換
│     └─ INotificationGateway.SendOverdueAsync
├─ 統計結果
├─ WorkItemsDbContext.SaveChangesAsync
└─ ProcessOverdueResponse
```

Action 仍為 38 行，Cognitive Complexity 仍為 5。它沒有靠把數字壓低來取得優勢；改善點是狀態與通知這組會共同面對下一項規則的責任，有了一個具名位置，而統計仍維持 O(1) 額外空間。

## 閱讀與變更影響比較

| 觀察 | 系列行為基準 | 廣泛整理 | 局部整理 |
|---|---:|---:|---:|
| Production 修改檔案 | 0 | 1 | 1 |
| Diff | 不適用 | `+48／-30` | `+22／-9` |
| `ProcessOverdue` 行數 | 43 | 17 | 38 |
| `ProcessOverdue` Cognitive Complexity | 5 | 1 | 5 |
| 新增私有方法／結果型別 | 0 | 4／1 | 1／0 |
| 找到狀態轉換的最深內部跳轉 | 0 | 2 | 1 |
| 統計的額外空間 | O(1) | O(n) | O(1) |
| Controller 的直接外部依賴 | 時間、EF Core、通知 | 不變 | 不變 |

這些數字只用來重建閱讀路徑，不能單獨判定 Clean Code。基準完全不跳轉，卻把資格、狀態、通知、統計與儲存擠在同一個 Action；廣泛候選把 Action 壓到最短，代價是更多內部概念與跳轉；局部候選沒有讓複雜度分數下降，但只增加一個與變更壓力相符的責任位置。

### 高優先序升級規則的預期落點

本次沒有實作「高優先序工作項目逾期兩小時後進入升級處理」，因此下表是依凍結 Oracle 做的人工 Impact Analysis，不是已完成的功能 Diff：

| 版本 | 最先需要閱讀的位置 | 可能的第一修改位置 | 人工判斷 |
|---|---|---|---|
| 系列行為基準 | `ProcessOverdue` 一個方法 | 原本迴圈內 | 不用跳轉，但必須同時避開計數器、通知與儲存順序。 |
| 廣泛整理 | 查詢、單筆處理、狀態轉換與結果彙整四個方法 | `ProcessOverdueWorkItemAsync`；若資格或摘要也改變，還會觸及其他方法 | 責任名稱清楚，但在升級輸出尚未定義前，部分邊界與結果集合尚未換回足夠價值。 |
| 局部整理 | `ProcessOverdue` 與 `ProcessOverdueItemAsync` | `ProcessOverdueItemAsync` | 最小版本有單一候選位置；若未來規則改變回應契約或通知種類，仍要重新評估邊界。 |

升級通道、去重、錯誤語意與 Response 是否增加欄位都還沒定義，所以不能宣稱局部候選保證只改一個方法。它只在目前已知條件下，讓第一個合理落點比原始迴圈更容易找到。

## 驗證結果

兩個 Agent Sandbox 都因網路停用，在原始 Restore／NuGet Audit 過程保留了 `NU1301` 或 `NU1900`。兩者都使用主機既有 NuGet Cache 完成診斷用 Restore，並在 Sandbox 內取得 Release Build、7／7 測試、Format 與 HTTP Smoke 成功；弱點資料查詢仍因網路限制失敗。

實驗主流程隨後在可連線的主機環境，對兩份未經人工修改的候選重新執行同一組 Gate：

| Gate | 廣泛整理 | 局部整理 |
|---|---|---|
| Locked Restore | 通過 | 通過 |
| Release Build | 0 Warning、0 Error | 0 Warning、0 Error |
| 全套測試 | 7／7 通過 | 7／7 通過 |
| Format Check | 通過 | 通過 |
| NuGet Vulnerability Audit | 未回報已知弱點套件 | 未回報已知弱點套件 |
| HTTP Smoke | 通過 | 通過 |
| `git diff --check` | 通過 | 通過 |

兩份 Smoke 都觀察到：第一次處理 2 筆、通知 2 次；第二次處理 0 筆、仍通知 2 次，`knownDuplicateNotificationObserved` 為 `true`。這證明 Characterization Test 涵蓋的既有故障特徵沒有被重構順手修掉，不代表所有取消、例外、併發與大量資料情境都相等。

## 人工決策

| 候選 | 決策 | 理由 |
|---|---|---|
| 廣泛整理 | 保留、拒絕整包採用 | `FindDueIncompleteWorkItemsAsync` 與單筆處理名稱有價值；但結果集合、四個私有方法與最深兩次跳轉，超過目前一條變更壓力所需。 |
| 局部整理 | 接受為 Day 4 候選 | 只抽出狀態轉換與通知的共同責任，Diff 較聚焦，維持 O(1) 統計，下一條規則有第一個合理落點。 |
| 合併 `series-v2` | 不執行 | 兩份候選都只作文章證據；系列行為基準保持不動，供後續實驗使用。 |

這個決策不表示「少行數」或「少方法」永遠比較好。若下一項真實需求同時改變查詢資格、升級通知、錯誤結果與 Response，廣泛候選的分層可能更容易承接。今天的接受理由只成立於目前已知的一條局部變更壓力。

## Agent 原始最終回覆摘要

廣泛候選回報 Production Code 已完成，僅 NuGet 線上弱點稽核在 Sandbox 內受阻；它明列只修改一個檔案、沒有新增 Service／Repository、公開型別、套件、Schema 或測試，7／7 測試與 Smoke 通過。

局部候選回報只把狀態轉換與通知收斂到 `ProcessOverdueItemAsync`，並在達到停止線後拒絕繼續拆分；它同樣明列 Sandbox 內 NuGet 弱點查詢未完成。兩份原始完整 Session 由上方 Session ID 回溯，候選 Commit 是 Agent 結束後原樣提交，沒有人工修改 Production Code。

## 可重新執行的座標

```text
git show --stat day-04-sol-high-broad-run-01
git show --stat day-04-sol-high-localized-run-01
git diff series-behavior-baseline-v1..day-04-sol-high-broad-run-01
git diff series-behavior-baseline-v1..day-04-sol-high-localized-run-01
```

## 限制

- 這是同一模型、同一 Repository、每種工作單各一次 Run，不能外推成所有 Coding Agent 的固定能力。
- 兩份 Prompt 的範圍約束刻意不同；結果只能說明這兩種 User 工作單在本次條件下產生的候選差異。
- SaaS 模型具有非決定性；Session、Prompt、Commit 與工具輸出支援稽核，不能保證重跑得到逐字相同結果。
- 高優先序升級規則只用於 Impact Analysis，尚未定義完整商業語意，也沒有實作或測試。
- 行數、Complexity、跳轉與空間成本都是 Review 訊號，不是 Clean Code 分數。
