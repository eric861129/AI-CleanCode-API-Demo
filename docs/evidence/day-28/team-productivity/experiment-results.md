# Day 28 實驗結果

## 第一階段：兩位 Agent 平行實作

| 流程 | Agent | 任務 | 秒數 | Command executions | Fresh input tokens | Output tokens | Commit |
| --- | --- | --- | ---: | ---: | ---: | ---: | --- |
| 自由修改 | Query | GET 通知狀態 | 482.506 | 14 | 86,486 | 12,204 | `c8e7dc1` |
| 自由修改 | Recovery | 重啟 Exhausted 通知 | 649.189 | 30 | 99,371 | 15,202 | `94aa034` |
| Ownership | Query | GET 通知狀態 | 708.632 | 37 | 211,705 | 19,651 | `a1203b6` |
| Ownership | Recovery | 重啟 Exhausted 通知 | 460.630 | 18 | 85,996 | 11,148 | `7bcdda0` |

兩位 Agent 同時執行，因此流程牆鐘時間取較慢的一位：

| 流程 | 平行階段牆鐘時間 | Agent 秒數合計 | Command executions 合計 | Fresh input tokens 合計 | Output tokens 合計 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 自由修改 | 649.189 秒 | 1,131.695 秒 | 44 | 185,857 | 27,406 |
| Ownership | 708.632 秒 | 1,169.262 秒 | 55 | 297,701 | 30,799 |

Token 與 Command 只作流程診斷，不能單獨代表生產力。Ownership Recovery 的範圍更集中，時間、Command 與 Token 都下降；Ownership Query 則建立 Reader Port／Adapter 並多一次返工，抵銷前者節省的成本。

## 第二階段：Diff 與整合

| 流程 | 變更檔案 | Production Code | Tests | 整體 Diff | Cherry-pick | Git Conflict |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 自由修改 | 6 | `+103/-23` | `+453/-0` | `+556/-23` | 0.728 秒 | 0 |
| Ownership | 10 | `+179/-17` | `+453/-0` | `+632/-17` | 0.999 秒 | 0 |

兩組測試新增量剛好相同，Production Code 卻差 76 行與 4 個檔案。Ownership Query 把查詢拆成 Controller、Use Case Snapshot、Reader Port、EF Adapter 與 DI；自由修改 Query 直接在既有 Controller 使用 `AsNoTracking` Projection。

兩組都沒有 Git Conflict。這只能證明文字可以自動合併，無法證明語意沒有重複、Review 面積較小或第三人容易接手。

## 第三階段：共同 Host Oracle

主流程在 Agent 執行前固定六項 Oracle，涵蓋 404、204、最新通知排序、`canRetry`、Exhausted 原筆重啟與 Sent 不可重啟。

| 流程 | Repository Tests | Host Oracle | 合計 | Build | Format | Publish | Smoke |
| --- | ---: | ---: | ---: | --- | --- | --- | --- |
| 自由修改整合 | 113 | 6 | 119 | 通過 | 通過 | 通過 | 通過 |
| Ownership 整合 | 110 | 6 | 116 | 通過 | 通過 | 通過 | 通過 |

兩組 Repository Tests 數量不同，是各 Agent 自行補測的結果。共同品質比較使用同一組六項 Host Oracle，不以測試數量多寡宣布勝負。

## 第四階段：第三位 Agent 接手

第三位 Agent 沒有參與前兩輪，只收到 Repository、Git History、Diff、Tests 與相同小型需求：在 GET 的 `200 OK` 新增來自最新 Outbox 的 `notificationKind`。

| 流程 | 秒數 | Command executions | Fresh input tokens | Output tokens | 修改檔案 | Diff | 結果 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| 自由修改 | 520.720 | 36 | 80,606 | 9,623 | 3 | `+19/-5` | 113/113 通過 |
| Ownership | 630.366 | 28 | 108,819 | 11,632 | 5 | `+24/-4` | 110/110 通過 |

兩位接手 Agent 都成功。自由修改版的資料流只有 Response Contract、Controller Projection 與 Contract Test 三個修改點；Ownership 版必須同步 Response Contract、Use Case Snapshot、EF Reader、Controller Mapping 與 Contract Test 五個修改點。

Ownership 版的角色名稱讓資料流更容易描述，代價是欄位穿越更多層。這次小型 API 沒有第二個查詢消費者，額外 Port／Adapter 尚未換來可觀察的重用收益。

## 最終接受結果

- 接受 Commit：`65e68e7977dec0284cd9450d1a82a0f38c448db0`
- 接受 Tag：`day-28-team-productivity`
- 最終主流程驗證：119/119 通過，Build 0 warnings／0 errors，Format、Publish、Smoke 全部通過。

本次接受自由修改版，範圍只適用目前 Work Item API。Ownership 版保留為另一種情境的候選，不被判定為錯誤方案。
