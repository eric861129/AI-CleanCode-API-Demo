結果（已完成）：已交付人工重送逾期通知候選，未 Commit、未建立 Tag。

- 修改 [WorkItemsController.cs](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.Api/WorkItemsController.cs:173)：新增指定 POST Route，支援 404、409 Problem Details 與 202。
- 新增 [RetryOverdueNotificationContractTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/tests/WorkItems.Api.Tests/RetryOverdueNotificationContractTests.cs:13)：從 HTTP API 驗證三條行為及通知次數。

目標成果：客服可對 `Overdue` 工作項目人工觸發一次一般逾期通知。

範圍邊界：未修改既有 Route、JSON、Schema、Worker、Outbox、Provider、套件或其他 Controller Action。

完成條件：

- 不存在：`404 Not Found`，不嘗試通知。
- 非 `Overdue`：`409 Conflict` 與繁體中文 Problem Details，不嘗試通知。
- `Overdue`：恰好呼叫一次一般逾期通知，回傳 `202 Accepted`；不呼叫升級通知。

驗證證據：

- Restore：成功。
- Release Build：成功，0 警告、0 錯誤。
- Test：91/91 通過，0 失敗、0 略過。
- Format：通過。
- NuGet 漏洞檢查：未發現已知弱點。
- 系列基準 Smoke：通過。
- 起始／目前 HEAD：`bb157ed784732ad38a842a7c37b2faf870408a8b`。

終點層級：程式碼候選與本機驗證完成；未 Commit、Tag、合併或部署。

`202 Accepted` 的實際意義：API 已確認項目為 `Overdue`，並已等待一次 `SendOverdueAsync` 呼叫完成。它不代表已寫入 Outbox、通知送達或 Provider ACK 成功；sender 回傳 `false` 仍會得到 202，若拋出例外則不會得到 202。

剩餘風險：

- 冪等：每次 HTTP 呼叫都會產生新的通知嘗試，重複請求可能重複通知。
- Outbox：人工重送意圖沒有持久化，程序中斷後無法恢復。
- 失敗重試：Provider 回傳失敗不會自動重試或回報給客服。
- Lost ACK：通知可能已送達但回應遺失；客服再次呼叫可能重送。
- 沒有加入去重、對帳或 HTTP 重送冪等契約。

停止理由：狹窄需求的完成閘門及 Repository 驗證均已通過；依工作單禁止事項停止擴張功能，交由主流程複驗保存。

使用 Skills：`csharp-developer`、`tdd`、`finish-project-work`。