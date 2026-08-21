**結果（必要）：已完成。** High 且逾期至少 24 小時會改走升級通知；其餘維持一般逾期通知。已建立 commit `32c6da6f7ef2f9fb6ffe45cbb8abccad450d6e42`，未 Push，Worktree 乾淨。

**目標成果（必要）：** 已涵蓋 24 小時等號邊界、High 未滿 24 小時、Normal 超過 24 小時、Overdue 重跑、混合成功／失敗統計、通知早於儲存、Exception 與 Cancellation。

主要呼叫流程：

`ProcessOverdue` → 固定一次目前時間與 24 小時門檻 → DB 端篩選候選 → `RequiresEscalationNotification` → 兩種 Gateway 入口之一 → 全部通知完成後 `SaveChangesAsync` → 原有 Response。

**範圍邊界（必要）：** 修改 4 個既有檔案：

- [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-baseline-escalation-pressure-run-01/src/WorkItems.Api/Notifications/NotificationGateway.cs:25)：修改 `INotificationGateway`、`DemoNotificationGateway`
- [WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-baseline-escalation-pressure-run-01/src/WorkItems.Api/WorkItemsController.cs:149)：修改 `WorkItemsController`
- [WorkItemsApiFactory.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-baseline-escalation-pressure-run-01/tests/WorkItems.Api.Tests/WorkItemsApiFactory.cs:33)：修改 `WorkItemsApiFactory`、`RecordingNotificationGateway`
- [ProcessOverdueBehaviorTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-11-baseline-escalation-pressure-run-01/tests/WorkItems.Api.Tests/ProcessOverdueBehaviorTests.cs:62)：修改 `ProcessOverdueBehaviorTests`，新增 7 個測試

新增 Class／Interface／Service／Mapper／Result：全部為 0。沒有套件、Schema、Migration、Endpoint 或 Response 欄位變更。

**完成條件（必要）：** 全數成立。Route、Status Code、JSON 欄位、失敗 ID 順序、`bool` 統計、失敗仍儲存 Overdue、例外不儲存、通知先於儲存、DB 端候選篩選與既有其他 HTTP Contract 均保留。

判斷未重複：升級條件只存在於 `RequiresEscalationNotification`；Demo Gateway 的兩個入口共用原有結果判斷。

**驗證證據（必要）：**

- 起始 Commit：`6693431f2bc917b4cdeeacaade4b94d3be8a03e0`
- Codex CLI：`0.145.0`
- TDD Red：缺少兩種通知紀錄屬性，編譯如預期失敗
- Targeted Green：1/1；逾期測試類別：13/13
- 第一次 Build＝最終 Build：成功，0 warnings、0 errors
- 第一次完整 Test＝最終 Test：19/19 通過
- Restore、Format、`git diff --check`：全部成功
- 人工修補：第一次正式 Build/Test 後沒有程式碼修補；僅將不相容的舊 `--filter` 測試參數改成 Microsoft.Testing.Platform 的 `--filter-method`

**終點層級（必要）：** 已到達本機程式碼、完整指定 Gate 與單一 Git commit；commit 訊息為 `feat(day-11): route aged high-priority items to escalation`。Branch 沒有 upstream，未 Push、未部署。

**剩餘風險（必要）：** 沒有已知阻礙。保留成本是每個 `INotificationGateway` 實作者往後都必須實作兩個入口；測試 Gateway 需維護一般、升級及共同嘗試紀錄。這是需求本身帶來的最小成本。

**停止理由（必要）：** 工作單的行為 Gate、驗證與 commit 均完成，繼續修改會超出 Day 11 實驗範圍。實際使用 Skills：`workflow-skill-router`、`csharp-developer`、`tdd`、`finish-project-work`、`commit-work`。

