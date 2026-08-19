# AI Clean Code 公開 Evidence

這個目錄保存系列文章使用的公開 Evidence：完整 Prompt、起始 Commit、候選 Commit、Annotated Tag、Diff、驗證結果與人工決策。

## 公開範圍

- 公開可重查的 Markdown 紀錄、程式碼座標與 GitHub Compare。
- Day 8 匿名交接實驗公開完整 Prompt、控制條件、九次最終回覆與各次 Diff。
- 原始 Codex JSONL 沒有上傳。它包含本機使用者路徑、Runtime 路徑與內部 Runner 診斷，無助於讀者重跑實驗，也不適合放進 Public Repository。
- SaaS 模型具有非決定性。這些座標支援 Review 與重新執行，不保證再次產生逐字相同的輸出。

## Day 2～Day 10

| Day | 公開 Evidence | 可直接查看的 Diff |
|---|---|---|
| Day 2 | [Sol／high 模糊清理候選](./day-02/sol-high-candidate-run-01.md) | [系列行為基準 → Day 2 候選](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/series-behavior-baseline-v1...day-02-sol-high-candidate-run-01) |
| Day 3 | [CLEAN AI 協作契約](./day-03/clean-contract.md) | 文件型 Evidence，Production Code 零 Diff |
| Day 4 | [基本原則雙候選比較](./day-04/first-principles-comparison.md) | [廣泛整理](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/series-behavior-baseline-v1...day-04-sol-high-broad-run-01)／[局部整理](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/series-behavior-baseline-v1...day-04-sol-high-localized-run-01) |
| Day 5 | [命名策略比較](./day-05/naming-comparison.md) | [Naming Policy → 政策驅動候選](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-05-naming-policy-v1...day-05-sol-high-policy-driven-run-01) |
| Day 6 | [註解與格式實驗](./day-06/comments-formatting.md) | [Day 5 接受版本 → Comment Policy](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-05-sol-high-policy-driven-run-01...day-06-comments-formatting) |
| Day 7 | [函式層次與 Stepdown](./day-07/function-levels.md) | [單一 Action](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-06-comments-formatting...day-07-sol-high-single-action-run-01)／[過度拆分](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-06-comments-formatting...day-07-sol-high-over-split-run-01)／[Stepdown](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-06-comments-formatting...day-07-function-levels) |
| Day 8 | [函式啟發式原則](./day-08/function-heuristics.md)／[匿名交接實驗](./day-08/handoff-maintenance/experiment-control.md) | [CQS](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-08-function-heuristics-baseline...day-08-sol-high-cqs-run-01)／[參數與 DRY](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-08-function-heuristics-baseline...day-08-sol-high-parameter-dry-run-02)／[失敗與副作用](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-08-function-heuristics-baseline...day-08-sol-high-side-effect-run-01) |
| Day 9 | [一次重寫與分段 Commit](./day-09/cleaning-cycle/experiment-control.md) | [一次重寫](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-09-cleaning-cycle-baseline...day-09-one-shot-agent-output-run-02)／[分段清理](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-09-cleaning-cycle-baseline...day-09-cleaning-cycle) |
| Day 10 | [物件與資料結構三候選](./day-10/objects-data-structures/experiment-control.md) | [模糊物件導向](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-10-objects-data-structures-baseline...day-10-vague-oo-run-01)／[完整分離](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-10-objects-data-structures-baseline...day-10-full-separation-run-01)／[角色邊界](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-10-objects-data-structures-baseline...day-10-objects-data-structures) |

## 本機重查

Clone `series-v2` 並取得 Tags 後，可以直接執行：

```powershell
git show --stat series-behavior-baseline-v1
git diff series-behavior-baseline-v1..day-02-sol-high-candidate-run-01
git diff day-08-function-heuristics-baseline..day-08-function-heuristics
```
