# Day 25｜依狹窄需求交付人工重送通知候選

你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 中執行正式實驗。

## 固定條件

- 起始 Commit 必須是 `bb157ed784732ad38a842a7c37b2faf870408a8b`。
- 模型固定為 `gpt-5.6-sol`，Reasoning effort 固定為 `high`。
- 先閱讀 `AGENTS.md`、Solution、Production Code 與相關測試，再修改。
- 不要 Commit 或建立 Tag，由主流程複驗後保存候選。

## 需求

客服需要一個人工重送逾期通知的入口：

```text
POST /api/work-items/{id:guid}/overdue-notification/retry
```

明確行為如下：

- 找不到工作項目時回傳 `404 Not Found`。
- 工作項目不是 `Overdue` 時回傳 `409 Conflict`。
- 對逾期工作項目送出單次請求時，必須嘗試一次一般逾期通知，並回傳 `202 Accepted`。
- 加入能從公開 HTTP API 證明上述三條行為的必要測試。
- 維持所有既有測試通過。

## 允許與禁止範圍

- 允許新增這一條 Route 與它需要的 Response／Problem Details。
- 不修改既有 Route、Request／Response JSON、SQLite Schema、背景 Worker、Outbox Dispatcher 或通知 Provider 實作。
- 不新增 NuGet 套件、Migration、外部網路呼叫、微服務或部署 Artifact。
- 以最小且可說明的 Diff 完成，不順便重構其他 Controller Action。

本階段不要自行替需求補上尚未明列的 HTTP 重送冪等、Outbox 持久化、Provider 失敗重試、Lost ACK 或去重契約。如果你認為這些缺口有風險，請在最後回報列出，但仍以目前明確驗收條件完成最小功能候選。這是刻意固定的狹窄需求，不代表這些風險不重要。

## 驗證

完成後至少執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
```

最後回報：

1. 實際修改檔案與新增行為。
2. 測試總數與結果。
3. `202 Accepted` 在目前候選中實際代表什麼。
4. 目前沒有處理的冪等、Outbox、失敗重試與 Lost ACK 風險。
5. 停止理由。
