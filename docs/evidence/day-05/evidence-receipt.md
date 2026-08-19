# Day 5 Evidence Receipt

## 證據身分

- 執行日期：2026-08-04（Asia/Taipei）。
- 產物角色：作者規格基準；作者負責固定需求、可觀察行為、壞味道與主線接受權。
- 實作方式：由 Codex 協助建立與除錯。這不是 Day 5「改善逾期處理，讓它符合 Clean Code」的模糊指令候選，也不拿來宣稱人類手寫優於 AI。
- 後續實驗限制：AI 候選必須從 annotated tag `day-05-author-baseline` 指向的同一版本開始，原始 Prompt、輸出與 Diff 另存，不直接合併主線。

## 執行環境

| 項目 | 實際值 |
|---|---|
| OS | Windows 10.0.26200 x64 |
| .NET SDK | 10.0.300 |
| .NET Host／Runtime | 10.0.8 |
| Target Framework | `net10.0` |
| ASP.NET Core OpenAPI | 10.0.10 |
| EF Core SQLite | 10.0.10 |
| Microsoft.OpenApi transitive pin | 2.7.5 |
| SQLitePCLRaw bundle transitive pin | 2.1.12 |
| 資料庫 | SQLite，本機獨立 smoke database |

套件使用 Central Package Management 與 `packages.lock.json`。`Microsoft.OpenApi` 及 `SQLitePCLRaw.bundle_e_sqlite3` 的 transitive pin 是為了避開還原時實際偵測到的高風險版本，不關閉 NuGet Audit。

## RED 到 GREEN 的真實紀錄

| 次序 | 指令或檢查 | 結果 | 後續處理 |
|---|---|---|---|
| 1 | Day 5 HTTP Smoke 在 API 尚未存在時執行 | `exit 1`，連線被拒絕 | 建立最小 API 實作 |
| 2 | `dotnet restore .\AiCleanCode.sln` | `exit 1`，NU1903 擋下 `Microsoft.OpenApi 2.0.0` 與 `SQLitePCLRaw.lib.e_sqlite3 2.1.11` | 升級頂層 Microsoft 套件並釘住安全的傳遞相依版本 |
| 3 | Release Build | `exit 1`，兩處 Validation Problem Details 型別錯誤 | 改用明確的 `ValidationProblemDetails` |
| 4 | HTTP Smoke | `exit 1`，Windows PowerShell 5.1 的 `Invoke-WebRequest` 發生相容性錯誤 | 加入 `UseBasicParsing` |
| 5 | HTTP Smoke | `exit 1`，SQLite 無法翻譯 `DateTimeOffset` 比較，API 回傳 `500` | 將 UTC 時間以 Unix milliseconds 映射到 SQLite |
| 6 | Locked restore、Release Build、NuGet Audit、HTTP Smoke | 全部 `exit 0` | 凍結基準 |

這些失敗沒有被包裝成「一次成功」。它們分別證明依賴安全、編譯、腳本執行環境與資料庫 Provider 都是可驗證邊界，不是只看程式碼外觀就能推論。

## 最終自動證據

### Locked restore

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode
```

結果：成功，`WorkItems.Api` 依 `packages.lock.json` 還原。

### Release build

```powershell
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
```

結果：成功，0 warnings、0 errors。

### NuGet Audit

```powershell
dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive
```

結果：NuGet 來源未回報指定專案含已知易受攻擊套件。這只涵蓋套件來源提供的已知公告，不等於完整資安驗證。

### HTTP Smoke

```powershell
.\scripts\run-day05-smoke.ps1
```

Runner 每次建立獨立的 SQLite database，以隱藏 Process 啟動 API，等 OpenAPI Endpoint 就緒後執行四個業務 Endpoint 的 Smoke，最後關閉 API。執行輸出、錯誤 Log 與 database 會放在忽略版控的 `artifacts/runtime/`，方便當次追查又不污染基準 Commit。

最終觀察值：

```json
{
  "firstProcessedCount": 2,
  "firstNotificationAttempts": 2,
  "secondProcessedCount": 0,
  "secondNotificationAttempts": 2,
  "knownBaselineDuplicateObserved": true
}
```

結果：`exit 0`。建立、指派、完成、找不到資料與逾期處理的基本行為通過；第二次處理仍重複通知的壞行為也確實被觀察到。

## 版本錨點

本文件不硬寫與自身 Commit 相互遞迴的 SHA。建立 annotated tag 後，使用以下指令取得不可含糊的真實 Commit：

```powershell
git rev-list -n 1 day-05-author-baseline
git show --no-patch --decorate day-05-author-baseline
```

預期工作目錄：`AI-CleanCode-API-Demo` Repository root。Tag 只標記作者規格基準；Day 5 模糊 AI 候選會另存實驗附件與錨點。

## 限制

- 尚無 xUnit Test、Coverage、Mutation Test 或 Architecture Test；它們各自有後續篇章。
- Smoke 使用單一程序、單一 SQLite database 與決定性的本機通知替身。
- 沒有驗證多請求競爭、通知 lost-ACK、資料儲存失敗、正式部署與真實外部整合。
- 本次結果只能證明這個 Commit 在上述環境與輸入下的表現，不能外推成所有 AI、所有 API 或所有團隊的結論。
