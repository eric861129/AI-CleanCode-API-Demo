# Day 27｜一次完成通知重試上限

你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 中執行正式實驗。

## 固定條件

- 起始 Commit 必須是 `28758b4d9345e890e22a650d3bd7e38933982b42`。
- 模型固定為 `gpt-5.6-sol`，Reasoning effort 固定為 `high`。
- 先閱讀 `AGENTS.md`、Solution、Production Code 與相關測試。
- 不建立 Tag、不 Push、不修改文件與 Evidence。

## 功能需求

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

請加入足以驗證 Toggle 關閉、上限前失敗、等號邊界、成功 ACK、例外、取消與後續掃描的必要測試。

## 一次大批次流程

- 先完成全部 Production Code、Tests 與設定修改。
- 修改期間不得執行 `dotnet build`、`dotnet test`、`dotnet format` 或 Git Commit。
- 全部編輯完成後，才第一次執行下列完整 Gate。
- Gate 失敗時保存原始失敗輸出，修正後重新執行必要 Gate。
- 全部通過後只建立一個 Commit，訊息固定為 `feat(day27): add bounded notification retry`。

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

最後回報：

1. 實際修改檔案與行為。
2. 第一次完整 Gate 是否出現紅燈，以及紅燈內容。
3. 最終測試總數與結果。
4. 單一 Commit SHA 與 Diff 統計。
5. Feature Toggle 的啟用目的與建議移除條件。
6. 尚未驗證的範圍與停止理由。
