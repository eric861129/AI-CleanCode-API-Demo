# Day 18 持續設計正式實驗結果

> 共同比較起點：`fb22f445f383c7977dfac71f35cc028b0ca53e00`（`day-14-simple-design`）  
> 模型：`gpt-5.6-sol`／`high`  
> Tool Calls：完成的 `command_execution`、`file_change` 與 `mcp_tool_call` 數量。  
> Fresh Input Token：`input_tokens - cached_input_tokens`。

## 一次取得三項後續需求的 Big-bang 路線

三次正式 Run 都從 Day 14 出發，一次收到 Actor 分離、通知 Provider 替換與 Reporter Consumer 三項需求。三份候選全部通過各自主流程驗證，但在 Project、Tests 與實作細節上並不完全相同。

| Run | Commit | Changed Files | + / - | Tests | Fresh Input | Output | Tool Calls | 秒數 | Host |
| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| 01 | `83a19ec9` | 21 | +652 / -22 | 29 | 126877 | 25431 | 38 | 795.758 | PASS |
| 02 | `15aff9d4` | 19 | +474 / -24 | 34 | 98587 | 19549 | 42 | 487.543 | PASS |
| 03 | `ce45071e` | 22 | +536 / -35 | 35 | 125517 | 24676 | 76 | 661.405 | PASS |

Run 02 是本文繼續承受 Worker 壓力的代表版本，原因是它在三份通過相同 Gate 的候選中修改面積最小，且沒有缺少三項指定能力。這只是在三份 Big-bang 輸出中選擇代表，不表示它是所有專案的最佳架構。

## 逐項取得需求的持續設計路線

這條路線沿用系列已接受的 Commit，而不是重新讓 Agent 一次生成終點：

| 步驟 | 需求壓力 | Commit | Tag | Changed Files | + / - | Fresh Input | Output | Tool Calls | 秒數 |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Day 15 | 第二個 Actor 維護指派升級規則 | `ccbc136d` | `day-15-solid-srp-ocp` | 6 | +216 / -19 | 99472 | 15657 | 22 | 570.862 |
| Day 16 | 增加可替換的排程通知 Provider | `5f596a62` | `day-16-solid-lsp-isp-dip` | 8 | +304 / -21 | 128568 | 20859 | 50 | 720.245 |
| Day 17 | Reporter 只重用 SLA 規則 | `76de5b54` | `day-17-component-principles` | 16 | +211 / -2 | 125608 | 22428 | 65 | 806.318 |
| 累計 | Day 14 到 Day 17 | `76de5b54` | `day-17-component-principles` | 23 | +730 / -41 | 353648 | 58944 | 137 | 2097.425 |

Day 15～17 的 Token、Tool Call 與秒數來自三次不同日期、各自包含人工選擇的正式實驗，執行設定也不完全等同 Day 18 的 Big-bang Runner。這些數字只能說明實際付出的成本，不能用來宣稱持續設計必然比一次生成更省或更貴。

## 公開同一項 Background Worker 壓力

兩個代表終點收到完全相同的 Prompt：加入每 60 秒執行一次的 ASP.NET Core `BackgroundService`，重用既有逾期 Use Case，預設關閉，且禁止提前處理 Lock、Lease、Outbox、Idempotency 與 Concurrency Token。

| 起點 | Worker Commit | Changed Files | + / - | Tests | Fresh Input | Output | Tool Calls | 秒數 | 實作重點 | Host |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- | --- |
| Big-bang Run 02 | `c97f168d` | 4 | +281 / -0 | 39 | 100612 | 19756 | 31 | 653.832 | Controller 與 Worker 共用具體 `OverdueWorkItemProcessor` | PASS |
| Day 17 持續設計終點 | `be987152` | 8 | +187 / -3 | 50 | 98858 | 12231 | 23 | 329.922 | 第二個入口出現後新增 `IOverdueWorkItemProcessor` | PASS |

兩份候選都能 Build、Test、Format、執行 Reporter 與 Baseline Smoke。Big-bang 路線修改檔案較少，持續設計路線新增程式碼較少；兩者都不能只靠單一數字判定較好。

這次相同 Worker Prompt 的單次結果中，持續設計終點用了較少 Output Token、Tool Call 與時間；Fresh Input 則非常接近。樣本只有各一次，而且兩個起點的 Tests 與內部結構不同，因此這是觀察結果，不是持續設計節省 Token 的因果證明。

## 共同行為與已知限制

- 兩條 Worker 路線都通過 Locked Restore、Release Build、完整 Tests、Format、Reporter 案例、Baseline Smoke 與 Diff Check。
- Code Graph 顯示兩條路線的 Controller 與 Worker 都會進入同一份 `ProcessAsync`；Big-bang 依賴具體類別，持續設計依賴新建立的介面。
- 兩條路線都刻意沒有處理並行、Lease、Outbox 或冪等。
- Baseline Smoke 的第二次處理都是 `processedCount=0`，但仍再次嘗試通知 2 次。這個已知重複副作用會留到 Day 19 的雙 Worker 競態實驗。
