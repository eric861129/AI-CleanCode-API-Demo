# Day 28｜責任範圍限制流程：第三位 Agent 接手

你是新加入的 Agent，沒有參與前兩位 Agent 的實作。請只依 Repository Instruction、Git History、目前程式碼、Diff 與 Tests 接手。

## 固定條件

- 起點必須是 `a9bc6b4`。
- 使用現有 .NET、ASP.NET Core、EF Core 與 xUnit，不新增 NuGet 套件、Migration、Database Schema 或架構層。
- 保留既有 Route、Status Code、重試語意、Outbox 狀態、副作用順序與冪等鍵。
- 公開 API 與必要型別補上繁體中文 XML 文件。

## 小型後續需求

替既有 `GET /api/work-items/{id:guid}/overdue-notification` 的 `200 OK` JSON 新增：

```json
{
  "notificationKind": "Overdue"
}
```

- 欄位值必須來自最新 Outbox 的 `NotificationKind`。
- `404`、`204` 與既有五個欄位保持不變。
- 不得修改 POST retry 的行為。
- 新增或調整 Contract Test，證明欄位來自最新通知。

## 完成條件

- 執行 `dotnet restore .\AiCleanCode.sln --locked-mode`。
- 執行 Release Build、完整 Tests 與 Format Verify。
- 檢查 Diff，說明為了接手而閱讀的檔案、需要修改的落點與任何不確定處。
- 建立一個 Commit，訊息使用 `feat(day28): expose overdue notification kind`。
- 最後回報測試結果、Commit SHA、修改檔案、接手判斷與剩餘風險。
