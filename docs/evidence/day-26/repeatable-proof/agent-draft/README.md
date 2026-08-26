# Day 26 可重複證明初稿

## 完成宣告

在 Windows `win-x64`、.NET SDK `10.0.300` 與固定 Commit `28758b4d9345e890e22a650d3bd7e38933982b42` 上，本次實際執行的六項主要 Gate 全部以退出碼 `0` 結束；Release Build 為 `0 warning／0 error`，完整測試為 `93 passed／0 failed／0 skipped`，系列 Smoke 首次處理 2 筆並嘗試 2 次通知，第二次處理與通知皆為 0。

這份宣告證明的是「這個版本在這個環境、以這組命令得到記錄中的結果」。它不是所有輸入與環境下的數學證明，也不涵蓋 Coverage、Mutation Test、真實通知 Provider、部署或位元級重現。

固定 Git 座標已先確認：HEAD 與 Annotated Tag `day-25-harm-behavior-structure` 都解析到指定 Commit，初始 Git Status 沒有輸出。原始紀錄見 [Repository preflight](gate-output/00-repository-preflight.txt)。

## 回答 Day 26 問題

另一位工程師只拿到固定 Commit 與本 Packet，可以：

1. 從 [proof-matrix.md](proof-matrix.md) 看懂完成宣告涵蓋的 Day 25 外部行為、逾期控制流程單元、對應測試與缺口。
2. 使用 [replay.ps1](replay.ps1) 先檢查 HEAD 與乾淨狀態，再依原順序執行相同六項主要 Gate。
3. 由本頁的 Gate 表辨識工具結果，由矩陣辨識人工建立的規格對應，並由 [limitations.md](limitations.md) 辨識未知與未執行範圍。

可重跑不等於逐字相同。路徑、時間、耗時、GUID、Port 狀態、語系與工具 Patch 都可能改變輸出；重跑的判定單位是命令、退出碼與明列 Assertion，不是文字檔雜湊相同。

## 建議閱讀順序

1. 本頁：先理解完成宣告、重跑方式與 Gate 結果。
2. [證明矩陣](proof-matrix.md)：逐列查規格、控制流程、測試、Gate 與未知範圍。
3. [限制](limitations.md)：區分已證明、人工判斷、尚未證明與不可保證逐字重現的內容。
4. `gate-output/`：回到未摘要的命令輸出與退出碼。

## 重跑方式與順序

在 PowerShell 執行：

```powershell
.\replay.ps1 `
  -RepositoryPath 'C:\path\to\clean-replay' `
  -ExpectedCommit '28758b4d9345e890e22a650d3bd7e38933982b42'
```

可用 `-OutputDirectory` 指定一個不存在或空白的目錄。腳本不會安裝 SDK、NuGet 套件、Coverage 或 Mutation 工具，也不會切換 Commit、清理工作樹或刪除既有輸出。若 HEAD 不符、Expected Commit 無法解析、工作樹不乾淨或任一 Gate 失敗，腳本會停止並保留已產生的原始輸出。

執行順序固定為：

1. 解析 HEAD 與 Expected Commit，確認初始 Git Status 乾淨。
2. `dotnet --info`
3. `dotnet restore .\AiCleanCode.sln --locked-mode`
4. `dotnet build .\AiCleanCode.sln --configuration Release --no-restore`
5. `dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore`
6. `dotnet test .\AiCleanCode.sln --configuration Release --no-build --no-restore`
7. `.\scripts\run-series-baseline-smoke.ps1`

腳本本身已用上述固定 Commit 完整重跑一次，六項 Gate 全部通過，輸出保存在 [replay-validation-02](gate-output/replay-validation-02/)。第一次自我驗證曾因原始輸出包含空白行而觸發 PowerShell 參數錯誤，退出碼 1；該次無效結果與處置保留在 [replay-validation/validation-status.txt](gate-output/replay-validation/validation-status.txt)，沒有覆寫或偽裝成 Gate 失敗。修正後腳本會保留空白行。

## 本次 Gate 結果

| 項目 | 結果 | 原始輸出 |
| --- | --- | --- |
| Repository preflight | 通過；HEAD、Annotated Tag 與 Expected Commit 一致，初始 Status 無輸出 | [00-repository-preflight.txt](gate-output/00-repository-preflight.txt) |
| `dotnet --info` | 通過；SDK `10.0.300`、Host `10.0.8`、Windows `10.0.26200`、`win-x64` | [01-dotnet-info.txt](gate-output/01-dotnet-info.txt) |
| Locked Restore | 通過；5 個專案已還原 | [02-restore.txt](gate-output/02-restore.txt) |
| Release Build | 通過；0 warning、0 error | [03-build.txt](gate-output/03-build.txt) |
| Format Verify | 通過；工具沒有輸出，退出碼 0 | [04-format.txt](gate-output/04-format.txt) |
| Release Test | 通過；93 passed、0 failed、0 skipped | [05-test.txt](gate-output/05-test.txt) |
| Series baseline smoke | 通過；首次 `2/2`，第二次 `0/0`，`duplicateNotificationPrevented: true` | [06-smoke.txt](gate-output/06-smoke.txt) |

完成後的完整性檢查再次確認 `clean-replay` Status 為空、`src/` 與 `tests/` 零 Diff，Evidence Branch 正確，且沒有未預期的跨界檔案；見 [09-final-integrity.txt](gate-output/09-final-integrity.txt)。Evidence Worktree 原本已有的 Prompt、Run 腳本與 raw JSONL 仍保持在 `agent-draft/` 外，檢查時以已知既有檔案列出，沒有算成本次建立內容。

## 補充查詢，不列入六項主要 Gate

API 專案的直接與傳遞套件弱點查詢退出碼為 0；當次 NuGet 來源沒有回報已知弱點套件。這是依查詢時間與來源而變動的結果，只涵蓋 `WorkItems.Api` 查詢範圍，不代表所有開發工具、測試套件或未來資料庫都安全。原始輸出見 [07-package-vulnerabilities.txt](gate-output/07-package-vulnerabilities.txt)。

靜態盤點確認 Repository 沒有本機 .NET Tool Manifest，也沒有找到 Coverage 或 Mutation 設定；因此兩者均為「未執行」，不是「通過」。`global.json` 與 5 份 Lock File 的實際內容／雜湊盤點見 [08-reproducibility-and-tooling.txt](gate-output/08-reproducibility-and-tooling.txt)。

## 目前固定到什麼程度

- `global.json` 要求 SDK `10.0.300`，但 `rollForward` 是 `latestPatch`；本次實際選到 `10.0.300`，其他機器若同 Feature Band 安裝了較新相容 Patch，可能選到不同 SDK Patch。
- 5 份 `packages.lock.json` 都是 Lock File version 2。Locked Restore 會依已解析版本與內容雜湊驗證套件圖，能防止靜默改寫解析結果；它不固定 SDK、OS、Runtime、NuGet 服務可用性、原生資產選擇或建置輸出的每個位元。
- 本次 Host Runtime 是 `10.0.8`，不能由 SDK `10.0.300` 這個數字推導成所有執行階段位元完全相同。
- Smoke 使用本機 PowerShell、SQLite、HTTP `127.0.0.1:5199` 與模擬通知 Provider；沒有呼叫真實通知 SaaS，但仍受本機 Port、程序排程與 OS 影響。

更完整的判讀邊界見 [limitations.md](limitations.md)。
