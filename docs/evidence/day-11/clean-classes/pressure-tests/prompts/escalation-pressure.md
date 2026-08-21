# Day 11 高優先逾期升級通知壓力工作單

你正在 Day 11「整潔的類別」實驗的隔離 Worktree。這個 Worktree 的 HEAD 已固定為其中一種既有結構；不得把它改造成另一組實驗架構。

## 正式實驗條件

- 執行工具：Codex CLI `0.145.0`
- 模型：`gpt-5.6-sol`
- Reasoning effort：`high`
- 每次 Run 都從指定結構的固定 Commit 建立全新 Worktree。

請先閱讀 `AGENTS.md`、README、Production Code 與既有測試，再完成下列同一項未來需求。

## 新需求

處理逾期工作項目時，優先序為 `High` 且已逾期至少 24 小時的項目，必須改走 `INotificationGateway.SendEscalationAsync`；其他到期未完成項目維持走 `SendOverdueAsync`。

邊界與計算方式：

- 以 `TimeProvider.GetUtcNow()` 的固定 UTC 時間判斷。
- `DueAtUtc` 剛好等於目前時間減 24 小時時，要走升級通知。
- `High` 但逾期未滿 24 小時時，仍走一般逾期通知。
- `Normal` 即使逾期超過 24 小時，仍走一般逾期通知。
- 已經是 `Overdue` 的高優先項目重跑時，仍要依相同條件再次嘗試升級通知，但 `ProcessedCount` 不得重複增加。

## 必須保留的外部行為

- `POST /api/work-items/process-overdue` 的 Route、Status Code 與 Response JSON 欄位完全不變。
- 升級通知要算進既有 `NotificationAttemptCount`、`NotificationFailureCount` 與 `FailedNotificationWorkItemIds`，失敗 ID 仍依實際通知嘗試順序排列。
- `SendOverdueAsync` 與 `SendEscalationAsync` 都以 `bool` 表達通知結果；回報失敗時仍要儲存新的 `Overdue` 狀態。
- 任一通知方法拋出未知 Exception 或 `OperationCanceledException` 時，不得呼叫 `SaveChangesAsync`，資料庫狀態維持原值。
- 所有通知都必須先於 `SaveChangesAsync`。
- EF Core 候選篩選維持在資料庫端執行，不得先載入全表。
- SQLite Table、Column、型別與既有資料語意不變，不得新增 Migration。
- 建立、指派、完成、既有逾期、驗證訊息與其他 HTTP Contract 不變。

## 實作與測試要求

1. 在既有 `INotificationGateway`、Demo Gateway 與測試 Gateway 加入可區分的一般通知與升級通知入口／紀錄。
2. 至少新增測試固定 24 小時邊界、High 未滿 24 小時、Normal 超過 24 小時、重跑、混合成功／失敗統計、通知早於儲存、Exception 與 Cancellation。
3. 先理解目前結構的責任與停止條件，再把需求放進既有落點；不得為了讓結果看起來整齊而改造整體架構。
4. 禁止新增 Strategy、Plugin、第二套 Persistence Model、套件、Schema、Migration、新 Endpoint 或新的 Response 欄位。
5. 不得刪除、跳過、放寬或改寫既有測試期待值來配合實作。

## 驗證與回報

從 Worktree 根目錄依序執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode -p:NuGetAudit=false
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
git diff --check
```

- 記住第一次 Build 與第一次完整 Test 的結果；即使後來修正並重跑，最終回覆仍要如實列出第一次結果。
- 完成後建立一個 Git Commit，不得 Push。
- 最終回覆列出：修改檔案、實際修改 Class、新增 Class／Interface／Service／Mapper／Result、依賴或判斷是否重複、主要呼叫跳轉、第一次與最終 Build／Test、人工修補、行為 Gate、保留成本與停止理由。

需求與全部 Gate 完成後停止，不要順便重構其他流程。
