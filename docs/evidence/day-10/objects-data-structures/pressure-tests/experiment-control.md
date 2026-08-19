# Day 10 第二階段：新增型別與新增操作壓力測試

## 實驗目的

第一階段只比較三種 Model 分工，還不能回答第 12 章最重要的取捨：未來較常新增的是「型別」還是「操作」？

第二階段固定三份既有候選，分別加入相同的 Approval Work Item 與改期 API。比較重點不是哪個 Agent 寫得最短，而是需求會穿過哪些角色、增加哪些同步點，以及原本的 Model 分工把成本留在哪裡。

## 固定候選

| 候選 | 起始 Commit | 既有角色 |
|---|---|---|
| 模糊物件導向 | `ee3b2322a183de0e4e077a5d7142b9b90ccd26e1` | EF Model 同時保存行為，多數 Setter 已封閉 |
| 完整分離 | `8f012b80d895ded2d0062e19f4f42a5faad42bd3` | Domain Object、EF Entity、DTO 與 Mapper 分離 |
| 角色邊界 | `6693431f2bc917b4cdeeacaade4b94d3be8a03e0` | EF Model 保留 Persistence 角色，只封裝已有狀態轉換 |

六個隔離 Session 均使用 Codex GPT-5.6 Sol、Reasoning Effort `high`，不得把任一候選改造成另一份候選的分層方式，也不得新增套件、Migration、Service 或 Repository。

完整工作單：

- [新增型別壓力 Prompt](./prompts/type-pressure.md)
- [新增操作壓力 Prompt](./prompts/operation-pressure.md)

## 壓力一：新增 Approval Work Item

固定需求包含 `Standard`／`Approval` 兩種 kind、既有資料相容、HTTP 契約、SQLite 持久化，以及「未指派的 Approval 不得完成」規則。

| 候選 | 候選 Commit | Production Diff | Production 檔案 | 完整 Diff | Host Tests | 額外穿越邊界 |
|---|---|---:|---:|---:|---:|---|
| 模糊物件導向 | `30b1dfa2b421094fec1866bb4d6eec4a279e8abc` | `+83／-8` | 4 | `+254／-10` | 16／16 | DTO、EF／行為 Model、DbContext、Controller |
| 完整分離 | `81c4dba6fef8d07e05ac34902cf2c1602f812480` | `+92／-5` | 6 | `+274／-7` | 17／17 | DTO、Domain、EF Entity、DbContext、Mapper、Controller |
| 角色邊界 | `b7e3422bd0ad11f98b2d8eac28612eaccdc61fbe` | `+75／-5` | 4 | `+239／-11` | 24／24 | DTO、EF／行為 Model、DbContext、Controller |

三份候選都沒有建立繼承樹，而是加入 `WorkItemKind` 與完成條件。只有一項 Approval 特有規則時，Agent 判斷 enum 與條件分支已足夠；這次壓力不足以替多型架構提供理由。

完整分離候選多修改 `WorkItemEntity` 與 `WorkItemMappings`。這不是它做錯，而是 Domain 與 Persistence 分離後，新增一項會被儲存的型別資訊，本來就必須同步兩套表示方式。

Agent 最終回覆：

- [模糊物件導向／新增型別](./runs/vague-oo-type/last-message.md)
- [完整分離／新增型別](./runs/full-separation-type/last-message.md)
- [角色邊界／新增型別](./runs/role-boundary-type/last-message.md)

## 壓力二：新增改期操作

固定需求為新增 `PUT /api/work-items/{id:guid}/due-at`，只更新既有 `DueAtUtc`，保留 HTTP 錯誤語意、其他欄位、SQLite Schema 與所有既有行為。

| 候選 | 候選 Commit | Production Diff | Production 檔案 | 完整 Diff | Host Tests | 實際更新路徑 |
|---|---|---:|---:|---:|---:|---|
| 模糊物件導向 | `51d6702651ae38e8a77c4115823366c5917d86b1` | `+61／-1` | 3 | `+142／-1` | 13／13 | DTO → Controller → tracked Model → SQLite |
| 完整分離 | `f9e8ae9279c25d11261054cf0bb13804ad7480e9` | `+60／-3` | 3 | `+213／-3` | 16／16 | DTO → Controller → EF Entity → Domain → EF Entity → SQLite |
| 角色邊界 | `25d451a3116a7a3e636a887aaedcd3053a9989cc` | `+59／-4` | 3 | `+213／-6` | 16／16 | DTO → Controller → tracked Model → SQLite |

三份候選在 Production Code 都只修改三個檔案，表示「新增操作一定讓物件模型修改更多檔案」不能直接套在本案例。完整分離候選既有 Mapper 已能搬運 `DueAtUtc`，所以 Mapper 檔案不用改；不過執行時仍要完成 Entity → Domain → Entity 的往返同步。

模糊物件導向與角色邊界候選讓 EF 直接追蹤同一個行為 Model，更新路徑較短。代價是操作繼續增加時，Controller 仍會累積驗證、查詢、404、呼叫行為與儲存等協調工作。

Agent 最終回覆：

- [模糊物件導向／新增操作](./runs/vague-oo-operation/last-message.md)
- [完整分離／新增操作](./runs/full-separation-operation/last-message.md)
- [角色邊界／新增操作](./runs/role-boundary-operation/last-message.md)

## GitHub Diff

新增型別：

- [模糊物件導向](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/ee3b2322a183de0e4e077a5d7142b9b90ccd26e1...30b1dfa2b421094fec1866bb4d6eec4a279e8abc)
- [完整分離](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/8f012b80d895ded2d0062e19f4f42a5faad42bd3...81c4dba6fef8d07e05ac34902cf2c1602f812480)
- [角色邊界](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/6693431f2bc917b4cdeeacaade4b94d3be8a03e0...b7e3422bd0ad11f98b2d8eac28612eaccdc61fbe)

新增操作：

- [模糊物件導向](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/ee3b2322a183de0e4e077a5d7142b9b90ccd26e1...51d6702651ae38e8a77c4115823366c5917d86b1)
- [完整分離](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/8f012b80d895ded2d0062e19f4f42a5faad42bd3...f9e8ae9279c25d11261054cf0bb13804ad7480e9)
- [角色邊界](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/6693431f2bc917b4cdeeacaade4b94d3be8a03e0...25d451a3116a7a3e636a887aaedcd3053a9989cc)

## 主流程複驗

主流程在六個工作樹逐份執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode -p:NuGetAudit=false
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
git diff --check
```

六份候選全部通過 locked Restore、Release Build、完整 Tests、Format 與 `git diff --check`。`NuGetAudit` 只因隔離實驗環境無法連線弱點資料端點而在複驗命令停用；本段不把這項環境限制當成模型優劣或文章結論。

## 判斷

第二階段仍支持角色邊界候選作為目前 Repository 的接受方向，但理由不是它在每一項數字都獲勝：

1. 新增 Approval 型別時，它沒有支付 Domain／Persistence 雙份表示與 Mapper 同步成本。
2. 新增改期操作時，它保留明確行為，又能讓 EF 直接追蹤變更。
3. 相較模糊物件導向候選，它只封閉已有理由的狀態轉換，沒有把所有欄位與建立驗證一併收進 Model。
4. 相較完整分離候選，目前仍缺少第二個 Domain 使用情境，尚不足以回收 Entity／Domain 往返同步的成本。

這不是通用結論。若 Work Item 型別開始擁有不同欄位、不同生命週期，或同一套規則要跨 API、Worker、Consumer 與不同 Persistence 重用，完整 Domain Model 的隔離價值會提高；若系統長期只新增資料處理操作、幾乎沒有不變量，資料結構加程序式操作也可能更直接。

六份壓力候選均已建立獨立 Commit 並推送到公開實驗分支；本檔保存 Prompt、Agent 最終回覆、實際 Diff 統計、主流程複驗結果與固定 SHA Compare。
