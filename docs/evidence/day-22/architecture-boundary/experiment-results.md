# Day 22 架構邊界實驗結果

## 結論

目前系列版本保留 `day-21-independence` 已存在的通知接縫，不增加 Production Diff。`day-22-architecture-boundary` 因此與前一個 Tag 指向同一個 Commit `7f7b245d8493472eb6a2df833a385ed1ddda8625`。

原因是目前只有 Provider 可替換需求，尚未出現獨立套件、版本、團隊交付、程序或部署壓力。既有 `IWorkItemNotificationSender`、Demo／Queued Provider 與 Composition Root 已能隔離目前的變化。

Namespace 與 Plugin 候選均可運作，也都有適用情境；本次沒有把「架構最完整」當作接受條件。

## 固定規約

- 起點：`day-21-independence^{}`／`7f7b245d8493472eb6a2df833a385ed1ddda8625`
- 模型：`gpt-5.6-sol`
- Reasoning Effort：`high`
- 每組三個獨立 Codex Session 與 Git Worktree
- 不新增第二個 Host、Database、Broker、Network API 或部署單位
- HTTP、SQLite、Outbox、Atomic Claim、Lease、Idempotency Key、lost ACK、Cancellation、Retry 與 Provider 行為保持

## 九次正式實驗

| 候選 | Run | Commit | Production Project | Diff | 完整測試 | Agent 結果 |
| --- | --- | --- | ---: | ---: | ---: | --- |
| 保留現有接縫 | 01 | `7f7b245` | 3 | 0 | 70／70 | 零 Diff |
| 保留現有接縫 | 02 | `7f7b245` | 3 | 0 | 70／70 | 零 Diff |
| 保留現有接縫 | 03 | `7f7b245` | 3 | 0 | 70／70 | 零 Diff |
| Namespace 邊界 | 01 | `24a0b58` | 3 | +292／-158 | 73／73 | 通過 |
| Namespace 邊界 | 02 | `04e96aa` | 3 | +282／-158 | 71／71 | 通過 |
| Namespace 邊界 | 03 | `848c518` | 3 | +265／-158 | 71／71 | 通過 |
| Plugin Assembly | 01 | `48cdba6` | 5 | +408／-337 | 73／73 | 通過 |
| Plugin Assembly | 02 | `f898048` | 5 | +347／-219 | 73／73 | 通過 |
| Plugin Assembly | 03 | `22eb8cd` | 5 | +516／-364 | 75／75 | 通過 |

Diff 使用候選 Commit 的 Git 統計。測試數差異來自候選新增的邊界測試數量，不代表分數高低。

三組 Smoke 都保留相同結果：第一次處理 2 筆並嘗試 2 次通知，第二次重跑處理與通知皆為 0，沒有產生重複通知。

## 主流程重新驗證

主流程沒有只採信 Agent 的完成訊息，另行重跑代表候選：

| 驗證對象 | Locked Restore | Release Build | Tests | Format | Vulnerability | Smoke | Publish |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 系列接受版本／現有接縫 | 通過 | 0 warning／0 error | 70／70 | 通過 | 未發現已知弱點套件 | 通過 | 13 DLL／1 EXE |
| Namespace Run 03 | 通過 | 0 warning／0 error | 71／71 | 通過 | 未發現已知弱點套件 | 通過 | 13 DLL／1 EXE |
| Plugin Run 03 | 通過 | 0 warning／0 error | 75／75 | 通過 | 未發現已知弱點套件 | 通過 | 15 DLL／1 EXE |
| 延後後升級壓力測試 | 通過 | 0 warning／0 error | 73／73 | 通過 | 未發現已知弱點套件 | 通過 | 15 DLL／1 EXE |

所有 Publish 都只有 `WorkItems.Api.exe`。Plugin 的 Contract／Provider DLL 是同一個 API Artifact 的相依檔案，不是獨立部署單位。

## Token、時間與工具呼叫

以下為 Codex CLI `turn.completed` 的中位數。`Fresh Input` 以 `input_tokens - cached_input_tokens` 計算；數字是整個 Session 的累計工具與上下文成本，不是單純產生最終 Diff 的固定價格。

| 候選 | Fresh Input Token 中位數 | Output Token 中位數 | Reasoning Token 中位數 | Command Call 中位數 | 執行秒數中位數 | Diff 總行數中位數 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 保留現有接縫 | 61,780 | 9,357 | 4,075 | 20 | 276.53 | 0 |
| Namespace 邊界 | 83,534 | 19,375 | 8,352 | 27 | 523.79 | 440 |
| Plugin Assembly | 129,347 | 28,861 | 11,580 | 28 | 807.23 | 745 |

本次結果顯示更強的物理邊界需要閱讀、修改與驗證更多結構，但不能推導成所有專案都會固定節省或增加相同比例的 Token。

## 延後決策壓力測試

壓力測試在同一個 `day-21-independence` 起點加入一個新事實：Provider 改由另一團隊維護，必須以獨立版本套件交付，而且不得引用 API、EF、HTTP 或 Host 組態。

此時才建立 Contract 與 Provider 兩個 Class Library：

- Commit：`7571118`
- Production Project：5
- Diff：+323／-133，共 456 行
- 完整測試：73／73
- Publish：15 DLL／1 EXE／1 個部署 Artifact
- Fresh Input Token：121,500
- Output Token：23,529
- Reasoning Token：8,443
- Command Call：89
- 執行時間：640.85 秒

Command Call 偏高，主要包含新架構測試範圍修正與 Windows lock file／EOL 狀態查核，不能全部視為延後拆分的固定成本。

這次單一壓力測試的 Diff 小於三份預先建立 Plugin 候選的中位數 745 行，Fresh Input Token 也略低於其中位數 129,347。結果只能證明本案例沒有觀察到「晚拆一定更貴」，不能外推成延後永遠比較便宜。

## 候選適用條件

| 情境 | 建議 |
| --- | --- |
| 同一團隊、同一版本、同一部署，只需要替換 Provider | 保留現有 Consumer Port 與 Composition Root |
| 團隊常誤用具體 Provider，想在 CI 阻止 Use Case 跨區引用 | Namespace 邊界加 Dependency Test |
| Provider 有獨立套件、版本或跨團隊契約 | Plugin／Package Assembly 邊界 |
| 需要獨立啟停、故障隔離或資源配置 | 再評估 Process 邊界 |
| 需要獨立發布、擴充、回復與值班責任 | 再評估 Deployment 邊界 |

## 相關檔案

- [實驗規約](experiment-control.md)
- [保留現有接縫 Prompt](prompts/deferred-seam.md)
- [Namespace 邊界 Prompt](prompts/namespace-boundary.md)
- [Plugin Assembly Prompt](prompts/plugin-boundary.md)
- [延後後升級壓力測試 Prompt](prompts/deferred-to-plugin-pressure.md)
- [架構決策紀錄](architecture-decision-record.md)
- `runs/*/raw.jsonl`：Codex CLI 完整事件紀錄
- `runs/*/last-message.md`：各 Session 最後回報
- `runs/*/run-metadata.json`：模型、推理強度、起訖時間、Commit 與退出碼
