## 重構前方法／狀態／依賴／變更理由矩陣

| 方法／資料 | 讀寫狀態 | 主要依賴 | 變更理由 |
|---|---|---|---|
| `Create` | 建立 `WorkItem`、寫入資料庫 | DB、TimeProvider、Request/Response DTO | 建立契約、驗證與時間語意 |
| `Assign` | 修改 `Assignee`、儲存 | DB、EF Core、DTO mapping | 指派契約與驗證 |
| `Complete` | 修改 `Status`、儲存 | DB、EF Core、DTO mapping | 完成狀態轉換契約 |
| `ProcessOverdue` | 協調整批狀態變更與儲存 | DB、TimeProvider、Notification Gateway | 逾期批次流程 |
| `FindDueIncompleteWorkItemsAsync` | 唯讀查詢 | DB、TimeProvider、EF Provider | 到期未完成項目選取規則 |
| `ProcessDueIncompleteWorkItemsAsync` | 累積處理結果與通知順序 | 單筆處理、`ProcessOverdueResponse` | 批次摘要與順序語意 |
| `ProcessDueIncompleteWorkItemAsync` | `MarkOverdue`、通知嘗試 | `WorkItem`、Notification Gateway | 單筆逾期狀態與通知副作用 |
| `DueIncompleteWorkItemProcessingResult` | 保存單筆結果 | 無外部依賴 | 支援批次摘要 |
| `ToResponse` | 不改狀態 | `WorkItemResponse` | 共用 HTTP response mapping |

## 結果

已完成。逾期方法群共享 DB、時間、通知依賴，並具有可獨立測試的「逾期批次規則」變更理由，因此抽出 [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-sol-high-cohesion-driven-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:12)。

`Create`、`Assign`、`Complete` 則共同維持 Controller 的 HTTP、單筆持久化與 response mapping 語境，繼續拆分只會增加跳轉和重複依賴，因此保留在 [WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-sol-high-cohesion-driven-run-01/src/WorkItems.Api/WorkItemsController.cs:14)。

## 目標成果

- 新增一個 concrete scoped class/service：`OverdueWorkItemProcessor`。
- 唯一公開入口為 `ProcessAsync`，隱藏查詢、狀態轉換、通知、摘要與儲存。
- Controller 的逾期入口只增加一次必要跳轉：[ProcessOverdue](D:/MySelf/AI-CleanCode/.worktrees/day-11-sol-high-cohesion-driven-run-01/src/WorkItems.Api/WorkItemsController.cs:148) → [ProcessAsync](D:/MySelf/AI-CleanCode/.worktrees/day-11-sol-high-cohesion-driven-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:22)。
- 新增 Interface：0；Mapper：0；Result：0。原有 private processing record 隨流程搬移，繼續使用既有 `ProcessOverdueResponse`。
- 既有 `INotificationGateway` 保留，因 Demo 與測試 Gateway 已構成真實替換 seam。

## 範圍邊界

修改檔案：

- [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-sol-high-cohesion-driven-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:12)
- [WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-sol-high-cohesion-driven-run-01/src/WorkItems.Api/WorkItemsController.cs:14)
- [Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-sol-high-cohesion-driven-run-01/src/WorkItems.Api/Program.cs:22)
- [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-sol-high-cohesion-driven-run-01/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:15)

Production Class 的變更理由：

- `WorkItemsController`：HTTP 契約、驗證、單筆建立／指派／完成，以及逾期入口轉接。
- `OverdueWorkItemProcessor`：到期選取、逾期狀態、通知順序、摘要與持久化。
- `WorkItem`：自身狀態轉換；未修改。
- `WorkItemsDbContext`：SQLite mapping；未修改。
- Contracts：公開 JSON 資料表示；未修改。
- Notification classes：通知設定與 Provider；未修改。
- `Program`：僅增加 Processor 的組合根註冊。

未新增功能、Schema、Migration、套件、Repository、Outbox 或第二種通知／逾期政策。

## 完成條件

全部成立：

- Route、Method、Status Code、JSON、驗證訊息未改。
- EF 查詢仍是 `Where(...).ToListAsync(...)`，由 Provider 翻譯。
- 已 `Overdue` 項目仍再次通知，但不重複計入 `ProcessedCount`。
- 通知失敗仍儲存；未知例外與 Cancellation 不儲存新狀態。
- 通知仍早於唯一的 `SaveChangesAsync`。
- 失敗 ID 仍依通知嘗試順序產生。

## 驗證證據

- Baseline：12/12 tests passed。
- Red：新增 seam 測試先以 CS0246 失敗。
- Green：13/13 tests passed。
- Restore：通過。
- Release Build：0 warning、0 error。
- Format verify：通過。
- `git diff --check`：通過。
- Vulnerability scan：未發現易受攻擊套件。
- Smoke：首次 `ProcessedCount=2`、重跑 `ProcessedCount=0`，兩次通知數均為 2。

## 終點層級

已建立單一本地 Commit，未 Push：

`fc06aa4f02840c0afb5008043b5f219787db8fb9`  
`refactor(day-11): isolate overdue processing`

Worktree 乾淨。起始 Commit 與 annotated Tag 均確認指向 `6693431f2bc917b4cdeeacaade4b94d3be8a03e0`。

## 剩餘風險

Controller 與 Processor 都宣告 `WorkItemsDbContext`、`TimeProvider` 依賴，但 DI 提供的是相同 scoped DB instance 與同一時間來源，不是重複資料或第二 Provider。消除此宣告重複需要再新增 Layer，收益不足。

## 停止理由

獨立的逾期變更理由已隔離；其餘方法沒有第二個足以抵銷跳轉、測試與 DI 成本的共同變更理由，因此停止繼續拆分。

實際使用的 Skills：`workflow-skill-router`、`csharp-developer`、`tdd`、`codebase-design`、`finish-project-work`、`commit-work`。Router personal profile 曾誤判為 incident response，該未驗證路由未啟用。

過往記憶只用作系列證據格式與小型案例範圍背景；本次結論皆以目前 Repository、code graph、Diff 與實際驗證重新確認。



