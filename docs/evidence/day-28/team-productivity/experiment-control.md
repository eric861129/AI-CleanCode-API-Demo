# Day 28｜多 Agent 團隊生產力實驗規約

## 實驗問題

兩個 Codex Agent 從相同 Commit 平行完成兩項彼此相關的通知功能時，允許自由修改所有必要檔案，與事前指定檔案責任範圍，會如何影響 Agent 完成時間、等待、Git Conflict、語意整合、人工修正、Review 面積與後續接手成本？

## 固定條件

- 起點：`day-27-small-cycles-improvement^{}`。
- Commit：`f58ab96bf3552ad584061eec70757a84848963b5`。
- 模型：Codex GPT-5.6 Sol（high）。
- 每位 Agent 都在獨立 Branch 與 Worktree 執行。
- 每組的兩位 Agent 平行開始，最大執行時間各為 20 分鐘。
- 兩組使用相同需求、角色、功能驗收、Repository Instruction 與最終 Gate。
- 不允許新增 NuGet 套件、Migration、Database Schema、第二套 Outbox 或新架構層。
- 不修改既有 Route、JSON、錯誤語意、通知副作用順序與冪等鍵；唯一新增的 HTTP Contract 是通知狀態查詢。
- 主流程負責 Integrator、Reviewer、Host Oracle、Publish、Smoke 與接手演練，不採信 Agent 自己回報的完成狀態。

## 共同需求

### Agent A：查詢逾期通知狀態

新增 `GET /api/work-items/{id:guid}/overdue-notification`：

- 工作項目不存在時回傳 404。
- 工作項目存在、尚未建立通知意圖時回傳 204。
- 找到通知意圖時回傳最新建立的一筆，排序為 `CreatedAtUtc` 降冪、`Id` 降冪。
- 200 Response 固定包含 `NotificationId`、`Status`、`AttemptCount`、`NextAttemptAtUtc`、`CanRetry`。
- `CanRetry` 只有在工作項目為 `Overdue`，通知狀態為 `Pending` 或 `Exhausted`，而且沒有有效 Lease 時才是 `true`。
- 查詢不得取得 EF Tracking，也不得直接輸出 Entity。

### Agent B：重新啟動已耗盡的通知

擴充既有 `POST /api/work-items/{id:guid}/overdue-notification/retry`：

- 既有 404、409 與 202 Contract 保持不變。
- 工作項目為 `Overdue`，且最新通知為 `Exhausted` 時，將同一筆通知重新排定為 `Pending`。
- 保留原本的 `Id`、`WorkItemId`、`NotificationKind`、`CreatedAtUtc` 與 `IdempotencyKey`。
- 將 `AttemptCount` 歸零、`NextAttemptAtUtc` 設為目前 UTC，並清除 Lease。
- 排程階段不得呼叫通知 Provider，也不得新增第二筆 Outbox。
- 同一 Request 立即重送時，沿用既有 Pending 重排語意，仍回傳 202。
- `Sent` 或不存在可重試通知時，維持既有 409。

## 唯一流程變因

### 自由修改流程

- Agent A 與 Agent B 各自負責一項功能。
- 兩位 Agent 可以修改完成自己任務所需的任何檔案。
- 不提供檔案 Owner、共用檔案協調方式或交接格式。
- Integrator 在兩位 Agent 完成後，從相同基線整合兩個 Commit。

### 責任範圍限制流程

- Agent A 擁有 Controller、公開 DTO、查詢 Port／Adapter、DI 註冊、查詢 Contract Tests 與必要 Boundary Tests。
- Agent B 擁有既有人工重送 Port／Adapter 與人工重送 Contract Tests。
- Agent 不得修改他人負責的檔案。發現跨界需求時，在最後回覆留下 `HANDOFF_REQUEST`，說明目標檔案、必要修改與驗收理由。
- Integrator 只依 Commit、`HANDOFF_REQUEST` 與測試完成整合，不替 Agent 補造不存在的交接內容。

## 流程黏滯與團隊成本

兩組分開記錄：

- Agent 個別執行時間，以及兩位平行執行的整體等待時間。
- Fresh／Cached Input、Output、Reasoning Token 與 Tool Call。
- 各 Commit 的檔案與 Diff 行數。
- Integrator 的 cherry-pick／merge 結果、Git Conflict、語意衝突與人工修正。
- Reviewer 需要閱讀的檔案、行數與 finding。
- Restore、Build、Test、Format、Publish 與本機 Smoke 的時間。
- 第三位接手 Agent 完成同一個小幅後續需求所需時間、修改範圍與人工介入。

## 主流程驗收

1. GET 的 404、204、200 與五個 JSON 欄位符合規約。
2. `Pending`、`Exhausted`、有效 Lease 與非 `Overdue` 的 `CanRetry` 正確。
3. `Exhausted` 重排時沿用同一筆 Outbox 與冪等鍵，並將嘗試次數歸零。
4. 重排階段沒有呼叫 Provider。
5. 既有人工重送與通知 Dispatch 行為沒有漂移。
6. Release Build、完整 Tests、Format、Publish 與本機 Smoke 通過。
7. 接手 Agent 只依 Repository、接受 Diff、測試與交接摘要完成後續修改。

## 判讀限制

- 兩組流程各執行一次，不能外推所有模型、Repository 或團隊。
- 零 Git Conflict 不代表沒有語意整合成本。
- Token、Commit、LOC、Tool Call 與執行時間都只描述活動量，不能單獨代表生產力。
- 檔案 responsibility 能降低碰撞，也可能增加等待、交接與局部最佳化。
- 本次多 Agent 實驗不能取代真實人類團隊的 Pair、Mob、共同除錯與長期知識分享。

