結果（必要）：已完成 `PUT /api/work-items/{id:guid}/due-at`，並建立 commit `7990c69`。

目標成果（必要）：可重新排定 Open／Overdue 工作項目的到期時間；Completed、無效時間及不存在項目依契約拒絕。

範圍邊界（必要）：僅修改 3 個 Production 檔案及新增 1 個測試檔案。未修改通知、Outbox、Schema、Migration、套件、Project、Fixture 或架構層。

完成條件（必要）：所有成功、邊界、拒絕與副作用條件均成立。

驗證證據（必要）：Restore、Release Build、119 項完整測試、Format 與 Smoke 全部通過。

終點層級（必要）：Production Code、Tests 與本機 Git Commit 已完成；未推送或部署，本次未要求。

剩餘風險（必要）：沒有已知阻礙。未定義同時競爭更新時的新增 HTTP 回應契約，沿用既有 EF Core 樂觀並行機制。

停止理由（必要）：完成閘門全部通過，且已達到使用者要求的 commit 終點。

## Applicable References

使用的 Skills：

- `clean-code-ai-collaboration`：Full Path，判斷公開契約、時間邊界、狀態及副作用。
- `finish-project-work`：建立完成契約並執行完整收尾閘門。
- `commit-work`：精確 staging、cached diff 審查及 Conventional Commit。

參考了 repository context、testing/change safety、design/dependency boundaries、code readability 與 review output contract。

## Repository Facts Used

- `F1`：Repository 要求 DTO 契約穩定、UTC 毫秒持久化、樂觀並行與通知／Outbox 邊界。
- `F2`：既有 HTTP 操作集中於 [WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-03/src/WorkItems.Api/WorkItemsController.cs:127)。
- `F3`：狀態轉換與 token 更新由 [WorkItem.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-03/src/WorkItems.Api/Models/WorkItem.cs:72) 封裝。
- `F4`：新增單欄位 request DTO 於 [WorkItemContracts.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-03/src/WorkItems.Api/Contracts/WorkItemContracts.cs:21)。

## Assumptions

- `A1`：找到 Completed 項目後，409 優先於到期時間驗證；這符合「Completed 不得重新排定」的強制條件。整合測試已驗證資料不變。

## Unknowns

- `U1`：None — Sources checked: User Prompt、AGENTS.md、Production Code、既有 Tests。

## Options Considered

- `O1`：既有 Controller 負責 HTTP 驗證，Entity 負責狀態與 token 轉換。已採用。
- `O2`：Controller 直接修改所有欄位。因會分散 Entity 不變量而拒絕。
- `O3`：新增 Use Case／架構層。因目前只有單一端點且需求明確禁止新增架構層而拒絕。

## Selected Option and Reason

採用 `O1`：依 `F1-F4` 保留既有邊界，在 `A1` 的拒絕順序下完成需求；`U1` 沒有關鍵未知，並已由 `E1-E8` 驗證。

## When Other Options Fit Better

若未來有多種傳輸入口或共用排程政策，再抽出獨立 Use Case／結果型別會較合適。

## Behavior That Must Not Change

既有 Response JSON 欄位、逾期處理、通知傳送、Outbox、重試、Lease、Idempotency Key 與 Service Level 行為。

## Expected Diff Boundary

既有 Controller、Request DTO、WorkItem Entity，以及相關 API 整合測試。

## Actual Diff Boundary and Deviations

符合預期，共 4 個檔案，無偏差。測試位於 [RescheduleWorkItemDueAtContractTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-32-context-and-skill-run-03/tests/WorkItems.Api.Tests/RescheduleWorkItemDueAtContractTests.cs:16)。

## Validation Plan

先執行端點測試 Red／Green，再依 Repository 指令執行 Restore、Build、完整 Tests、Format 與 Smoke。

## Evidence Produced

- `E1`：Red：6 個案例中 5 個失敗、1 個 404 通過，exit code 2。
- `E2`：Green：新增 6 個案例全部通過，exit code 0。
- `E3`：locked restore 通過。
- `E4`：Release build 通過，0 warnings、0 errors。
- `E5`：完整測試 119/119 通過。
- `E6`：`dotnet format --verify-no-changes` 通過。
- `E7`：Smoke 通過；第二次逾期處理為 0，未重複通知。
- `E8`：`git diff --cached`、Fixture 排除與敏感資訊檢查通過。

Commit：

```text
7990c69 feat(work-items): add due date rescheduling API
```

## Stop or Escalation Conditions

未發生需求／測試矛盾，也不需要修改通知、Outbox、Schema、套件或 Project。

## Human Decisions Required

無。Repository 目前是 detached HEAD；後續若需推送或合併，才需決定要將 `7990c69` 接到哪個分支。