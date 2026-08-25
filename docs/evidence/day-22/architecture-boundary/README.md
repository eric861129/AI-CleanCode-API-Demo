# Day 22｜架構邊界時機實驗證據

本目錄存放 Day 22 的固定規約、完整 Prompt、十次 Codex Session 原始紀錄、九份正式候選、一次延後後升級壓力測試、主流程驗證與 ADR。

## 實驗問題

通知流程已經有 Consumer Port、Demo／Queued Provider 與 Composition Root。當 Provider 有替換壓力，但尚未出現獨立團隊、套件、版本、程序或部署需求時，應保留現有接縫、加入 Namespace 防線，還是立即建立 Plugin Assembly？

第二階段再模擬跨團隊獨立套件需求，檢查延後後升級是否造成更高遷移成本。

## 閱讀順序

1. [實驗規約](experiment-control.md)
2. [三組正式 Prompt 與壓力測試 Prompt](prompts/)
3. [完整實驗結果與主流程驗證](experiment-results.md)
4. [架構決策紀錄](architecture-decision-record.md)
5. `runs/*/run-metadata.json`：模型、推理強度、起訖時間、Commit 與 Exit Code
6. `runs/*/raw.jsonl`：Codex CLI 完整事件與工具紀錄
7. `runs/*/last-message.md`：各 Session 最後回報

## 結論摘要

- 系列版本保留既有接縫，Production Code 維持零 Diff。
- Namespace 候選適合需要在 CI 阻止 Use Case 引用具體 Provider 的情境。
- Plugin 候選適合已有跨團隊穩定契約、獨立套件或版本需求的情境。
- 壓力測試等到獨立套件需求出現後才升級 Plugin，仍以可控 Diff 完成，沒有觀察到「延後必然更貴」。
- 所有結果都維持單一 `WorkItems.Api.exe` 與單一部署 Artifact；Class Library 不等於獨立部署。

系列接受 Tag：`day-22-architecture-boundary`。該 Tag 與 `day-21-independence` 指向同一個 Code Commit `7f7b245d8493472eb6a2df833a385ed1ddda8625`，空 Diff 是本次架構決策的結果。
