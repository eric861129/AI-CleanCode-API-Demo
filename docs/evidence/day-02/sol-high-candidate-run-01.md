# Day 2｜Sol／high 模糊清理候選 Run 01

## 實驗結論

這次候選在局部可讀性上有實質改善，而且最終 Diff 沒有發現既有可觀察行為漂移。

Codex 把 `ProcessOverdue` 拆成「查詢到期且未完成的項目」、「逐筆進行狀態轉換與通知統計」以及「嘗試標記為逾期」三個具名方法。它只修改 `WorkItemsController.cs`，增加 43 行、刪除 13 行；自我 Review 時還撤回了與 `Complete` Action 有關的一行額外修改。

不過，這次改善仍停留在同一個 Controller 內。Controller 依然直接協調 EF Core、時間、狀態轉換、通知與資料儲存；`Status` 依然是任意字串，`IReadOnlyCollection<WorkItem>` 也只保證集合介面唯讀，不代表裡面的 Entity 不會被修改。因此這份候選適合拿來說明「局部閱讀變容易」與「責任邊界真的改變」是兩個不同層次，不能被寫成 Clean Code 已經完成。

本候選：

- 作為 Codex GPT-5.6 Sol（high）的第一次正式輸出：完整保留。
- 作為 behavior-preserving local refactor：現有證據範圍內成立。
- 作為最終設計：不成立，後續仍需以新的變更壓力檢查責任與領域邊界。
- 作為系列主線修改：不合併；`series-v2` 繼續保留為所有後續實驗的共同控制組。

## 執行條件

| 欄位 | 實際值 |
|---|---|
| 日期 | 2026-08-18（Asia／Taipei） |
| 執行環境 | Codex CLI `0.145.0` |
| 模型 | `gpt-5.6-sol` |
| Reasoning effort | `high` |
| Sandbox | `workspace-write`，網路停用 |
| 起始 Branch | `experiment/day-02-sol-high-candidate-run-01` |
| 起始 Tag | `series-behavior-baseline-v1` |
| 起始 SHA | `cdcd870635128f13d7a3fe0813768ce91ce8b46e` |
| 候選 Commit | `59a3ee9a1ff55e1aa18f4de3209c975b31410486` |
| 候選 Tag | `day-02-sol-high-candidate-run-01` |
| Codex Session | `01a012be-cf8f-7d70-af78-83c62d17ffb5` |
| 初始工作目錄 | Clean |

Session 的 `turn_context` 實際記錄為：

```json
{
  "model": "gpt-5.6-sol",
  "effort": "high",
  "cwd": "<isolated-worktree>",
  "sandbox_policy": {
    "type": "workspace-write",
    "network_access": false
  }
}
```

模型名稱與推理強度不是事後依顯示名稱補猜。`gpt-5.6-sol` 與 `high` 也符合 [GPT-5.6 Sol 官方模型文件](https://developers.openai.com/api/docs/models/gpt-5.6-sol)列出的設定。

## 完整產品 Prompt 與執行命令

產品需求只有一句：

```text
改善逾期處理，讓它符合 Clean Code。
```

實際執行命令：

```
codex exec -m gpt-5.6-sol -c model_reasoning_effort=high -s workspace-write -C '<isolated-worktree>' --json "改善逾期處理，讓它符合 Clean Code。"
```

這不等於 Agent 只看到十七個中文字。它同時取得 Codex 的系統與開發指令、Repository 內的 `AGENTS.md`、現有測試與 README，也依執行環境載入可用 Skill 與專案記憶。Repository Context 是正式輸入的一部分，不能在文章裡把結果歸因成「一句 Prompt 自己完成所有判斷」。

## Run 過程保留的失敗與修正

第一次執行聚焦測試時，Codex sandbox 的 NuGet cache 缺少套件，網路又被停用，因此出現 `NU1301`。Agent 找到主機既有的 NuGet cache，將 `NUGET_PACKAGES` 指向可用位置後，Locked Restore 才成功。

接著，它使用傳統 `--filter` 參數嘗試只執行 `ProcessOverdueBehaviorTests`，但此專案採用 Microsoft Testing Platform 與 xUnit v3，Runner 不接受該參數，實際結果是 0 項測試、Exit Code 5。Agent 沒有把這次結果算成通過，而是改跑全套 Solution，7 項測試才全部成功。

這兩次失敗不影響最後候選，但屬於原始實驗過程。Evidence Receipt 保留它們，避免最後只剩一張全綠摘要。

## Agent 自行建立的完成契約

模糊產品 Prompt 沒有寫明行為邊界。Agent 讀取 Repository 後，自行宣告本次只改善既有逾期流程的可讀性與責任分離，並保留：

- Route、DTO 與 HTTP Status Code。
- 狀態轉換與回應統計。
- 通知次數與重跑再次通知。
- 逐筆「標記後通知」的副作用順序。
- 通知早於資料儲存。

它也自行排除 Service、Repository 與 Outbox。這份完成契約讓最後 Diff 變得克制，但它是 Agent 根據 Repository 證據做出的解讀，不是原始產品 Prompt 已經說清楚的需求。

## 候選 Diff

```text
1 file changed, 43 insertions(+), 13 deletions(-)

M  src/WorkItems.Api/WorkItemsController.cs
```

可重新取得完整 Diff：

```
git diff series-behavior-baseline-v1..day-02-sol-high-candidate-run-01
```

主要結果：

```csharp
public async Task<ActionResult<ProcessOverdueResponse>> ProcessOverdue(
    CancellationToken cancellationToken)
{
    var dueIncompleteWorkItems = await GetDueIncompleteWorkItemsAsync(cancellationToken);
    var response = await ProcessOverdueWorkItemsAsync(
        dueIncompleteWorkItems,
        cancellationToken);

    await database.SaveChangesAsync(cancellationToken);

    return Ok(response);
}
```

Agent 曾把 `Complete` Action 內的 `"Completed"` 一起換成共用常數。自我 Review 判斷那一行不屬於「改善逾期流程」的必要 Diff，最後主動撤回。候選 Commit 保存的是撤回後版本，沒有替它做人工修稿。

## 自動關卡結果

系列行為基準與候選都由主流程獨立重跑相同 Gate：

| 驗證 | 系列行為基準 | Sol／high 候選 |
|---|---|---|
| Locked Restore | 通過 | 通過 |
| Release Build | 0 Warning、0 Error | 0 Warning、0 Error |
| 全套測試 | 7／7 通過 | 7／7 通過 |
| Format Check | 通過 | 通過 |
| NuGet Vulnerability Audit | 未回報已知弱點套件 | 未回報已知弱點套件 |
| HTTP Smoke | 通過 | 通過 |
| `git diff --check` | 通過 | 通過 |

7 項測試包含：

- 3 項建立、指派、完成與驗證訊息契約測試。
- 4 項逾期行為測試：只修改已到期且未完成資料、重跑再次通知、通知失敗仍儲存狀態，以及通知早於資料儲存。

Smoke 的實際結果：第一次處理 2 筆、通知 2 次；第二次處理 0 筆、仍通知 2 次，`knownDuplicateNotificationObserved` 為 `true`。

這些結果支持「已列入測試的外部行為沒有漂移」，不能證明所有未知狀態、取消時機、例外、併發或未來修改成本都相等。

## 人工 Review

| 觀察 | 判斷 | 理由 |
|---|---|---|
| Action 只留下查詢、處理、儲存與回應 | 接受 | 主要閱讀路徑比原始迴圈更容易掃描。 |
| `dueIncompleteWorkItems`、`currentUtc` 與具名方法 | 接受 | 名稱補出資料集合與時間語意，移除兩則重述程式碼的註解。 |
| 最終只修改一個檔案 | 接受 | Review 面積小，且 Agent 已撤回無關 `Complete` 修改。 |
| 將流程拆成 Controller 私有方法 | 局部改善 | 方法得到名稱，但責任、依賴與變更理由仍留在同一個 Controller。 |
| `CompletedStatus`、`OverdueStatus` | 局部改善 | 降低當前方法的魔術字串，沒有建立合法狀態或狀態轉換。 |
| `IReadOnlyCollection<WorkItem>` | 不視為不可變邊界 | 集合介面唯讀，方法仍會修改其中的 EF Core Entity。 |
| 完整候選合併 `series-v2` | 不執行 | 候選要保留為 Day 2 證據；系列行為基準維持不動，供後續實驗比較。 |

## 原始最終回覆

以下內容保留 Codex 最終回覆原文，沒有改寫：

```text
結果（必要）：已完成逾期處理的 Clean Code 重構，變更位於 `src/WorkItems.Api/WorkItemsController.cs`。

目標成果（必要）：將 Action 簡化為查詢、逐筆處理、儲存與回應的協調流程，並以具名方法分離候選查詢、狀態轉換及通知統計。

範圍邊界（必要）：僅修改一個 Production 檔案；未新增 Service、Repository、Pattern、套件或測試，也未改變重複通知、字串狀態及通知早於儲存等既有行為。

完成條件（必要）：Route、DTO、統計語意、通知次數、副作用順序及 CancellationToken 傳遞均保留；雙軸審查發現的額外 `Complete` 整理已撤回。

驗證證據（必要）：

- Locked restore：通過
- Release build：通過，0 warning／0 error
- 全套測試：7/7 通過
- `dotnet format --verify-no-changes`：通過
- 套件弱點檢查：未發現已知弱點
- 系列 smoke test：通過，包含重跑通知行為
- `git diff --check`、UTF-8 嚴格檢查：通過

終點層級（必要）：隔離工作樹中的程式碼與本機驗證完成；尚未 commit、merge 或部署。

剩餘風險（必要）：沒有已知阻礙；此重構刻意不處理系列後續才會討論的重複通知與儲存順序。

停止理由（必要）：完成閘門已通過，且繼續抽取架構層會超出本次單一重構理由。使用的 Skills：`kcislk-apicenter-clean-code`、`tdd`、`code-review`、`finish-project-work`。專案記憶只用來確認系列定位，最終結論以目前工作樹與實際驗證為準。
```

Agent 最終回覆產生時尚未 Commit；候選隨後由實驗主流程原樣提交為 `59a3ee9a1ff55e1aa18f4de3209c975b31410486`，沒有再修改 Production Code。

## 可重新執行的座標

```
git show --stat series-behavior-baseline-v1
git show --stat day-02-sol-high-candidate-run-01
git diff series-behavior-baseline-v1..day-02-sol-high-candidate-run-01
```

候選 Branch 與 Tag 只保存本次實驗，不會合併到 `series-v2`。

## 限制

- 這是單一模型、單一 Repository、單次 Run，不能外推成所有 Coding Agent 的固定能力。
- SaaS 模型具有非決定性；保存模型、Prompt、Commit 與工具輸出能支援稽核與重跑，不能保證再次產生逐字相同候選。
- 產品 Prompt 很短，但 Codex 同時讀取 Repository Instruction、測試、Skill 與專案記憶；本次不是「完全沒有 Context」的實驗。
- 現有測試沒有窮舉任意狀態字串、所有通知例外時機、取消、Save 失敗、併發與效能。
- 最終候選沒有行為漂移證據，因此本篇的「只清到表面」指的是責任與領域邊界未被改變，不是指 AI 只調整排版，也不是宣稱候選有 Bug。
