# Day 10 新增型別壓力工作單

你正在執行《AI 時代的 Clean Code》Day 10 第二階段實驗。

## 固定條件

- 目前 Worktree 已固定在其中一份 Day 10 候選，請保留該候選既有的 Model 分工，不要改造成另外兩份候選的架構。
- 保留既有 Route、Status Code、通知次數、錯誤與取消語意、儲存順序，以及既有 Standard Work Item 的行為。
- 不新增套件、Service、Repository、Mediator、Outbox 或其他與本需求無關的架構層。
- 不修改既有測試期待值來掩蓋行為漂移。

## 變更壓力：新增 Approval Work Item 類型

在既有 Standard Work Item 之外，加入 `Approval` 類型。這是一項受控實驗需求，用來觀察新增型別時，現有操作、Model 與 Mapping 需要改到哪裡。

請完成以下行為：

1. `CreateWorkItemRequest` 接受 `kind`；省略或空白時視為 `Standard`。
2. `kind` 只接受 `Standard` 或 `Approval`，不分大小寫以外的自動修正一律禁止；無效值回傳既有 Validation Problem 格式，中文訊息為「種類只接受 Standard 或 Approval。」
3. `WorkItemResponse` 回傳 `kind`，資料庫也必須保存這個值。
4. `Standard` 維持既有建立、指派、完成與逾期行為。
5. `Approval` 在尚未指派負責人時呼叫既有 Complete Endpoint，回傳 HTTP 409，而且不得儲存為 Completed。
6. `Approval` 已指派負責人後可以完成，回傳與既有 Complete 成功路徑一致的 Response。
7. 既有未提供 `kind` 的 Request 與測試必須繼續成功，並得到 `Standard`。
8. EF Core 的 SQLite 儲存、載入與 Change Tracking 必須可運作；不得改成記憶體假實作。

## 實作要求

- 先讀取目前候選的 Domain Object、EF Model、DTO、Mapping、Controller 與測試，再決定這項新增型別應放在哪裡。
- 不要為了讓新增型別看起來容易，預先新增與需求無關的抽象。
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
- 新類型穿過哪些 Model、Mapper、Controller、EF 設定與測試。
- 哪些既有操作為了支援新類型而被修改。
- Build、Test 與 Format 結果。
- 目前候選在新增型別壓力下的優點、成本與停止理由。
