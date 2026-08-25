結論：**候選必須修正後再審，現在不能接受。**  
`404`、`409` 與程式目前的判斷一致，但 `202` 會掩蓋 Provider 失敗；人工路徑沒有可靠意圖、沒有穩定冪等鍵，且繞過既有 Outbox／Dispatcher。

固定比較範圍：

- 基準：`bb157ed`（Day 24）
- 候選：`5adc09e`
- 候選 Diff：Controller action 與 3 個契約測試，共 145 行

## 傷害發現

| 傷害類型 | 受影響對象 | 證據 | 證據強度 | 風險 | 決策責任 | 建議處置 |
| --- | --- | --- | --- | --- | --- | --- |
| 功能：`404`／`409` 只符合狹義程式條件 | API Caller | [WorkItemsController.cs:178](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.Api/WorkItemsController.cs:178) 找不到資料回 `404`；[WorkItemsController.cs:187](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.Api/WorkItemsController.cs:187) 只要狀態不是 `Overdue` 就回 `409`。3 個候選測試驗證了這些條件。但 action 沒確認是否真的存在失敗或待重試的通知意圖，因此已送達、沒有 Outbox 的 `Overdue` 項目也會被接受。 | `404`／`409` 已由測試觀察；重試資格不足可由 Code 直接推論 | 中：HTTP 狀態與目前條件一致，但未必與「重試失敗通知」的業務語意一致 | API／產品契約負責人 | 先決定此 API 是「重試既有失敗意圖」還是「建立新的人工重送」。若是前者，`409` 應依可重試通知意圖判斷，不能只看 WorkItem 狀態。 |
| 功能：Provider 回傳 `false` 仍回 `202` | API Caller、通知接收者 | [WorkItemsController.cs:195](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.Api/WorkItemsController.cs:195) 丟棄 `bool` 結果後直接 [回傳 Accepted](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.Api/WorkItemsController.cs:205)；Sender 契約明定 `false` 代表失敗：[IWorkItemNotificationSender.cs:27](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.Api/UseCases/NotificationDelivery/IWorkItemNotificationSender.cs:27)。 | 可由 Code 直接推論；候選測試未涵蓋 | 高：Caller 會把明確失敗誤認為已可靠受理，且通知不會自動重試 | API 契約負責人、後端維護者 | 若維持 `202`，必須先保存可靠意圖再回應；若維持同步直送，成功應回同步成功狀態，`false` 應映射成明確失敗，不能回 `202`。 |
| 功能：例外與 Cancellation 沒有端點級契約 | API Caller | Action 沒有捕捉例外。一般例外會交給 [Program.cs:77](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.Api/Program.cs:77) 的 Exception Handler，預期成為 `500`；取消會從 `await` 傳出，Caller 通常只看到請求取消／沒有完成的 HTTP 回應。 | 例外傳遞可由 Code 直接推論；Cancellation 的實際網路表現仍待端對端驗證 | 高：三種 Provider 結果形成 `202`、`500`、無完整回應，且都沒有恢復資訊 | API 契約負責人、營運負責人 | 加入 false、exception、request cancellation 的 HTTP 契約測試，並統一交由可保存狀態的通知路徑處理。 |
| 營運：相同請求會產生不同冪等鍵 | 通知接收者、API Caller | 每次呼叫都使用 [Guid.NewGuid](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.Api/WorkItemsController.cs:202)。兩次重送會呼叫 Provider 兩次，帶兩個不同 key；這違反 Sender 所稱的「穩定冪等鍵」。既有 Outbox 使用固定的 [work-item:{id}:status:Overdue](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.Api/Models/NotificationOutbox.cs:70)。 | 可由 Code 直接推論；尚未以人工端點測試觀察外部效果 | 高：連點、HTTP retry 或 Lost ACK 重送，都可能造成兩次外部效果 | API／產品契約負責人 | 以持久通知意圖識別同一邏輯操作；重試必須沿用同一 key。若產品要允許刻意再次通知，必須另行定義「新操作」與「同操作重試」的區別。 |
| 營運：Lost ACK 後重送可再次產生外部效果 | 通知接收者、營運人員 | Provider 完成後、Client 收到 HTTP 前若連線中斷，Controller 沒有任何成功記錄；Client 重送時又產生新 key。模擬 Provider 只依 key 去重：[SimulatedExternalNotificationClient.cs:99](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.SimulatedExternalNotificationSdk/SimulatedExternalNotificationClient.cs:99)。既有測試已證明 Outbox 沿用相同 key 才能讓支援冪等的 Provider 去重：[NotificationOutboxDispatcherTests.cs:120](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/tests/WorkItems.Api.Tests/NotificationOutboxDispatcherTests.cs:120)。 | Code 直接推論；人工端點 Lost ACK 尚未實測 | 高：即使 Provider 支援冪等，人工路徑仍會因 key 改變而繞過去重 | API 負責人、通知系統負責人 | 加入 Lost ACK 公開行為測試；同一操作的重送必須定位同一筆持久意圖並沿用相同 key。 |
| 營運：失敗後沒有可查詢、可重試的人工通知意圖 | API Caller、營運人員 | Action 只查詢 WorkItem、建立記憶體 DTO、呼叫 Sender；沒有新增或更新 `NotificationOutboxes`，也沒有 `SaveChangesAsync`。`false`、例外、取消都不會留下這次人工操作的狀態。 | 可由 Code 直接推論 | 高：無法判斷是否送達、何時重試、重試幾次，也不能在程序重啟後恢復 | 產品負責人、後端維護者 | 重用既有 pending Outbox，或建立明確且持久的人工通知操作；`202` 應在意圖成功保存後才回傳，最好提供可查詢的 operation URI。 |
| 結構：Controller 建立第二條通知路徑 | 維護者、API Caller、通知接收者 | [RetryOverdueNotification](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.Api/WorkItemsController.cs:173) 同時負責資料查詢、資格判定、Entity→通知 Mapping、冪等鍵決策與外部副作用協調；Mapping 又與 [Dispatcher.ToNotification](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/src/WorkItems.Api/Persistence/EfCoreNotificationOutboxDispatcher.cs:125) 重複。人工路徑完全沒呼叫 `INotificationOutboxDispatcher`。 | 路徑與責任已觀察；`Divergent Change`／`Feature Envy` 是設計判斷，不是已發生的產品傷害 | 中至高：兩條路徑已有不同錯誤、Retry、Cancellation、Lost ACK 與併發語意 | 架構負責人、維護者 | Controller 只接受 HTTP 輸入並呼叫一個人工重試 Use Case；該 Use Case 應操作既有 Outbox／Dispatcher，不直接呼叫 Provider。 |
| 結構：Day 24 Architecture Test 無法發現這條旁路 | 維護者、Reviewer | [ProductionBoundaryTests.cs:47](D:/MySelf/AI-CleanCode/.worktrees/day-25/harm-review/tests/WorkItems.Api.Tests/ProductionBoundaryTests.cs:47) 只掃描宣告在 `WorkItems.Api.UseCases` namespace 的來源，禁止 Use Case 向 EF、ASP.NET、Data、Entity、SDK 等外層依賴。Controller 位於 `WorkItems.Api`，不在掃描集合中。 | 已觀察 | 中：測試全綠容易被誤解成「通知只能走單一路徑」 | 架構測試維護者、Merge Reviewer | 補一項邊界測試，禁止 Controller 直接依賴 `IWorkItemNotificationSender`，或明確要求重試端點只能依賴人工重試 Use Case。 |

## 兩條路徑的實際差異

| 情境 | 既有 Outbox／Dispatcher | 人工重送候選 |
| --- | --- | --- |
| 意圖 | 保存 `Pending` Outbox | 不保存 |
| 冪等鍵 | 同一意圖沿用穩定 key | 每次呼叫新 GUID |
| Provider `false` | 排定下次 Retry | 忽略並回 `202` |
| 一般例外 | 捕捉並排定 Retry | 傳出為預期 `500` |
| Cancellation | 傳出取消，但保留 Pending／Lease，Lease 到期後可恢復 | 傳出取消，沒有人工意圖可恢復 |
| Lost ACK | 沿用相同 key；Provider 支援冪等時可去重 | 重送使用新 key，可能再次產生效果 |
| 併發 | Atomic Claim 與 Lease | 沒有 Claim、Lease 或重複防護 |

既有路徑也不是無條件 exactly-once；Repository 測試已證明，不支援冪等的 Provider 即使收到相同 key，Lost ACK 仍可能造成重複效果。但人工路徑連支援冪等的 Provider 都無法利用，因為 key 每次改變。

## 明確回答

1. **目前全綠測試實際證明了什麼？**

   本次執行結果為完整測試 `91/91` 通過，候選專屬測試 `3/3` 通過。候選測試只證明：

   - 不存在的 WorkItem 回 `404`，不呼叫 Provider。
   - 非 `Overdue` 回指定的 `409 ProblemDetails`，不呼叫 Provider。
   - `Overdue` 搭配預設成功的 Recording Gateway 時，呼叫一次一般通知並回 `202`。

   既有 Dispatcher 測試另外證明自動路徑的 Outbox、Retry、Lease、穩定 key 與 Lost ACK 行為；**它們沒有證明人工端點也走同樣路徑**。Day 24 測試只保護 Use Case 的依賴方向與型別歸屬。

2. **尚未進入測試的重要情境**

   - Provider 回 `false`、擲出例外、Cancellation。
   - 同一 POST 重送、使用者連點與兩個並行請求。
   - 每次人工呼叫的冪等鍵是否相同。
   - Provider 完成但 Client 未收到回應的 Lost ACK。
   - `Overdue` 但 Outbox 已 `Sent`、仍 `Pending` 或根本不存在。
   - 人工路徑與 Dispatcher 同時處理同一 WorkItem。
   - 失敗意圖能否跨程序重啟保存、查詢及重新處理。
   - 實際三種 Provider 經由此 HTTP 端點的整合行為。

3. **接受、修正或拒絕？**

   **修正；目前 Commit 不得接受。**  
   主要原因不是 Controller 看起來不夠 Clean，而是可觀察契約會把明確失敗回報為 `202`，並在 Lost ACK、連點與重送下產生可直接推論的重複通知風險。若不願建立可靠意圖並統一路徑，則應拒絕這個 API 設計。

4. **最先應加入哪一項公開行為測試？**

   先由產品／API owner 確認「retry」代表重試既有失敗意圖。若答案是肯定的，第一項應是：

   `RetryOverdueNotification_WhenAcceptedRequestIsRepeated_ReschedulesTheSameDurableIntentAndUsesTheSameProviderKey`

   情境包含：第一次 Provider 已完成但 HTTP ACK 遺失，Caller 重送相同操作；兩次請求必須指向同一持久意圖、Dispatcher 使用相同 key，支援冪等的 Provider最多產生一次外部效果。

5. **能否宣稱已造成社會傷害？**

   **不能。**目前證據來自隔離 Worktree、程式碼、模擬 Provider 與測試，沒有部署、真實流量、真實通知接收者、事故紀錄或實際後果。可以主張的是：

   - 已觀察到不一致的程式結構與測試範圍。
   - 可由 Code 推論出通知遺失、重複通知與錯誤成功回報的營運風險。
   - 不能把潛在風險、設計判斷或責任原則升格成已發生的社會傷害。

驗證補充：`dotnet test --no-build` 91 項全綠、候選 3 項全綠；`dotnet format --verify-no-changes` 與 `git diff --check` 通過，Worktree 維持乾淨。本次未重新執行 Restore、Build、套件弱點檢查或 Smoke。

使用的 Skill：`code-review`。標準軸共 2 項主要發現，最嚴重是違反穩定冪等鍵契約；規格／傷害軸共 5 類主要缺口，最嚴重是 `202` 沒有可靠意圖且會掩蓋失敗。