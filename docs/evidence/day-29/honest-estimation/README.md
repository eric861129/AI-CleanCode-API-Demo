# Day 29 Public Evidence：AI 單點工時與誠實估算

本目錄保存 Day 29 的完整 Prompt、原始 Session、執行後設資料、Repository 基準、結構化估算與獨立覆核。

本次沒有實作 Production Code。實驗只比較估算輸出是否能揭露假設、未知、風險、範圍與重新估算條件，不能判定哪個工時最接近真實完工時間。

## 快速閱讀

1. [實驗控制](./experiment-control.md)
2. [Repository 基準摘要](./repository-baseline.md)
3. [實驗結果與限制](./experiment-results.md)
4. [單點估算 Prompt](./prompts/single-point-estimate.md)
5. [Repository 結構化估算 Prompt](./prompts/calibrated-estimate.md)
6. [獨立覆核 Prompt](./prompts/independent-review.md)
7. [固定 Sol／high 執行腳本](./run-codex-estimator.ps1)

## 原始 Session

`raw.jsonl` 原樣保留 Codex CLI 的 stdout／stderr 串流，因此也包含週期性的模型快取 TTL 警告。五個 Run 的 Exit Code 都是 0，Metadata 顯示起訖 Commit 相同、工作樹維持乾淨；這些 CLI 警告與估算內容無關，所以正文沒有把它們列為實驗結果。

### 相同 Prompt 的三次單點估算

- [Run 01：156.0 小時](./runs/single-point-run-01/last-message.md)
  - [Raw JSONL](./runs/single-point-run-01/raw.jsonl)
  - [Run Metadata](./runs/single-point-run-01/run-metadata.json)
- [Run 02：84.0 小時](./runs/single-point-run-02/last-message.md)
  - [Raw JSONL](./runs/single-point-run-02/raw.jsonl)
  - [Run Metadata](./runs/single-point-run-02/run-metadata.json)
- [Run 03：48.0 小時](./runs/single-point-run-03/last-message.md)
  - [Raw JSONL](./runs/single-point-run-03/raw.jsonl)
  - [Run Metadata](./runs/single-point-run-03/run-metadata.json)

### 結構化估算與覆核

- [Repository 結構化估算](./runs/calibrated-estimate/last-message.md)
  - [Raw JSONL](./runs/calibrated-estimate/raw.jsonl)
  - [Run Metadata](./runs/calibrated-estimate/run-metadata.json)
- [獨立覆核](./runs/independent-review/last-message.md)
  - [Raw JSONL](./runs/independent-review/raw.jsonl)
  - [Run Metadata](./runs/independent-review/run-metadata.json)

## 固定座標

```powershell
git clone https://github.com/eric861129/AI-CleanCode-API-Demo.git
Set-Location .\AI-CleanCode-API-Demo
git switch --detach day-28-team-productivity
```

- 起始 Commit：`65e68e7977dec0284cd9450d1a82a0f38c448db0`
- 模型：Codex GPT-5.6 Sol（high）
- Codex CLI：`0.145.0`
- 五個 Session 都以相同 Commit 開始與結束，工作樹維持乾淨。
- Baseline Release Build：0 Warning、0 Error。
- Baseline Tests：113 項通過，0 Failed、0 Skipped。

## 判讀重點

- 同一個模型、Prompt 與 Repository 仍可能產生 48、84、156 小時三種答案。
- 三份答案不能直接取平均，因為它們共享未知，也各自補了不同假設。
- 結構化 Session 提出的約 130～370 小時仍是工程情境，沒有經過實際工時校準，也不是統計分布。
- 獨立 Reviewer 指出，精確情境工時、30 小時內部分配、機率與 AI 效率折扣都缺少現有依據。
- 30 小時只有在 User 選擇它作為限時探索的風險預算時才成立；它不是本實驗驗證出的最佳估算。
- Agent 的肯定語氣、Token、執行秒數、LOC 與 Commit 數都不能替代交付證據。
