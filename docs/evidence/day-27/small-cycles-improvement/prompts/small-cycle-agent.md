# Day 27｜用三個 Checkpoint 完成通知重試上限

你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 中執行正式實驗。

## 固定條件

- 起始 Commit 必須是 `28758b4d9345e890e22a650d3bd7e38933982b42`。
- 模型固定為 `gpt-5.6-sol`，Reasoning effort 固定為 `high`。
- 先閱讀 `AGENTS.md`、Solution、Production Code 與相關測試。
- 不建立 Tag、不 Push、不修改文件與 Evidence。

## 完整功能需求

為既有 Notification Outbox 加入可控制的通知重試上限：

- 新增 `NotificationRetry` 設定區段。
- `EnableExhaustion` 預設為 `false`，用來控制新行為是否啟用。
- `MaximumAttempts` 預設為 `3`；啟用新行為時必須大於零。
- Toggle 關閉時，維持目前失敗後持續排程重試的行為。
- Toggle 開啟後，Provider 回傳 `false` 或拋出非取消例外，而且本次累計嘗試次數大於或等於上限時，將 Outbox 狀態改為 `Exhausted`。
- 進入 `Exhausted` 時清除 Lease，不再安排下一次處理；後續掃描不得再次呼叫 Provider。
- Provider 成功 ACK 時仍標記為 `Sent`，即使本次已達上限。
- `OperationCanceledException` 維持既有取消語意，不得改成 `Exhausted`。
- 既有人工重送端點、HTTP Contract、SQLite Schema、冪等鍵與 lost ACK 行為保持不變。

一開始已提供完整需求。三個 Checkpoint 只改變驗證與整合節奏，不代表需求分三次揭露。

## Checkpoint 1：Options 與 Policy Decision

- 加入設定型別、驗證條件，以及不依賴 EF Core 的重試完成決策。
- 用純邏輯測試固定 Toggle 關閉、上限前、等號邊界與成功 ACK。
- 執行 Restore、Release Build、完整 Tests、Format。
- 失敗時只修正目前 Checkpoint；通過後 Commit，訊息固定為 `feat(day27): define retry exhaustion policy`。

## Checkpoint 2：Dispatcher 與 Persistence

- 將通過的 Policy 接到既有 Dispatcher。
- 失敗達上限時保存 `Exhausted`、清除 Lease，後續掃描不得再呼叫 Provider。
- 加入 Provider `false`、非取消例外、取消與後續掃描的整合測試。
- 執行 Release Build、完整 Tests、Format。
- 失敗時只修正目前 Checkpoint；通過後 Commit，訊息固定為 `feat(day27): stop exhausted notification retries`。

## Checkpoint 3：設定、語意穩定與清理

- 確認預設 Toggle 關閉時維持舊行為。
- 確認成功 ACK、人工重送端點、HTTP Contract、SQLite Schema、冪等鍵與 lost ACK 行為未漂移。
- 補齊必要設定與 XML 文件，清理本次修改造成的重複或模糊名稱。
- 執行 Release Build、完整 Tests、Format。
- 失敗時只修正目前 Checkpoint；通過後 Commit，訊息固定為 `test(day27): protect retry rollout semantics`。

適用的 Gate：

```
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
```

## 範圍限制

- 不新增 NuGet 套件、Migration、Route、公開 JSON 欄位、外部服務或第二套 Persistence Model。
- 不修改與通知重試上限無關的 Use Case。
- 不用降低 Assertion、略過測試或改弱既有規則取得綠燈。
- 已通過的 Checkpoint 不因後續整理而重寫歷史；若必須修正，另建小型修正 Commit 並交代理由。

最後回報：

1. 每個 Checkpoint 的修改、Gate 與 Commit SHA。
2. 第一個紅燈出現在哪個 Checkpoint，以及當時尚未 Commit 的範圍。
3. 最終測試總數與結果。
4. 各 Commit 與完整 Diff 統計。
5. Feature Toggle 的啟用目的與建議移除條件。
6. 尚未驗證的範圍與停止理由。
