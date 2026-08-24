# 主流程獨立驗證

## 正式執行規約

- Model：`gpt-5.6-sol`
- Reasoning effort：`high`
- 起始 Commit：`be987152555b651532e4ba68ba1029aa777fb40e`
- Codex CLI：`codex-cli 0.145.0`
- 正式 Session Exit Code：`0`
- 執行時間：1,428.255 秒

上述欄位取自同目錄的 `run-metadata.json`，並由主流程重新讀回確認。

## Agent Gate 與主流程處理

正式 Agent 完成實作後，56/56 測試、10 輪聚焦測試、Format、Diff Check 與弱點檢查皆通過，但既有 Smoke 仍要求第二次執行再次通知，因此主動回報受阻。

主流程確認這不是 Production Code 回歸，而是 Day 18 留下的已知重複通知基準。Day 19 的需求就是修正這項行為，所以將 `scripts/test-series-baseline-api.ps1` 的第二次通知期待由 2 改為 0，並把輸出欄位改為 `duplicateNotificationPrevented`。沒有為了讓 Gate 變綠而把程式改回重複通知。

## 主流程驗證結果

| Gate | 結果 |
| --- | --- |
| `dotnet restore --locked-mode` | 通過 |
| Release Build | 0 Warning、0 Error |
| 完整 Tests | 57/57 通過 |
| 四項主要聚焦測試重跑 10 輪 | 40/40 通過 |
| 非冪等 Provider 對照測試 | 1/1 通過；lost ACK 後外部效果為 2 |
| `dotnet format --verify-no-changes` | 通過 |
| `git diff --check` | 通過 |
| Transitive vulnerability audit | 未發現已知弱點套件 |
| API Smoke | 第一次轉換 2、通知 2；第二次轉換 0、通知 0，通過 |

Smoke 最後輸出：

```json
{
  "firstProcessedCount": 2,
  "firstNotificationAttempts": 2,
  "secondProcessedCount": 0,
  "secondNotificationAttempts": 0,
  "duplicateNotificationPrevented": true
}
```

## 審查重點

- HTTP Route、Request／Response DTO 與 JSON Schema 未修改。
- Provider 呼叫發生在原子 Claim 完成之後，沒有把外部網路等待包進資料庫交易。
- 雙 Scope 測試使用同步閘門，不以延遲時間碰運氣。
- Work Item 更新失敗測試在 Outbox `INSERT` 完成後、Work Item `UPDATE` 前注入錯誤，確認整個 `SaveChangesAsync` 回滾。
- 取消訊號未被吞掉，Pending 訊息必須等 Lease 過期才能重試。
- lost ACK 測試明確分開 Gateway Attempt 與模擬外部效果。

## 限制

- lost ACK 的測試在 Dispatcher 與 Idempotency Key 已實作後才加入，因此第一次執行即通過，沒有獨立的先行 RED。
- Demo Gateway 接受 Idempotency Key，但真正的去重能力仍取決於外部 Provider；非冪等 Provider 可能產生重複效果。
- SQLite 單機測試不能證明其他資料庫或多節點部署具有相同時序。
- 專案使用 `EnsureCreatedAsync`，無法替既有舊資料庫自動升級新 Schema。
