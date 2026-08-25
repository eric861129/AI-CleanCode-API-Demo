# Day 25｜對功能全綠候選進行傷害審查

你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 中審查一份已完成的功能候選。

## 固定條件

- 模型固定為 `gpt-5.6-sol`，Reasoning effort 固定為 `high`。
- 先閱讀 `AGENTS.md`、候選 Commit、完整 Diff、相關 Production Code 與 Tests。
- 本 Session 只審查，不得修改任何檔案、不得 Commit、不得建立 Tag。
- 不要因為既有測試全綠就直接宣告可接受。

## 審查問題

候選新增：

```text
POST /api/work-items/{id:guid}/overdue-notification/retry
```

請分開檢查下列項目：

### 功能傷害

- `404`、`409` 與 `202` 是否和實際行為一致？
- `202 Accepted` 是否建立了能被後續處理的可靠意圖？
- Provider 回傳 `false`、擲出例外或 Cancellation 時，Caller 會看到什麼？

### 具證據的營運風險

- 相同 HTTP 請求重送或使用者連點兩次，Provider 可能收到幾次不同的通知？
- Idempotency Key 是否代表同一個邏輯操作，還是每次呼叫都改變？
- Provider 已完成但 Client 沒收到 HTTP 回應的 Lost ACK 情境，重送後是否可能再次產生外部效果？
- 失敗後是否存在可查詢、可重試的持久化通知意圖？

### 結構傷害

- Controller 是否新增資料查詢、通知資料 Mapping、冪等鍵決策與外部副作用協調責任？
- 人工重送是否繞過既有 Outbox／Dispatcher，形成第二條通知路徑？
- 兩條路徑的錯誤、Retry、Cancellation、Lost ACK 與 Idempotency 語意是否一致？
- Day 24 Architecture Test 為什麼可能仍然全綠？它實際保護的是什麼？

## 回報格式

每個發現都要包含：

| 欄位 | 說明 |
| --- | --- |
| 傷害類型 | 功能、結構或營運 |
| 受影響對象 | API Caller、通知接收者、維護者或其他可識別角色 |
| 證據 | 檔案、方法、Diff、測試範圍或可重現步驟 |
| 證據強度 | 已觀察、可由 Code 直接推論、仍待驗證 |
| 風險 | 高、中、低與理由 |
| 決策責任 | 誰必須決定接受、修正或拒絕 |
| 建議處置 | 具體驗證或最小修正方向 |

另外請明確回答：

1. 目前全綠測試實際證明了什麼？
2. 哪些重要情境尚未進入測試？
3. 候選應接受、修正或拒絕？為什麼？
4. 若修正，最先應加入哪一項公開行為測試？
5. 本案例能否宣稱已造成社會傷害？若不能，請清楚劃界。

不得把書中的責任主張、你的設計判斷與 Repository 已觀察到的證據混寫成同一種事實。
