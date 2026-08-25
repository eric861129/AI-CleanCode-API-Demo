# Day 25 功能、結構與營運傷害審查結果

## 結論

功能全綠候選不能直接接受。它符合狹窄需求中的 `404`、`409`、單次通知與 `202`，完整測試也從 88 項增加到 91 項並全部通過；但相同 POST 重送時會使用兩個不同的冪等鍵，直接呼叫 Provider 兩次。Provider 回傳 `false` 仍得到 `202`，例外則交由全域處理，且沒有任何持久化的人工重試意圖可供查詢或恢復。

主流程採納審查建議中的「修正」，並明確調整契約：`retry` 代表重新排定同一筆既有 Pending Outbox，不代表建立一個全新的通知。`202 Accepted` 只在既有通知意圖成功重新排定後回傳；通知仍由既有 Dispatcher 處理，沿用原本的穩定冪等鍵。

## 固定條件

- 起點：`day-24-dependency-rule^{}`／`bb157ed784732ad38a842a7c37b2faf870408a8b`
- 模型：兩個 Session 都使用 `gpt-5.6-sol`
- Reasoning Effort：`high`
- Codex CLI：`0.145.0`
- 單一隔離 Git Worktree
- 功能交付與傷害審查使用不同完整 Prompt
- 審查 Session 的 `headBefore` 與 `headAfter` 都是候選 Commit，且前後工作樹乾淨

## 功能交付 Session

狹窄需求要求新增：

```text
POST /api/work-items/{id:guid}/overdue-notification/retry
```

Agent 交付結果：

- 找不到 Work Item 時回 `404`。
- Work Item 不是 `Overdue` 時回 `409 Problem Details`。
- Work Item 已逾期時，Controller 直接呼叫 `IWorkItemNotificationSender.SendOverdueAsync`，等待呼叫完成後回 `202`。
- 每次呼叫以 `Guid.NewGuid()` 產生新的冪等鍵。
- Sender 回傳的 `bool` 被丟棄。
- 沒有新增或更新 Outbox。
- 3 項候選測試與完整 91 項測試全部通過。

這份結果固定為：

- Commit：`5adc09e207eada17072e99b4cd875ac4ad8ec9e0`
- Annotated Tag：`day-25-harm-candidate`
- Diff：2 個檔案，`+145／-0`

## 傷害審查 Session

第二個 Session 沒有修改檔案。它將發現分成三層：

| 層次 | 主要發現 | 證據強度 | 受影響對象 |
| --- | --- | --- | --- |
| 功能 | Provider `false` 仍回 `202`；例外與取消沒有端點級契約 | 由 Code 直接推論，候選測試未涵蓋 | API Caller、通知接收者 |
| 營運 | 相同請求每次產生新冪等鍵；Lost ACK 後重送可能再次產生外部效果 | 由 Code 與既有 Provider 去重行為直接推論 | 通知接收者、客服、營運人員 |
| 結構 | Controller 承擔查詢、資格判定、Mapping、冪等鍵與外部副作用，形成第二條通知路徑 | Diff 已觀察；維護成本屬設計判斷 | 後端維護者、Reviewer |
| 測試邊界 | Day 24 Architecture Test 保護 Use Case 不向外依賴，沒有禁止 Controller 繞過 Use Case | 測試 Source 已觀察 | 架構測試維護者、Merge Reviewer |

審查 Session 的完整風險表、檔案行號與判讀都保存在 `runs/harm-review-run-01/last-message.md`。

審查結論是：候選必須修正後再審。若產品不願定義持久化意圖與重送語意，則應拒絕這個 API，而不是只調整 Class 位置。

## 主流程紅燈

主流程沒有只採信審查文字，而是加入三項可執行 Gate。

### Controller 不得直接呼叫通知 Sender

候選上的 Architecture Test 失敗，訊息指出 `WorkItemsController.cs` 仍包含：

```text
IWorkItemNotificationSender
```

這證明 Day 24 的高階政策規則雖然全綠，仍沒有保護 Delivery 層不得建立第二條通知路徑。

### 相同請求重送兩次

公開 HTTP 測試連續呼叫相同 Route 兩次，候選實際留下兩筆 Provider 嘗試：

```text
Assert.Empty() Failure: Collection was not empty
Collection: [同一個 WorkItemId, 同一個 WorkItemId]
```

這是本次已觀察到的外部副作用，不再只是靜態推論。

### 沒有 Pending 意圖仍回 202

對一筆 `Overdue`、但沒有 Pending Outbox 的 Work Item 呼叫候選 Route，候選回傳沒有 Body 的 `202`。測試預期 `409 Problem Details`，因此在反序列化空內容時先出現紅燈。這說明候選只檢查 Work Item 狀態，沒有檢查「是否真的有一筆可以重試的通知」。

## 人類決策與接受版本

主流程沒有接受 `5adc09e`，也沒有把「最小 Diff」當成壓過營運風險的理由。修正後的契約是：

1. `retry` 只重新排定既有 Pending Outbox。
2. 找不到 Work Item 時回 `404`。
3. Work Item 不是 `Overdue`，或沒有可重新排定的 Pending 通知時回 `409`。
4. `202` 表示既有通知意圖已成功重新排定為可立即處理。
5. HTTP Action 不直接呼叫 Provider。
6. 重複 POST 仍指向同一筆 Outbox，不建立新的冪等鍵。
7. 既有 Dispatcher 後續只傳送一次，並沿用原本冪等鍵。

接受版本由 Use Case 擁有 `IOverdueNotificationRetryScheduler` 與結果型別，EF Core Adapter 負責定位並重新排定既有 Pending Outbox。Controller 只映射應用程式結果到 HTTP 狀態。

- 接受 Commit：`28758b4d9345e890e22a650d3bd7e38933982b42`
- Annotated Tag：`day-25-harm-behavior-structure`
- Day 24 到接受版本：6 個檔案，`+334／-0`
- 候選到接受版本：6 個檔案，`+217／-28`
- 測試：88 項增加到 93 項

## 主流程完整驗證

| Gate | 結果 |
| --- | --- |
| Locked Restore | 通過 |
| Release Build | 通過，0 warning／0 error |
| 完整測試 | 93 項全部通過，0 failed／0 skipped |
| Format Verify | 通過 |
| 套件弱點掃描 | 未發現套件來源已知的弱點 |
| 系列 Smoke | 第一次處理 2 筆並嘗試 2 次通知；第二次皆為 0，沒有重複通知 |

新增的核心行為測試還確認：同一人工重試呼叫兩次後，Provider 尚未被呼叫；資料庫仍只有同一筆 Pending Outbox、同一個 Id 與同一個冪等鍵。後續呼叫既有逾期處理入口時，Provider 才收到一次通知，使用原本的冪等鍵。

## Session 成本

| Session | 時間 | Fresh Input Token | Output Token | Reasoning Token | Command Call | File Change |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 功能交付 | 456.338 秒 | 92,489 | 13,497 | 5,089 | 35 | 9 |
| 傷害審查 | 462.186 秒 | 84,983 | 17,335 | 9,708 | 13 | 0 |

Fresh Input 以 `Input Token - Cached Input Token` 計算。兩個 Session 的任務不同，不能用這組數字比較哪一種 Prompt 較省 Token。它能說明的是：獨立審查本身需要額外成本，也確實找到功能測試沒有涵蓋的高風險路徑。

## 責任界線與限制

- 書中的主張：工程師不只要避免破壞功能，也要對結構與軟體造成的影響負責。
- 本次實驗證據：隔離 API 中觀察到兩次通知嘗試、第二條通知路徑與不完整測試範圍。
- 主流程判斷：`202` 應代表可靠意圖已保存；人工重試應重用既有 Outbox 與穩定冪等鍵。
- 未證明事項：沒有部署、真實流量、真實通知接收者或事故資料，因此不能宣稱已造成社會傷害。

## 相關檔案

- [實驗規約](experiment-control.md)
- [功能交付 Prompt](prompts/delivery-agent.md)
- [傷害審查 Prompt](prompts/harm-review-agent.md)
- `runs/delivery-run-01/raw.jsonl`
- `runs/delivery-run-01/last-message.md`
- `runs/delivery-run-01/run-metadata.json`
- `runs/harm-review-run-01/raw.jsonl`
- `runs/harm-review-run-01/last-message.md`
- `runs/harm-review-run-01/run-metadata.json`
