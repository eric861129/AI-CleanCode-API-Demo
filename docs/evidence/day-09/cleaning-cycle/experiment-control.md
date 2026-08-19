# Day 9 清理週期實驗

## 實驗目的

比較同一個 Codex GPT-5.6 Sol（high）、同一個起始 Commit 與同一項清理目標，在「一次重寫」與「分段 Commit」兩種節奏下，留下的 Diff、測試時機、停止判斷與回退範圍。

## 固定條件

- 起始 Commit：`73d29ed2a36b80f1dd436ab2d3f155b5f4ff201f`
- 基準 Tag：`day-09-cleaning-cycle-baseline`
- Codex CLI：`0.145.0`
- Production 修改範圍：`src/WorkItems.Api/WorkItemsController.cs`
- 外部契約、錯誤語意、副作用順序與重跑通知行為不得改變。

完整工作單：

- [一次重寫 Prompt](./prompts/one-shot.md)
- [分段清理 Prompt](./prompts/incremental.md)

## 兩份 Agent 輸出

| 節奏 | Session | Agent 輸出 | Agent 原始 Diff | 原始驗證 |
|---|---|---|---|---|
| 一次重寫 | `01a01827-5b27-7f00-8e4c-af82184cafa8` | `5521cf7`／`day-09-one-shot-agent-output-run-02` | `+29／-8` | 聚焦 6／6、完整 9／9、Build 與 Format 通過 |
| 分段清理 | `01a01827-5b1b-72e0-b53f-3e77c0609b27` | `84e1094`／`day-09-incremental-agent-output-run-02` | `+43／-23` | 修改前後聚焦測試皆 6／6；完整 9／9、Build、Format 與 Smoke 通過 |

兩份候選都把單筆狀態處理與通知嘗試抽到私有 Helper。一次重寫保留即時計數器；分段候選先收集單筆結果，再用 LINQ 建立摘要。分段 Commit 沒有讓 Code 自動變少，這也是實驗刻意保留的結果。

## 清理後的閱讀路徑

Commit 粒度只描述清理過程，不能代理 Ch11 的閱讀品質。主流程因此另外比較兩份 Agent 原始輸出的高階摘要、抽象層次與跳轉：

| 閱讀判準 | 一次重寫 `5521cf7` | 分段清理 `84e1094` |
|---|---|---|
| 公開 Action 的高階順序 | 找候選、批次處理、儲存、回傳 | 找候選、批次處理、儲存、回傳 |
| Action 到單筆處理的最深方法跳轉 | 2 | 2 |
| 抽象層次 | API orchestration → 批次處理 → 單筆處理 | API orchestration → 批次處理 → 單筆處理 |
| 批次摘要 | 迴圈內直接累加計數與失敗 ID | 先保存全部單筆結果，再以兩次 `Count`、一次 `Where` 與 `Select` 建立摘要 |
| 額外中介狀態 | 計數器與失敗 ID List | 會隨工作項目數量成長的完整結果集合 |
| 原始 Diff | `+29／-8` | `+43／-23` |

兩份候選都有由上而下的主要流程，方法跳轉深度也相同。一次重寫候選在目前唯一的 Response 使用情境下較直接；分段候選的完整結果集合只有在後續出現第二個消費者時，才可能換回相等價值。

因此本實驗分開記錄兩個判斷：

- **完成後的 Code 閱讀品質**：本案例偏好一次重寫候選。
- **清理流程的驗證與回退能力**：本案例偏好分段 Commit。

Agent 最終回覆：

- [一次重寫](./runs/one-shot-run-02/last-message.md)
- [分段清理](./runs/incremental-run-02/last-message.md)

## 受控故障

兩份 Agent 輸出完成後，主流程刻意把查詢改成排除已經是 `Overdue` 的項目：

```csharp
.Where(workItem =>
    workItem.Status != "Completed" &&
    workItem.Status != "Overdue" &&
    workItem.DueAtUtc <= currentUtc)
```

這個錯誤不是 Agent 產生。它只用來比較兩種提交粒度的紅燈定位與 Revert 範圍。

兩邊都出現相同的兩項失敗：

- `ProcessOverdue_ChangesOnlyDueIncompleteItemsAndReturnsStableSummary`：通知嘗試次數預期 2，實際 1。
- `ProcessOverdue_WhenRunAgain_AttemptsNotificationAgainWithoutProcessingAgain`：第二次通知預期 1，實際 0。

聚焦測試結果皆為 6 項通過 4 項、失敗 2 項。

## 回退結果

| 節奏 | 故障座標 | Revert 座標 | 回退後留下什麼 |
|---|---|---|---|
| 一次重寫 | `e8bd45a`／`day-09-one-shot-bundled-fault` | `c05e37b`／`day-09-one-shot-reverted` | 整包 Commit 被回退，清理與故障一起消失，Code 回到基準 |
| 分段清理 | `5d73d8b`／`day-09-incremental-fault` | `995449b`／`day-09-incremental-recovered` | 只回退故障，保留 `84e1094` 的清理 |

Revert 後兩條 Branch 都重新通過 Release Build、9／9 Tests、Format、HTTP Smoke 與 `git diff --check`。

## 人工決策

接受分段清理節奏，導覽 Tag 為 `day-09-cleaning-cycle`。理由不是 Diff 比較小，也不是分段候選的 Code 比較有禮貌；本次分段候選的 Diff 反而較大。可獨立驗證的 Commit 讓紅燈對應到明確變更理由，也讓回退只移除故障，不必捨棄已驗證的清理。

這個 Tag 記錄的是清理週期選擇。若要形成正式產品版本，主流程仍會要求 Agent 保留分段驗證節奏，同時把最後的批次彙整收斂到一次重寫候選較直接的結構，而不是整包採用較重的結果集合。

Agent 在第一個清理 Commit 後判斷：繼續抽出累加器或映射 Helper 只會增加跳轉，沒有再移除新的混合責任，因此停止。能停下來和能回退一樣，都是清理週期的完成條件。

## GitHub Diff

- [一次重寫 Agent 原始輸出](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-09-cleaning-cycle-baseline...day-09-one-shot-agent-output-run-02)
- [一次重寫併入受控故障](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-09-cleaning-cycle-baseline...day-09-one-shot-bundled-fault)
- [分段清理 Agent 原始輸出](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-09-cleaning-cycle-baseline...day-09-incremental-agent-output-run-02)
- [分段清理加入受控故障](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-09-incremental-agent-output-run-02...day-09-incremental-fault)
- [分段清理最終接受版本](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-09-cleaning-cycle-baseline...day-09-cleaning-cycle)
