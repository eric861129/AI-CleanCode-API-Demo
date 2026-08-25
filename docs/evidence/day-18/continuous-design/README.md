# Day 18｜持續設計

本目錄保存 Day 18「一次生成終點」與「逐步持續設計」比較所需的 Prompt、Runner、正式 Session、主流程驗證與彙整結果。

## 快速閱讀

- [`experiment-control.md`](./experiment-control.md)：固定起點、變因、Oracle 與停止條件。
- [`experiment-results.md`](./experiment-results.md)：Big-bang 三次 Run、Day 15～17 Commit 序列與共同 Worker 壓力結果。
- [`experiment-results.csv`](./experiment-results.csv)：可供重新分析的數值資料。
- [`prompts/big-bang-final-architecture.md`](./prompts/big-bang-final-architecture.md)：一次取得三項後續需求的完整 Prompt。
- [`prompts/add-background-worker-pressure.md`](./prompts/add-background-worker-pressure.md)：兩個代表終點共同收到的完整 Worker Prompt。

## 可重現錨點

| 用途 | Tag | Commit |
| --- | --- | --- |
| 共同起點 | `day-14-simple-design` | `fb22f445f383c7977dfac71f35cc028b0ca53e00` |
| Big-bang 代表終點 | `day-18-formal-big-bang-run-02` | `15aff9d4170dd09aa7f7e88a6ca4380b29f7132f` |
| 持續設計終點 | `day-17-component-principles` | `76de5b546bd07179676423cb7e336ba20add2f95` |
| Big-bang 加入 Worker | `day-18-formal-big-bang-worker-pressure` | `c97f168dbb81e4e75504611325b2882bb39e3a1b` |
| 持續設計加入 Worker | `day-18-formal-continuous-worker-pressure` | `be987152555b651532e4ba68ba1029aa777fb40e` |
| 系列接續版本 | `day-18-continuous-design` | `be987152555b651532e4ba68ba1029aa777fb40e` |

`runs/preflight-*-sandbox-failure-*` 是正式 Runner 成形前的執行紀錄，不納入文章比較。正式結論只引用具有完整 Runtime Metadata、Commit／Tag 與主流程驗證的 Run。
