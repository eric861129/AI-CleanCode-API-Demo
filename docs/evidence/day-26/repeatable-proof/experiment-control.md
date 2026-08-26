# Day 26｜可重複證明實驗規約

## 唯一問題

可推理的控制流程、功能分解、測試與工具證據，如何組成第三方可以重跑、也不會誇大涵蓋範圍的完成宣告？

## 固定變因

- 待驗證版本：`28758b4d9345e890e22a650d3bd7e38933982b42`
- Annotated Tag：`day-25-harm-behavior-structure`
- Evidence Compiler：Codex `gpt-5.6-sol`、`high`
- Agent 工作區：以 `series-v2` 建立的隔離 Evidence Worktree
- 驗證工作區：Detached HEAD、固定在待驗證 Commit 的乾淨 Worktree
- 禁止 Agent 修改：`src/`、`tests/`、Solution、套件版本、Lock File、既有 Evidence 與 Repository Instruction

## Evidence Compiler 的責任

Agent 不負責修改產品，而是：

1. 驗證 HEAD、Tag、Commit 與初始 Git Status；
2. 追蹤 Day 25 接受版本的逾期處理與人工通知重試流程；
3. 將規格對應到可理解的程式單元、具名測試、Gate 與未知範圍；
4. 執行主要 Gate並保存完整命令、原始輸出與退出碼；
5. 建立可重跑腳本與限制頁；
6. Coverage、Mutation、跨環境或外部服務缺少條件時，必須標成未執行或受限。

完整輸入見 [Evidence Compiler Prompt](prompts/evidence-compiler.md)。

## 六項主要 Gate

```
dotnet --info
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --configuration Release --no-restore
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
dotnet test .\AiCleanCode.sln --configuration Release --no-build --no-restore
.\scripts\run-series-baseline-smoke.ps1
```

## 主流程複驗

主流程不直接採信 Agent 的完成回報。必須先 Review `replay.ps1`，再以同一個固定 Commit 與乾淨工作區重新執行，並將輸出保存到 `host-replay/`。

這次 Host Replay 與 Agent Replay 使用同一台 Windows 主機，所以能排除 Agent 只寫報告、沒有留下可執行流程的問題，不能取代跨 OS、跨 SDK Patch、跨資料庫或真實 Provider 驗證。

## 驗收條件

- 每項完成宣告都能連到原始輸出或明確的人工作業判斷。
- 每項規格都能連到可理解的控制流程單元與驗證方式，或清楚標示缺口。
- 失敗、跳過、未執行、網路或環境限制不得被隱藏。
- Production Code 與 Tests 保持零 Diff。
- Evidence Packet 不得被描述成完整數學證明、Exactly Once 或位元級重現。
