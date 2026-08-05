# AI 時代的 Clean Code：Work Item API Demo

這是 iThome 鐵人賽系列「AI 時代的 Clean Code：30 天讓 AI 產出的程式碼可讀、可驗證、可維護」的公開 C#／ASP.NET Core 主案例。

Work Item API 支援建立、指派與完成工作項目，也包含一個刻意保留設計問題的逾期批次流程。這個 Repository 用來保存每天可執行的程式版本，不存放未發布文章、Prompt 原稿或寫作企劃。

## 分支導覽

| 分支 | 用途 | 與前一天的 Production Code 差異 |
|---|---|---|
| `main` | 目前最新、經作者驗證的公開版本。 | 隨系列進度更新。 |
| `day-05` | Day 5 作者基準。 | 第一個公開 API 版本。 |
| `day-05-ai-candidate` | Day 5 模糊指令產生的 AI 候選，僅供比較，不會合併 `main`。 | 抽離逾期流程並加入 `TimeProvider`，同時產生未授權的回應文字與副作用順序變更。 |
| `day-06` | Day 6 需求拆解完成時的 API 狀態。 | 無；Day 6 只整理工作單，不修改 Production Code。 |

後續有程式變更的文章會新增對應的 `day-XX` 分支。若某一天只處理企劃、規格或證據，該分支可以與前一天指向同一個 Commit，避免為了製造差異而修改程式。

## 下載 Day 5 作者基準

- [下載 ZIP](https://github.com/eric861129/AI-CleanCode-API-Demo/archive/refs/tags/day-05-author-baseline.zip)
- [瀏覽 `day-05`](https://github.com/eric861129/AI-CleanCode-API-Demo/tree/day-05)
- [比較作者基準與 AI 候選](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-05...day-05-ai-candidate)

## 執行

需要 .NET 10 SDK。`global.json` 以 `10.0.300` 為基準，允許使用較新的 Patch。

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet run --project .\src\WorkItems.Api\WorkItems.Api.csproj --no-build --configuration Release
```

預設資料庫是 `src/WorkItems.Api/workitems.db`。若要改用其他位置，可設定 `ConnectionStrings__WorkItems`。

## Day 5 HTTP Smoke

```powershell
.\scripts\run-day05-smoke.ps1
```

腳本會建立獨立的 SQLite Database、啟動 API、執行四個業務 Endpoint，再關閉由它啟動的 Process。Day 5 基準刻意保留一個已知行為：第二次執行逾期批次時，狀態不會再次轉換，通知卻仍會再次嘗試。

這是教學用 Demo，不是建議直接套用到 Production 的 ASP.NET Core 專案範本。
