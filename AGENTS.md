# Work Item API Repository Instruction

## 適用範圍

本文件適用於整個 Repository。若任務另外指定更小範圍，以任務工作單為準。

## 專案事實

- 技術線為 .NET 10、ASP.NET Core Controller API、EF Core 10 與 SQLite。
- Solution 目前只有 `src/WorkItems.Api`，沒有前端、登入、微服務或雲端部署。
- API 使用 DTO，不直接輸出 EF Core Entity。
- `DueAtUtc` 與 `CreatedAtUtc` 以 Unix milliseconds 儲存，維持 UTC 語意。
- Day 5 作者基準刻意保留重複通知與通知先於資料儲存等行為，除非工作單明確要求，不能順手修正。

## 外部契約

修改前先確認並保留下列可觀察行為：

- HTTP Route、Method 與 Status Code。
- Request／Response DTO 與 JSON 欄位名稱。
- Validation Problem Details 的欄位與繁體中文訊息。
- 逾期處理的統計語意、通知次數與既有副作用順序。

若任務需要改變其中一項，工作單必須明列新舊行為與驗收方式。

## C# 慣例

- 維持 Nullable Reference Types 與 TreatWarningsAsErrors。
- I/O 使用 `async`／`await`，接受並向下傳遞 `CancellationToken`。
- 公開 API、必要型別與屬性使用繁體中文 XML 文件；不要加入逐行重述 Code 的註解。
- 名稱表達領域意圖，避免只用 `data`、`result`、`item` 等無法區分角色的名稱。
- 不因為「更 Clean」就預設要新增 Layer、Interface、Service、Pattern 或套件。

## 修改流程

1. 先定位真實檔案、符號、呼叫端、資料流與副作用。
2. 提出修改計畫，列出預計變更檔案、保留行為與驗證方式。
3. 取得工作單授權後，才修改檔案。
4. 每個 Diff 只處理一個能說清楚的理由；發現第二個問題時另列工作單。
5. 重構前先建立或確認能描述既有行為的測試，不為了讓重構通過而改寫期待值。

## 驗證指令

在 Repository 根目錄執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive
.\scripts\run-day05-smoke.ps1
```

Repository 出現測試專案後，還要執行該版本文件指定的 `dotnet test` 命令。

## 禁止事項

- 不修改工作單未授權的 Production 檔案。
- 不新增產品功能、資料庫 Schema、套件或架構層來完成單純重構。
- 不用 Formatter、Analyzer 或大量重新命名製造無關 Diff。
- 不把 Build、Coverage 或 Smoke 全綠直接解讀成需求與全部行為正確。

## 停止條件

遇到以下任一情況，停止修改並回報：

- 需求中的名詞、行為或相容性邊界無法從 Repository 與工作單確認。
- 必須超出允許檔案或改變外部契約才能完成。
- 現有測試、工作單與 Production Code 描述的行為互相矛盾。
- 驗證失敗的根因尚未確認。
