# Day 29 Repository 基準摘要

## 固定座標

- Tag：`day-28-team-productivity`
- Commit：`65e68e7977dec0284cd9450d1a82a0f38c448db0`
- 技術：.NET 10、ASP.NET Core Controller API、EF Core 10、SQLite、xUnit v3
- Baseline Build：Release Build 成功，0 Warning、0 Error
- Baseline Tests：113 項全部通過，0 Failed、0 Skipped

## 與需求直接相關的既有結構

- `WorkItem` 目前以可為空字串 `Assignee` 表示負責人，沒有 User／Account Entity。
- `NotificationOutbox` 保存通知類型、Idempotency Key、狀態、下次嘗試時間、Lease 與嘗試次數。
- `EfCoreNotificationOutboxDispatcher` 先 Claim Lease，再依通知類型選路由並呼叫通知 Sender。
- `NotificationRetryOptions` 目前是 Repository-wide 的 `EnableExhaustion` 與 `MaximumAttempts`，沒有負責人層級設定。
- `WorkItemsController` 已有建立、指派、完成、逾期處理、通知狀態與人工重試端點。
- Composition Root 目前可以選擇一個通知 Provider，需求中的主要／備援 Provider 還不是既有能力。
- 既有測試已涵蓋 Contract、Outbox Retry、Lost ACK、Lease 競爭、Cancellation、Provider 失敗與架構邊界。

## 最近相近增量的修改面積

這些資料只提供「可能碰到多少結構」的參考，不能換算成工時或 Velocity。

| 接受版本區間 | 修改檔案 | Production 增／刪 | Test 增／刪 |
| --- | ---: | ---: | ---: |
| 整潔邊界 → Dependency Rule | 9 | 26／6 | 128／29 |
| Dependency Rule → 傷害審查 | 6 | 153／0 | 181／0 |
| 傷害審查 → 小週期接受版本 | 9 | 90／9 | 253／17 |
| 小週期接受版本 → 團隊生產力接受版本 | 6 | 106／23 | 464／0 |

## 最近 Agent 執行樣本

這些秒數是 Codex Session 從開始到結束的工具執行時間，不包含需求確認、人工 Review、等待、返工、部署與 UAT，因此不能視為交付工期。

- 小週期大批次 Run：422.911 秒。
- 小週期 Checkpoint Run：922.326 秒。
- 團隊生產力六個功能／接手 Run：460.630～708.632 秒。

## 目前無法由 Repository 證實的項目

- Assignee 的穩定識別與授權模型。
- 使用者時區來源與合法格式。
- Quiet Hours 的完整領域規則。
- 多 Provider Fallback 與冪等契約。
- Policy Backfill、部署、回復與 Audit 要求。
- 團隊歷史 Velocity、實際人工 Review 時間與跨團隊等待時間。
