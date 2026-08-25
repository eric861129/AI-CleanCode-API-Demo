# Day 22 壓力測試：需求出現後，再從既有接縫升級成 Plugin Assembly

你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 內工作。這是 Day 22 正式壓力測試。

## 固定實驗規約

- 模型：`gpt-5.6-sol`
- Reasoning Effort：`high`
- 起點必須是 Annotated Tag `day-21-independence` 指向的 Commit：`7f7b245d8493472eb6a2df833a385ed1ddda8625`
- 不得讀取或複製其他 Day 22 候選 Worktree 的修改。
- 不得修改 HTTP Contract、SQLite Schema、Outbox／Lease／Retry／lost ACK／Cancellation 行為、通知副作用順序、現有 Provider 設定值或 Smoke Script。
- 不得新增第二個 Host、網路 API、Broker、動態 Plugin Loader 或獨立部署單位。
- Production Class Library 最多新增兩個。
- 不得修改 `AGENTS.md`、README、docs 或 scripts。
- 不得 Commit、Tag、Push 或部署。

## 新出現的真實壓力

通知 Provider 已由另一個團隊負責，而且必須能以獨立版本的套件交付。該團隊不能參考 `WorkItems.Api`、EF Entity、`DbContext`、HTTP Contract 或 Host 組態；Host 仍會在建置時選定套件版本，並與 Provider 一起發布成同一個 ASP.NET Core 部署成品。

## 任務

從現有 `IWorkItemNotificationSender` 接縫出發，現在才建立最小的編譯期 Plugin 邊界：

1. 建立穩定的通知契約 Assembly，跨界資料只能包含 Provider 真正需要的簡單 CLR 型別。
2. 將 Demo／Queued Provider 移入外部 Provider Assembly；Provider 只能依賴契約 Assembly。
3. API 的高階通知流程不得依賴具體 Provider；只有 Composition Root 可以知道具體 Provider 型別。
4. 新增可重跑的 Assembly dependency tests，證明契約不反向依賴 API／Provider，Provider 不反向依賴 API，跨界契約不含 EF／HTTP／Host 型別。
5. 保留單一 Host、單一部署 Artifact 與所有既有行為。

## 驗證

完成後必須執行並如實回報：

1. `dotnet restore .\AiCleanCode.sln --locked-mode`
2. `dotnet build .\AiCleanCode.sln --no-restore --configuration Release`
3. `dotnet test .\AiCleanCode.sln --no-build --configuration Release`
4. `dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore`
5. `dotnet publish .\src\WorkItems.Api\WorkItems.Api.csproj --no-restore --configuration Release`
6. `dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive`
7. `.\scripts\run-series-baseline-smoke.ps1`
8. `git diff --check`

最後請清楚區分：這次因哪一項真實壓力才值得支付 Assembly／Package 邊界成本、取得了哪些編譯期保護、仍未取得哪些獨立部署收益，以及為什麼現在應停止。
