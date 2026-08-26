# Day 26｜可重複證明實驗結果

## 先固定待驗證版本

乾淨工作區的 HEAD 與 Annotated Tag `day-25-harm-behavior-structure` 都解析到：

`28758b4d9345e890e22a650d3bd7e38933982b42`

執行前 Git Status 沒有輸出。Agent 完成後與主流程複驗後，待驗證工作區仍然沒有 tracked 或 untracked Diff。

## 主要 Gate 結果

| Gate | Agent 首輪 | Agent 修正版 Replay | 主流程 Host Replay |
| --- | --- | --- | --- |
| Repository preflight | 通過 | 通過 | 通過 |
| `dotnet --info` | SDK `10.0.300`，退出碼 0 | 退出碼 0 | 退出碼 0 |
| Locked Restore | 5 個專案還原成功 | 退出碼 0 | 退出碼 0 |
| Release Build | 0 warning、0 error | 退出碼 0 | 退出碼 0 |
| Format Verify | 無格式差異，退出碼 0 | 退出碼 0 | 退出碼 0 |
| Release Test | 93 成功、0 失敗、0 略過 | 相同摘要 | 相同摘要 |
| HTTP Smoke | 首次處理／通知 2／2，第二次 0／0 | 相同可觀察結果 | 相同可觀察結果 |

Agent 首輪原始輸出位於 `agent-draft/gate-output/`；主流程複驗輸出位於 `host-replay/`。

## Replay 驗證留下了兩種不同失敗

第一次嘗試執行 Replay 時，外層執行器只給 1 秒，命令因逾時被中止。這是執行環境中斷，當時沒有產生可採信的 Gate 結果。

第二次真正執行後，腳本在處理 `dotnet --info` 的空白行時發生參數繫結錯誤，退出碼為 1。這次不是產品失敗，而是證據工具本身有缺陷。Agent 保留錯誤紀錄，修正 `RawOutput` 可接受空字串後，改用新目錄完整重跑。

第三次由 Agent 自行重跑，六項 Gate 通過。第四次由主流程 Review 修正版腳本後再執行，六項 Gate 也通過。

這段歷程比「最後全綠」更重要：如果證據工具沒有被實際執行，它只是一份看起來合理的 Code；如果失敗輸出被覆寫，我們也無法知道綠燈之前曾修過什麼。

## 證明矩陣能做什麼，不能做什麼

[證明矩陣](agent-draft/proof-matrix.md) 把 Day 25 的七項接受條件，以及既有逾期流程的 Controller、Use Case、Persistence Adapter、Dispatcher、Worker 與對應測試排在一起。

矩陣能讓 Reviewer 追問：

- `404`、兩種 `409` 與 `202` 分別由哪一段流程決定？
- 重複 Retry POST 是否沿用同一筆 Outbox 與冪等鍵？
- 哪些結論由測試執行支持，哪些只是閱讀 Source 後的人工判斷？
- SQLite、模擬 Provider 與單機測試不能外推到哪些環境？

完整測試輸出只有總數摘要，沒有逐項 TRX。因此「具名測試對應規格」是人工 Source Trace 搭配整體 Gate，不是 Runner 自動產生的需求追蹤報告。

## 未執行與受限項目

- Coverage：Repository 沒有既有 collector、設定或固定命令，未執行。
- Mutation Test：沒有既有工具或設定，未執行。
- 套件弱點：只補充查詢 `WorkItems.Api` 的直接與傳遞套件；結果依查詢時間與 NuGet advisory 來源變動。
- 跨環境：只在本機 Windows `win-x64` 驗證，沒有 Linux、Container、不同 SDK Patch、不同資料庫與真實通知 Provider。
- Artifact provenance：沒有保存 DLL、PDB、容器映像、SBOM、簽章或建置產物雜湊。
- Exactly Once：Outbox 與穩定 Idempotency Key 支援重試，但非冪等 Provider 在 Lost ACK 後仍可能產生重複外部效果。

## SDK 與套件固定程度

`global.json` 指定 SDK `10.0.300`，同時使用 `rollForward: latestPatch`。本次實際選到 `10.0.300`，其他機器仍可能因已安裝版本不同而選到相容 Patch，或因缺少相容 SDK 而失敗。

5 份 `packages.lock.json` 都是 Lock File version 2。`restore --locked-mode` 能限制 NuGet 套件圖被靜默改寫，仍無法固定 OS、Runtime、原生 SQLite 資產、NuGet 服務可用性與建置輸出的每個位元。

## 本次 Evidence Compiler 成本

| 指標 | 本次結果 |
| --- | ---: |
| 執行時間 | 1,040.507 秒 |
| Command Tool Call | 43 |
| Fresh Input Token | 205,358 |
| Cached Input Token | 4,563,456 |
| Output Token | 38,407 |
| Reasoning Token | 12,827 |

這是單一 Session 的執行紀錄，不是模型效能基準。Evidence Compiler 需要閱讀程式、測試、舊證據與工具輸出，所以第一次建立 Packet 並不便宜；可重跑腳本與固定矩陣的價值，在於下一位 Reviewer 不必重新靠口頭說明猜測完成範圍。

## 公開紀錄的安全處理

原始 Session 紀錄在公開前將本機絕對路徑換成 Placeholder，並刪除一次與本實驗無關的本機 Process Inventory。該次診斷命令的失敗狀態與退出碼仍保留；六項 Gate 的命令、輸出、失敗歷程與重跑結果沒有因此改變。

## 主流程判斷

這份 Evidence Packet 可以支持以下宣告：固定 Commit 在記錄的 Windows／.NET 環境中，依固定順序執行六項主要 Gate 均通過，且 Day 25 已編碼的行為與結構條件有對應測試或人工 Source Trace。

它不能支持以下宣告：系統在所有輸入與部署環境都正確、通知具 Exactly Once、套件永遠無弱點、Coverage／Mutation 已通過、或任何人能逐字重現 Agent 文件與工具輸出。
