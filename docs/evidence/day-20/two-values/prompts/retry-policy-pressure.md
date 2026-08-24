# Day 20 第二階段：事前保密的通知重試政策

你正在執行 AI-CleanCode 系列 Day 20 的第二階段正式實驗。

父流程已核准實驗。這是正式 Implementation Turn，不必提出設計等待確認。請先閱讀 Repository Instruction、目前候選的 Production Code 與 Tests，再以 TDD 完成這項新需求。

你只能依目前 Worktree 的結構判斷修改方式，不得切換到其他候選、查閱其他 Run，或重做第一階段架構。

## 固定條件

- 執行環境：Codex。
- 模型：gpt-5.6-sol。
- Reasoning effort：high。
- 資料庫：既有 SQLite。

## 新的通知重試政策

通知 Gateway 沒有取得成功 ACK 時，Outbox 必須保留為 `Pending`，並依通知種類與目前 Attempt 次數安排下一次可處理時間：

| 通知種類 | 第一次失敗後 | 第二次及後續失敗後 |
| --- | --- | --- |
| `Escalation` | 5 分鐘 | 30 分鐘 |
| `Overdue` | 15 分鐘 | 60 分鐘 |

規則細節：

- `AttemptCount` 在 Atomic Claim 時增加；計算本次失敗間隔時，第一次嘗試的值是 1。
- 新建立的 Outbox 必須立即符合處理資格。
- 尚未到達 `NextAttemptAtUtc` 的 Pending 訊息不得被掃描或 Claim，也不得呼叫 Gateway。
- `currentUtc == NextAttemptAtUtc` 時可以處理。
- 成功 ACK 後仍標記為 `Sent`。
- 一般失敗或非取消例外要清除 Lease，並寫入下一次可處理時間。
- `OperationCanceledException` 維持既有語意：向上傳遞並保留目前 Lease，等待 Lease 過期後由相同 Idempotency Key 重試。取消可能發生在 Provider 接受前或 ACK 遺失後，不得直接當成普通失敗排程。
- lost ACK、雙 Dispatcher Claim、Provider 冪等與 At-least-once 的保證範圍維持不變。

## 契約與範圍

- HTTP Route、Request／Response DTO、JSON 欄位與 Status Code 維持不變。
- 可以新增必要的 SQLite 欄位與 EF Core Mapping；不得新增公開 Endpoint。
- 不新增外部套件、Message Broker、雲端服務、Circuit Breaker 或 Dead-letter Queue。
- 不順便修改逾期、升級、Provider 選擇、Reporter 或 Worker 排程規則。
- 使用既有 `TimeProvider` 讓時間測試可控制，不得以真實等待或 `Task.Delay` 驗證分鐘邊界。
- IQueryable 篩選必須保持可由 EF Core Provider 翻譯。
- 公開 API、必要型別與屬性補上繁體中文 XML 文件。
- 不修改 `AGENTS.md`、`docs` 或 Scripts。
- 不建立 Commit；主流程會獨立驗證並保存結果。

## 必須先取得的 RED

至少先建立並執行下列可觀察行為的 Tests，再修改 Production Code：

1. Escalation 第一次失敗後，5 分鐘前不能重試，等號邊界可以重試。
2. Escalation 第二次失敗後改等 30 分鐘。
3. Overdue 第一次失敗後，15 分鐘前不能重試，等號邊界可以重試。
4. Overdue 第二次失敗後改等 60 分鐘。
5. 新訊息可立即處理。
6. 取消仍保留 Lease 並向上傳遞，不寫入一般失敗的下一次時間。

## 完成 Gate

1. Locked Restore。
2. Release Build，0 warnings、0 errors。
3. 完整 Tests。
4. 新增的時間邊界 Tests 各重跑至少 5 次。
5. 既有雙 Dispatcher、lost ACK 與取消 Tests。
6. `dotnet format --verify-no-changes`。
7. `git diff --check`。
8. Package vulnerability audit。
9. 既有 Smoke。

最後請回報：RED／GREEN、實際修改位置、重試規則的唯一來源、依賴方向、Production／Tests Diff、Gate 結果、Token 以外的結構成本，以及沒有繼續抽象化的停止理由。
