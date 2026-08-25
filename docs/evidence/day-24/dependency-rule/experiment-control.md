# Day 24｜Dependency Rule 實驗規約

## 實驗問題

當逾期 Use Case 在執行時必須走向 EF Core 與通知 SDK，如何讓原始碼依賴仍然指向高階政策？如果 Architecture Test 對高階政策的範圍定義不完整，測試全綠是否可能漏掉直接依賴外部技術的違規？

## 固定條件

- 起點：`day-23-clean-boundaries^{}`
- Commit：`3630a0adcd0de17c70b5740948dbb2b49f26dc47`
- 模型：Codex GPT-5.6 Sol（high）
- 執行方式：單一正式 Session，依序重現假綠燈、補強規則取得紅燈，再修正為綠燈
- 不新增外部服務、套件、資料庫 Migration 或公開 API

## 起點已知事實

- Controller 與 Worker 都透過 `IOverdueWorkItemProcessor` 執行逾期流程。
- `OverdueWorkItemProcessor` 只依賴 `IOverdueWorkItemMarker` 與 `INotificationOutboxDispatcher`。
- EF Core 與通知 SDK 的實作位於外層 Adapter，由 `Program.cs` 組裝。
- 現有 `ProductionBoundaryTests` 只掃描 `src/WorkItems.Api/UseCases`。
- `OverdueWorkItemProcessor.cs` 位於 `src/WorkItems.Api` 根目錄，因此尚未被上述掃描範圍保護。
- 起點共有 86 項測試。

## 實驗階段

### 第一階段：重現假綠燈

在不改變外部行為的前提下，刻意讓 `OverdueWorkItemProcessor` 直接引用 `WorkItemsDbContext`。先執行既有 Production Boundary Test，確認它是否因掃描範圍不完整而繼續通過。

### 第二階段：讓規則真正抓到違規

重新定義高階政策的保護範圍，使逾期流程協調器也屬於 Architecture Test 的檢查對象。保留刻意加入的 `WorkItemsDbContext` 依賴並再次執行測試，必須取得能指出外層技術引用的紅燈。

### 第三階段：修正依賴方向

移除高階政策對 `WorkItemsDbContext` 的直接依賴，讓 Processor 只透過 Use Case 擁有的 Port 呼叫外層 Adapter。Composition Root 可以同時認識 Port 與具體實作，但 HTTP、EF Entity、`DbContext` 與 SDK 型別不得穿入高階政策。

### 第四階段：確認行為沒有漂移

執行完整 Gate，確認 HTTP Contract、SQLite Schema、Outbox 原子儲存、通知失敗、Cancellation、Retry、lost ACK、並行 Claim 與 Idempotency Key 語意保持不變。

## 驗收條件

- 保存同一個受控違規在舊規則下的假綠燈，以及補強規則後的紅燈。
- 高階政策範圍包含逾期流程協調器，不再只依賴資料夾偶然位置。
- 修正後的 Processor 不引用 EF Core、`WorkItemsDbContext`、EF Entity、ASP.NET Core 或通知 SDK 型別。
- 跨邊界資料由 Use Case 擁有，沒有外層 Framework 型別。
- Composition Root 保留組裝責任。
- 完整 Gate 通過，且沒有改變公開契約或資料庫 Schema。

## 判讀限制

- Architecture Test 只能攔截已明確定義的型別、目錄、Namespace 或禁止引用，不能理解所有業務語意。
- 同一個 Assembly 內的 Source Test 屬於可執行政策，不等於編譯器強制的 Project Reference 邊界。
- 本實驗不宣稱所有專案都應拆分 Assembly；是否升級取決於規模、團隊邊界與違規風險。
- Token、工具呼叫與執行時間只描述本次 Session，不能推論為 Dependency Rule 的固定成本。

