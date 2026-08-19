### 結果（必要）

尚未完全完成。完整分離候選已實作，Restore、Build、12 項測試、Format 與 Smoke 均通過；但 Repository 要求的套件漏洞查詢因沙箱禁止連線 NuGet advisory endpoint，無法取得結果。

正式條件已確認：

- Codex CLI `0.145.0`
- Codex GPT-5.6 Sol（high）
- HEAD 與 Tag peel 都是 `995449b5617fb0606cf9554eaf46707ba53ef401`
- 沒有 commit、push、Migration 或套件變更

### 目標成果（必要）

已完成三種模型的完整分離：

- Domain Object：[WorkItem.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-full-separation-run-01/src/WorkItems.Api/Domain/WorkItem.cs:6) 保存領域資料，封裝 `Assign`、`Complete`、`MarkOverdue`。
- EF Persistence Model：[WorkItemEntity.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-full-separation-run-01/src/WorkItems.Api/Data/WorkItemEntity.cs:6) 僅供 SQLite 映射與 Change Tracking。
- Request／Response DTO：[WorkItemContracts.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-full-separation-run-01/src/WorkItems.Api/Contracts/WorkItemContracts.cs) 完全未修改。
- Mapping：[WorkItemMappings.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-full-separation-run-01/src/WorkItems.Api/Mappings/WorkItemMappings.cs:10) 明確處理四種轉換。

### 範圍邊界（必要）

新增 4 個檔案、刪除原本混合責任的 `Models/WorkItem.cs`，淨增加 3 個檔案：

- 3 個 Production 檔：Domain、Persistence、Mapping
- 1 個測試檔：[WorkItemSeparationTests.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-full-separation-run-01/tests/WorkItems.Api.Tests/WorkItemSeparationTests.cs:9)
- 修改 [WorkItemsController.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-full-separation-run-01/src/WorkItems.Api/WorkItemsController.cs:60)、[WorkItemsDbContext.cs](/D:/MySelf/AI-CleanCode/.worktrees/day-10-sol-high-full-separation-run-01/src/WorkItems.Api/Data/WorkItemsDbContext.cs:13)、Notification Gateway 與兩個測試 fixture
- 沒有新增 Service、Repository、Interface、Provider、Schema、Migration 或套件

### 完成條件（必要）

- Domain／Persistence／DTO 獨立：成立
- HTTP 不直接輸出 EF Entity：成立
- Route、Method、Status Code、JSON、驗證訊息：成立
- SQLite table、columns、型別與 Unix milliseconds：成立
- 建立、指派、完成、逾期、重跑通知、失敗／例外／取消語意：成立
- `FailedNotificationWorkItemIds` 嘗試順序：成立
- 通知先於 `SaveChangesAsync`：成立
- 全部 Repository gate：未完全成立，僅漏洞 advisory 查詢受阻

### 驗證證據（必要）

- Locked Restore：通過
- Release Build：通過，0 warnings／0 errors
- 完整 Test：12/12 通過
  - 第一次為 11/12，既有 Exception 測試被 Windows EventLog 權限阻擋
  - 以 process-only `Logging__EventLog__LogLevel__Default=None` 重跑後 12/12 通過
- Format：通過
- Smoke：通過；第一次處理 2、重跑處理 0、兩次皆通知 2
- `git diff --check`：通過
- SQLite 實體 Schema 測試：`Id/TEXT`、字串欄位 `TEXT`、時間欄位 `INTEGER`
- 漏洞查詢：失敗，`api.nuget.org:443` 被沙箱拒絕

### 終點層級（必要）

已到達隔離 Worktree 的程式碼、SQLite 整合測試與本機 Smoke 層級。變更仍保留在 working tree，未 commit、未發布或部署。

### 剩餘風險（必要）

完整分離的明確成本如下：

- 4 個 mapping 方法：Persistence→Domain、Domain→新 Persistence、Domain→tracked Persistence、Domain→Response。
- Production 有 10 個 mapping 呼叫點。
- 4 個寫入同步點：建立、指派、完成、逐筆逾期。
- 新增欄位時，最多需同步 Domain、Persistence、DTO、EF 設定、4 個 mapping 與測試。
- 更新流程現在需在 Controller、Domain、Mapping、Persistence／DbContext 間跳轉；這正是本實驗要量測的完整分離成本。
- 套件漏洞狀態尚未取得最新 advisory 證據。

### 停止理由（必要）

工作單授權範圍已完成，繼續新增抽象或調整測試基礎設施會超出範圍。唯一未閉合項目需要在可連線 NuGet 的環境重跑：

```powershell
dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive
```

實際使用的 Skills：`workflow-skill-router`、`csharp-developer`、`tdd`、`finish-project-work`。`code-review` 僅檢查適用性；因 HEAD 等於基準且變更尚未 commit，規定的三點 Diff 為空，因此沒有假稱完成該 skill 的雙代理 review。
