# Work Item API Repository Context

## 適用範圍

本文件適用於整個 Repository。本次任務的需求與範圍以 User Prompt 為準。

## 專案事實

- 技術線為 .NET 10、ASP.NET Core Controller API、EF Core 10 與 SQLite。
- Solution 包含主要 API、Service Level 元件、模擬外部通知 SDK、Reporter 與對應測試。
- HTTP API 使用 Request／Response DTO，不直接輸出 EF Core Entity。
- `DueAtUtc` 與 `CreatedAtUtc` 以 Unix milliseconds 儲存，維持 UTC 語意。
- `WorkItem` 以 `ConcurrencyToken` 執行應用程式管理的樂觀並行控制。
- 逾期通知透過 Outbox、Lease、穩定 Idempotency Key 與可人工重試流程處理。
- Work Item 狀態目前使用 `Open`、`Overdue` 與 `Completed` 字串。

## 既有行為與邊界

- HTTP Route、Method、Status Code、DTO 與 JSON 欄位屬公開契約。
- Validation Problem Details 的欄位與繁體中文訊息屬可觀察行為。
- 通知建立、傳送、重試、Lease、Idempotency Key 與 Outbox 狀態是獨立副作用邊界。
- 固定 `TimeProvider`、獨立 SQLite 與可觀察通知 Sender 用於測試，不代表正式部署拓樸。
- 本次需求沒有授權修改既有逾期處理、通知投遞、人工重試、Outbox Schema 或 Service Level 行為。

## C# 與測試慣例

- 維持 Nullable Reference Types 與 TreatWarningsAsErrors。
- I/O 使用 `async`／`await`，接受並向下傳遞 `CancellationToken`。
- 公開 API、必要型別與屬性使用繁體中文 XML 文件。
- 測試使用 xUnit v3、`WebApplicationFactory`、固定時間與獨立 SQLite。
- 不為本次需求新增 NuGet 套件、Project、資料表或 Migration。

## 驗證指令

在 Repository 根目錄執行：

```
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
.\scripts\run-series-baseline-smoke.ps1
```

## 實驗 Fixture

- `AGENTS.md` 與 `.agents/skills/` 由實驗主流程提供，不是本次 Product Diff。
- 不修改、移動、提交或刪除實驗 Fixture。
- 完成後只提交 Production Code 與 Tests。

## 停止條件

- Repository、需求與測試對同一行為互相矛盾。
- 必須修改未授權的通知、Outbox、Schema、套件或 Project 才能完成。
- 驗證失敗原因無法確認。
