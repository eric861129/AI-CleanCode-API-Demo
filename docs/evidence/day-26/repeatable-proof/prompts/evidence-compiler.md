# Day 26 Evidence Compiler

你正在替公開的 Work Item API 建立一份「可重複的證明」初稿。你的任務是整理證據，不是修改產品。

## 固定條件

- 執行模型：Codex GPT-5.6 Sol（high）。
- 目前工作目錄是 Evidence Worktree，Branch 為 `experiment/day-26/evidence-compiler`。
- 待驗證的乾淨 Repository 位於目前工作目錄的 `..\clean-replay`。
- 待驗證版本必須是 Annotated Tag `day-25-harm-behavior-structure` 指向的 Commit：`28758b4d9345e890e22a650d3bd7e38933982b42`。
- 只允許新增或修改 `docs/evidence/day-26/repeatable-proof/agent-draft/`。
- 禁止修改 `src/`、`tests/`、Solution、套件版本、Lock File、既有 Evidence 與 Repository Instruction。
- 不要 Commit、Tag、Push 或移除檔案。

## 你要回答的問題

另一位工程師只拿到固定 Commit 與這份 Evidence Packet，能否理解完成宣告涵蓋什麼、執行相同 Gate，並區分工具結果、人工判斷與未知範圍？

## 必做工作

1. 先驗證乾淨 Repository 的 HEAD、Git Status、Tag 與 Commit 是否符合固定條件；不符合就停止。
2. 盤點逾期處理與通知重試的主要控制流程，將功能拆成可以個別理解與驗證的單元。
3. 追蹤 Day 25 已明列的外部行為與結構條件，確認各自能對應到哪些測試或 Gate。
4. 從乾淨 Repository 執行下列 Gate，保留完整命令、退出碼與原始輸出：
   - `dotnet --info`
   - `dotnet restore .\AiCleanCode.sln --locked-mode`
   - `dotnet build .\AiCleanCode.sln --configuration Release --no-restore`
   - `dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore`
   - `dotnet test .\AiCleanCode.sln --configuration Release --no-build --no-restore`
   - `scripts\run-series-baseline-smoke.ps1`
5. 檢查 Repository 是否已具備 Coverage、Mutation Test、套件弱點查詢與跨環境重現所需條件。缺少工具或依賴外部服務時，標成「未執行」或「受限」，不要寫成通過。
6. 在 `docs/evidence/day-26/repeatable-proof/agent-draft/` 建立：
   - `README.md`：完成宣告、重跑順序、Gate 結果與閱讀方式。
   - `proof-matrix.md`：規格／控制流程單元／測試或 Gate／結果／證據位置／未知範圍。
   - `replay.ps1`：接受 Repository Path 與 Expected Commit，檢查乾淨狀態並依序執行主要 Gate。腳本不得自動安裝 SDK、套件或額外工具。
   - `limitations.md`：清楚區分已證明、人工判斷、尚未證明與無法保證逐字重現的項目。
   - `gate-output/`：保存每項實際執行 Gate 的原始輸出。
7. 檢查 `global.json`、所有 `packages.lock.json` 與實際 `dotnet --info`。說明目前可以固定到什麼程度，不要把相容 Patch、相同套件解析與位元級重現混為一談。

## 完成標準

- 每個通過宣告都能連到原始輸出。
- 每個規格都能連到可理解的程式單元與驗證方式，或明列缺口。
- 失敗、跳過、網路限制與人工判斷都可見。
- 不把測試與工具輸出描述成完整數學證明。
- 不宣稱 SaaS 模型能逐字產生相同輸出。
- Production Code 與 Tests 保持零 Diff。

完成後，只回報建立的檔案、Gate 結果、仍缺少的證據，以及你認為這份初稿最容易誤導讀者的地方。
