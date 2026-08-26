# Day 26 證據限制

## 已證明

- 初始 `clean-replay` 的 HEAD 是 `28758b4d9345e890e22a650d3bd7e38933982b42`，Git Status 無輸出；本機 Annotated Tag `day-25-harm-behavior-structure` peel 後也是同一 Commit。
- 在原始輸出記錄的 Windows `win-x64`、SDK `10.0.300`、Host Runtime `10.0.8` 環境中，六項主要 Gate 都以退出碼 0 結束。
- Release Build 在該次執行回報 0 warning／0 error；完整測試回報 93 passed、0 failed、0 skipped。
- Smoke 的實際 JSON 顯示首次處理 2 筆／通知 2 次，第二次處理與通知皆為 0，且 `duplicateNotificationPrevented` 為 `true`。
- 固定 Commit 的測試來源包含 Day 25 七項接受條件與逾期處理的重要成功、失敗、取消、Lease、lost ACK 及邊界情境；其對應關係列在 [proof-matrix.md](proof-matrix.md)。
- API 專案的當次 NuGet 弱點查詢成功，所用來源當時沒有回報已知弱點套件。

「已證明」只表示有本次 Repository Source、測試或工具輸出支持；不表示對所有未列舉狀態都成立。

## 人工判斷

- 將 Day 25 接受條件對應到 Controller、Use Case、Persistence Adapter、具名測試與 Gate，是人工 Source Trace，不是測試 Runner 自動產生的 Requirement Traceability。
- 「Controller 沒有第二條直接通知路徑」由目前 Source 與字串型 Architecture Test 支持；把它視為較低結構風險仍是設計判斷，不是產品行為的數學性質。
- `202 Accepted` 被解讀為「既有可靠意圖已成功重新排定」，是 Day 25 的人類契約決策。工具只能檢查已編碼的行為，不能替產品 Owner 證明這個語意永遠正確。
- 矩陣中的「控制流程單元」是為閱讀與重驗建立的分解；它不是新的 Production 邊界，也不授權新增 Layer。
- 將 Coverage、Mutation、跨環境、真實 Provider 與部署列為缺口，是風險分類，不表示它們都必須在這個 Demo 的同一工作單補齊。

## 尚未證明

- **Coverage 未執行**：Repository 沒有找到 Coverage collector、工具、設定或既定命令。本 Packet 不知道 Line／Branch Coverage，也不把 93 項測試換算成覆蓋率。
- **Mutation Test 未執行**：沒有找到本機 Tool Manifest、Stryker／Mutation 設定或套件。本 Packet 不知道測試能攔下多少行為突變。
- **個別測試事件未保存**：`dotnet test` 原始輸出只有整體 93 項摘要，沒有 TRX 或逐項名稱／耗時。矩陣用測試 Source 定位，不能聲稱 Packet 保存了每項執行事件。
- **弱點查詢範圍有限**：只查 `WorkItems.Api.csproj` 的直接與傳遞套件；沒有涵蓋所有測試工具、SDK、OS、PowerShell、Git、NuGet Client 或未來公告。結果也會隨 NuGet advisory 資料變動。
- **沒有跨環境驗證**：Linux、macOS、Container、不同 CPU、不同檔案系統、不同語系、不同 SDK Patch 與 Runtime 組合都未執行。
- **沒有部署或真實外部服務**：沒有 staging／production、真實通知 Provider、真實網路 Lost ACK、真實接收者、真實流量或事故資料。
- **沒有完整非功能證據**：沒有效能、負載、長時間 Worker、資源耗用、可用性、資安掃描、授權或個資流程驗證。
- **沒有 Exactly Once 保證**：Outbox 與穩定 Idempotency Key 支持重試；非冪等 Provider 在 lost ACK 後仍可能重複外部效果。既有測試本身也保留這個反例。
- **資料庫範圍有限**：Concurrency、Lease 與條件更新只在 SQLite 測試模型驗證，不能直接外推到其他資料庫、隔離層級或多節點部署。
- **沒有 Artifact provenance**：沒有保存 DLL、PDB、容器映像、SBOM、簽章或建置產物雜湊，因此不能驗證兩次建置產物相同。

Replay 腳本第一次自我驗證曾因空白輸出行的參數驗證錯誤而以退出碼 1 停止；這不是產品 Gate 失敗。錯誤已修正，第二次完整重跑六項 Gate 成功。失敗與成功輸出分開保留，避免只展示成功結果。

## 重現能固定到哪裡

`global.json` 指定 `10.0.300`，同時允許 `latestPatch` roll-forward。這能把 SDK 約束在相容 Patch 選擇規則內，但不是「所有機器強制同一 SDK 位元」。本次 `dotnet --info` 證明實際選到 `10.0.300`；未來或另一台機器可能因已安裝 SDK 集合不同而選到相容的不同 Patch，或因沒有相容 SDK 而直接失敗。

所有 5 份 `packages.lock.json` 都是 version 2，Locked Restore 能固定 NuGet 解析版本並用內容雜湊驗證套件內容。這比只固定直接套件版本更強，但仍不等於：

- NuGet 來源或本機快取永遠可用；
- SDK、MSBuild、Runtime、OS 與原生 SQLite 資產相同；
- 相同套件圖必然產生位元完全相同的 DLL／PDB；
- 建置、測試與 Smoke 的文字輸出相同。

本次 Host Runtime 是 `10.0.8`，SDK 是 `10.0.300`。兩者屬不同版本維度，不能只看其中一個數字宣稱執行環境完全固定。

## 無法保證逐字重現

- Restore／Build／Test 會輸出絕對路徑、還原與執行耗時；OS 語系也會改變工具文字。
- Smoke 每次產生新的 `runId`、Work Item GUID、SQLite 檔名與程序輸出，並使用當下可用的 localhost Port。
- 測試排程、CPU、磁碟、NuGet cache、網路狀態與工具 Patch 會改變順序或時間。
- NuGet 弱點查詢依賴查詢當下的來源與 advisory 資料，後續重跑可能合理地得到不同結果。
- SaaS 模型輸出受模型部署、服務端更新、取樣與上下文影響。本 Packet 固定的是本次實驗標示為「Codex GPT-5.6 Sol（high）」及保存的輸出，不宣稱任何模型能逐字再產生相同文件。

因此，合理的重現目標是：取得指定 Commit、滿足 SDK 選擇規則、Locked Restore 成功，並讓相同 Gate 的退出碼與明列行為 Assertion 成立；不應要求原始文字或產物位元完全相同。
