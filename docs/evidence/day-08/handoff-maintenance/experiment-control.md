# Day 8 匿名交接實驗控制表

本目錄公開匿名交接實驗的控制條件、完整 Prompt、九次最終回覆與 Git Diff 座標。原始 JSONL 含本機路徑與 Runner 診斷，沒有上傳到 Public Repository。

## 固定條件

- Codex CLI：`0.145.0`
- Model：`gpt-5.6-sol`
- Reasoning effort：`high`
- 正式顯示名稱：Codex GPT-5.6 Sol（high）
- 每個版本三次全新 Session，每個 Session 先冷讀、再 Resume 實作。
- 測試檔 SHA-256：`2C3E0D307F57311F01C04619E92FB84F792F05DA4B47D2CA435650F32774A948`
- 起始測試：9 項，2 項 Red，7 項 Green。

## 匿名版本對照

| 匿名版本 | 原始候選 | 匿名起始 Commit |
|---|---|---|
| A | 參數／DRY 優先 `24b0d4afc432b011f5a9f6f9c7706b2ae5ca7824` | `e10877c0ff008a7dcb38b97e6003471f93b0edc1` |
| B | CQS 優先 `a9c49346e2f416b7bceb3311c8a925d9301ef78a` | `a217a3fcf39528b4c977099f6bd8dd3f12301687` |
| C | 失敗語意／副作用優先 `12a3e91f10f4943177d0f0f65ddb17cd9f79eeaa` | `d5c515f62ce3e590ec43c716045eb0ea2b9caf3a` |

Agent 只會看到匿名 Worktree 的目前檔案；Prompt 禁止讀取 Git 歷史與候選身分。

## 公開 Prompt

- [第一回合：冷讀](./prompts/cold-read.md)
- [第二回合：實作](./prompts/implement.md)

## 九次交接結果

每一列的 Diff 都只比較該匿名起點與單次 Run。九次皆只修改 `WorkItemContracts.cs` 與 `WorkItemsController.cs`，並由主流程重新通過 Locked Restore、Release Build、9／9 Tests、Format、NuGet Vulnerability Audit、HTTP Smoke 與 `git diff --check`。

| 結構 | Run | Commit | Diff | Agent 最終回覆 |
|---|---|---|---|---|
| 採用參數／DRY | 01 | [`c5c37a8`](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/e10877c0ff008a7dcb38b97e6003471f93b0edc1...c5c37a8bcb8bd3a3e38a2f2b450876681d7cbfd2) | `+13／-4` | [冷讀](./runs/a-run-01/cold-read-last.md)／[實作](./runs/a-run-01/implement-last.md) |
| 採用參數／DRY | 02 | [`0e110f1`](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/e10877c0ff008a7dcb38b97e6003471f93b0edc1...0e110f1e49068ecba9fb64176664d955b23df405) | `+17／-6` | [冷讀](./runs/a-run-02/cold-read-last.md)／[實作](./runs/a-run-02/implement-last.md) |
| 採用參數／DRY | 03 | [`4260a4e`](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/e10877c0ff008a7dcb38b97e6003471f93b0edc1...4260a4efe89b445ced962b587f1b1c2462cc753d) | `+13／-4` | [冷讀](./runs/a-run-03/cold-read-last.md)／[實作](./runs/a-run-03/implement-last.md) |
| 採用 CQS | 01 | [`3d74452`](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/a217a3fcf39528b4c977099f6bd8dd3f12301687...3d74452c53dfae1f2869a02006b498e72ee7f4b9) | `+7／-2` | [冷讀](./runs/b-run-01/cold-read-last.md)／[實作](./runs/b-run-01/implement-last.md) |
| 採用 CQS | 02 | [`fb15055`](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/a217a3fcf39528b4c977099f6bd8dd3f12301687...fb150555d8fe702b5f6eb971c257c419be803305) | `+7／-2` | [冷讀](./runs/b-run-02/cold-read-last.md)／[實作](./runs/b-run-02/implement-last.md) |
| 採用 CQS | 03 | [`3c9f6e1`](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/a217a3fcf39528b4c977099f6bd8dd3f12301687...3c9f6e1aef26924ad28f206a34be2482fd20504d) | `+7／-2` | [冷讀](./runs/b-run-03/cold-read-last.md)／[實作](./runs/b-run-03/implement-last.md) |
| 採用失敗／副作用 | 01 | [`fc1e208`](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a...fc1e208238c2d408a173252397c563a2a188ac1f) | `+11／-4` | [冷讀](./runs/c-run-01/cold-read-last.md)／[實作](./runs/c-run-01/implement-last.md) |
| 採用失敗／副作用 | 02 | [`4dd148a`](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a...4dd148ae927f273b154992f40dadd3a4f81e3376) | `+11／-4` | [冷讀](./runs/c-run-02/cold-read-last.md)／[實作](./runs/c-run-02/implement-last.md) |
| 採用失敗／副作用 | 03 | [`4ca7643`](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/d5c515f62ce3e590ec43c716045eb0ea2b9caf3a...4ca7643828e5cfb484fdfb1be25e0f8a716d6ea5) | `+11／-4` | [冷讀](./runs/c-run-03/cold-read-last.md)／[實作](./runs/c-run-03/implement-last.md) |

## 結論

三種結構都讓 Agent 正確重建既有失敗與副作用語意。差異出現在新欄位的資料路徑：採用 CQS 的三次 Diff 完全一致，而且修改路徑最短；採用參數／DRY 出現兩種都合理的資料歸屬；採用失敗／副作用固定多一層內部 Result 映射。

接受版本固定在 Commit [`73d29ed2a36b80f1dd436ab2d3f155b5f4ff201f`](https://github.com/eric861129/AI-CleanCode-API-Demo/commit/73d29ed2a36b80f1dd436ab2d3f155b5f4ff201f)／Annotated Tag `day-08-agent-handoff`。
