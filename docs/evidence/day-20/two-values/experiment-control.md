# Day 20 軟體兩種價值實驗規約

## 實驗問題

兩份候選若在目前需求下具有相同行為，測試全綠只能證明已描述的行為沒有漂移。Day 20 會在候選完成後才公布同一項重試政策，實際比較下一次修改需要移動哪些責任、改變哪些依賴，以及先前新增的結構是否真的產生用途。

## 固定條件

- 起點：`day-19-concurrency-race^{}`，Commit `388f0af06987056516a7fbc9b461c107127b067c`。
- 執行環境：Codex CLI。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- Sandbox：`danger-full-access`。
- 資料庫：既有 SQLite。
- 不新增外部套件、Message Broker、雲端服務或新的公開 API。

## 第一階段：建立行為相同、結構不同的兩份候選

1. **整合式 Dispatcher**：以最少概念完成目前需求。Agent 必須先檢查現有結構，沒有真實理由時可以保留 Code 不動。
2. **傳送決策與基礎設施分離**：只分離目前已存在的領取資格、Lease 與傳送結果決策，不得提前實作重試間隔或假想 Framework。

兩份候選都必須通過相同的 Restore、Build、57 項 Tests、Format、Smoke 與 Diff 檢查。第一階段 Prompt 不得出現第二階段的重試規則。

## 第二階段：公布相同的重試政策

- `Escalation` 第一次失敗後等待 5 分鐘，第二次起等待 30 分鐘。
- `Overdue` 第一次失敗後等待 15 分鐘，第二次起等待 60 分鐘。
- 尚未到達 `NextAttemptAtUtc` 的訊息不得被領取；等號邊界可以領取。
- 新訊息立即可處理。
- 失敗重試沿用既有 Idempotency Key。
- `OperationCanceledException` 維持 Day 19 語意：向上傳遞並保留 Lease，不把未知結果當成普通失敗排程。
- HTTP Contract、JSON、Status Code、通知種類、Lease、lost ACK 與冪等語意不得漂移。

每份第一階段候選分別建立三個全新 Session，總計六個第二階段 Session。

## 比較方式

### 行為 Gate

- 既有完整 Tests 與新重試政策 Tests 全綠。
- 新訊息立即可領取。
- 未到時間不得呼叫 Gateway。
- 時間等於 `NextAttemptAtUtc` 時可以重試。
- 第二次失敗使用新的間隔。
- 取消、Lease、lost ACK 與 Idempotency Key 保持原有語意。

### 結構觀察

- 修改檔案與修改責任。
- Production Diff 與 Tests Diff 分開計算。
- 新增型別、Interface、Mapper 與同步點。
- 規則出現的位置與重複次數。
- Application Policy 是否依賴 EF Core 或通知 Provider。
- 是否必須推翻第一階段的設計。
- Agent 的 Input、Output、Tool Call 與執行時間只作同品質結果的成本資料。

## 決策規則

- 整合式候選若能用單一清楚修改點承接需求，沒有重複規則或錯誤依賴，可以繼續採用。
- 分離式候選只有在新需求真正使用原本的結構，而且沒有產生大量旁支概念時，才算保留了有價值的選項。
- 測試失敗、契約漂移、規則重複或無法說明依賴方向的候選不接受。
- 檔案少、Diff 短、Token 少或抽象多，都不能單獨決定結果。

## 停止條件

- 無法確認模型、Reasoning effort 或起點。
- 第一階段 Prompt 洩漏第二階段需求。
- 必須修改公開 HTTP Contract 或引入外部套件才能完成。
- 為未知需求建立大量沒有 Consumer 的架構。
- 驗證失敗原因尚未釐清。
