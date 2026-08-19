# Day 10 新增操作壓力工作單

你正在執行《AI 時代的 Clean Code》Day 10 第二階段實驗。

## 固定條件

- 目前 Worktree 已固定在其中一份 Day 10 候選，請保留該候選既有的 Model 分工，不要改造成另外兩份候選的架構。
- 保留既有 Route、Status Code、Request／Response JSON、通知次數、錯誤與取消語意、儲存順序，以及既有建立、指派、完成與逾期行為。
- 不新增資料庫欄位、套件、Service、Repository、Mediator、Outbox 或其他與本需求無關的架構層。
- 不修改既有測試期待值來掩蓋行為漂移。

## 變更壓力：新增 Reschedule 操作

替所有既有 Work Item 加入重新排定到期時間的操作。這是一項受控實驗需求，用來觀察新增操作時，現有資料結構、物件行為與 Mapping 需要改到哪裡。

請完成以下行為：

1. 新增 `PUT /api/work-items/{id:guid}/due-at`。
2. Request JSON 使用 `dueAtUtc`，以新的 Request DTO 接收，不得直接使用 EF Entity。
3. `dueAtUtc` 為預設值時，回傳既有 Validation Problem 格式，中文訊息為「到期時間為必填欄位。」
4. 找不到 Work Item 時回傳 HTTP 404。
5. 成功時更新既有 `DueAtUtc`、儲存資料並回傳 HTTP 200；Response JSON 維持既有 `WorkItemResponse` 契約。
6. 此操作適用目前所有 Work Item，不改變 Status、Assignee、Priority、通知或其他欄位。
7. EF Core 的 SQLite 儲存、載入與 Change Tracking 必須可運作；不得改成記憶體假實作。

## 實作要求

- 先讀取目前候選的 Domain Object、EF Model、DTO、Mapping、Controller 與測試，再決定新操作應放在哪裡。
- 不要為了讓新增操作看起來容易，預先新增與需求無關的抽象。
- 新增必要的繁體中文 XML 文件，但不要逐行翻譯 Code。
- Production Code、契約測試與 EF 整合測試必須一起完成。

## 驗證

依序執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
```

完成後回報：

- 修改檔案與 Diff 統計。
- 新操作穿過哪些 Model、Mapper、Controller、EF 設定與測試。
- 哪些既有型別必須為這項操作修改。
- Build、Test 與 Format 結果。
- 目前候選在新增操作壓力下的優點、成本與停止理由。
