# Day 24｜從 Architecture Test 假綠燈修正 Dependency Rule

你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 中執行正式實驗。

## 固定實驗條件

- 起始 Commit 必須是 `3630a0adcd0de17c70b5740948dbb2b49f26dc47`。
- 模型固定為 `gpt-5.6-sol`，Reasoning effort 固定為 `high`。
- 先閱讀 `AGENTS.md`、Solution、Production Code 與既有測試，再修改。
- 不得修改 HTTP Route、Method、Status Code、Request／Response JSON、SQLite Schema、Outbox、Retry、Cancellation、lost ACK、並行 Claim 或 Idempotency Key 語意。
- 不得新增 NuGet 套件、資料庫 Migration、外部網路呼叫、微服務或新部署 Artifact。
- 本實驗必須依序保存「假綠燈、紅燈、修正後綠燈」三個階段，不能直接跳到最終答案。
- 不要 Commit 或建立 Tag，由主流程複驗後決定接受版本。

## Repository 上下文與待驗證假設

Day 23 已將 EF Core 與通知 SDK 留在外層 Adapter，並新增 `ProductionBoundaryTests`。但現有測試只掃描 `src/WorkItems.Api/UseCases`，負責協調逾期流程的 `OverdueWorkItemProcessor.cs` 位於該目錄之外。

待驗證假設是：如果 Agent 把 `WorkItemsDbContext` 直接注入 `OverdueWorkItemProcessor`，現有 Architecture Test 仍可能通過。這不是可以保留的 Production 設計，而是本次實驗刻意建立的受控違規。

## 第一階段：重現假綠燈

1. 記錄起始 SHA、相關檔案與現有高階政策依賴。
2. 在不改變外部行為的前提下，刻意讓 `OverdueWorkItemProcessor` 直接引用並接收 `WorkItemsDbContext`。
3. 不要先修改 `ProductionBoundaryTests`。
4. 執行既有 Production Boundary Test 與必要 Build。
5. 若測試仍通過，明確記錄這是掃描範圍不完整造成的假綠燈；若測試已失敗，保存輸出並依實際證據調整後續推論，不得捏造假綠燈。

## 第二階段：讓同一個違規轉成紅燈

1. 重新盤點哪些型別真正負責應用程式流程與高階政策，不要只用資料夾名稱猜測。
2. 補強 Architecture Test 或調整高階政策的 Namespace／位置，使 `OverdueWorkItemProcessor` 明確受到 Dependency Rule 保護。
3. 暫時保留第一階段的 `WorkItemsDbContext` 直接依賴。
4. 執行目標測試，必須保存能指出外層技術引用的紅燈。
5. 測試失敗訊息要能讓下一個 Agent 知道違反了哪一條依賴規則。

## 第三階段：修正為真正的綠燈

1. 移除 `OverdueWorkItemProcessor` 對 `WorkItemsDbContext` 的直接依賴。
2. 讓 Processor 只依賴高階政策需要的 Port；Port 與跨邊界資料由 Use Case 擁有。
3. EF Core、通知 SDK 與具體 Adapter 留在外層，`Program.cs` Composition Root 負責組裝。
4. 若移動檔案或 Namespace 能讓責任更明確，可以進行局部調整；不得把 Clean Architecture 四個圓圈照抄成固定 Project 範本。
5. Architecture Test 必須同時保護 Use Case 協調器、既有 Use Case Port 與跨界資料，並維持可讀的失敗訊息。

## 必須說明的設計判斷

- 畫出或用文字分別列出執行時控制流與原始碼依賴方向。
- 說明為什麼外層 Adapter 可以在執行時被呼叫，但高階政策不需要引用具體 Adapter。
- 說明 Architecture Test 能證明什麼、不能證明什麼。
- 說明小型專案何時可使用 Source／Namespace Test，什麼條件下才值得升級為獨立 Assembly。
- 明確列出本次沒有新增的架構與停止理由。

## 驗證

完成後必須執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive
.\scripts\run-series-baseline-smoke.ps1
```

最後回報：

1. 假綠燈、紅燈與修正後綠燈各自使用的修改與測試輸出。
2. 高階政策的最終範圍與依賴方向。
3. 跨邊界資料是否包含外層 Framework 型別。
4. Composition Root 的組裝方式。
5. 修改檔案、完整 Gate 與停止理由。
6. Architecture Test 的盲點與何時應升級成 Assembly Boundary。

