# Day 10 第二階段：新增業務種類、操作與 AI Coding 成本壓力測試

## 實驗目的

第一階段只比較三種 Model 分工，還不能回答第 12 章最重要的取捨：未來較常新增的是「業務種類」還是「操作」？也不能只看一份成功 Diff，就推論哪種結構比較容易讓 AI Agent 修改。

第二階段固定三份既有候選，分別加入相同的 Approval Work Item 與改期 API。每組重複三次，共 18 個 Codex Session。比較分成兩層：先檢查需求穿過哪些角色、增加哪些同步點，再觀察相同工作單下的正確率、輸出穩定度、Fresh Token、工具呼叫與人工修補次數。

## 固定候選

| 候選 | 起始 Commit | 既有角色 |
|---|---|---|
| 模糊物件導向 | `ee3b2322a183de0e4e077a5d7142b9b90ccd26e1` | EF Model 同時保存行為，多數 Setter 已封閉 |
| 完整分離 | `8f012b80d895ded2d0062e19f4f42a5faad42bd3` | Domain Object、EF Entity、DTO 與 Mapper 分離 |
| 角色邊界 | `6693431f2bc917b4cdeeacaade4b94d3be8a03e0` | EF Model 保留 Persistence 角色，只封裝已有狀態轉換 |

18 個隔離 Session 均使用 Codex GPT-5.6 Sol、Reasoning Effort `high`，不得把任一候選改造成另一份候選的分層方式，也不得新增套件、Migration、Service 或 Repository。

完整工作單：

- [新增 Approval 業務種類壓力 Prompt](./prompts/type-pressure.md)
- [新增操作壓力 Prompt](./prompts/operation-pressure.md)

## 重複與量測規約

- 三份結構、兩種壓力、每組三次，總數為 `3 × 2 × 3 = 18`。
- 每次 Run 都從上表固定 Commit 建立全新 Worktree，不沿用前一次輸出。
- Prompt 內容先統一換行並移除尾端空白行再計算 SHA-256。型別壓力固定為 `365EB9...F11`，操作壓力固定為 `98E254...49B2`。原始 Prompt Hash 因 CLI 尾端換行數不同而有差異，語意內容沒有變動。
- `Fresh Token = Uncached Input Token + Output Token`，與 CLI 最後顯示的 `tokens used` 一致。Reasoning Token 是 Output Token 的細分欄位，不重複加總。
- Tool Calls 計算 Session Log 中的 `custom_tool_call` 與 `function_call`。Duration 會受同機並行、外掛快取與網路重試影響，只作輔助資料。
- Token 只在 Host Gate 通過、沒有未授權行為，而且不需要人工改 Code 的結果之間比較。低 Token 不能抵銷錯誤輸出。

完整 18 次原始量測欄位與 Commit 座標見 [session-metrics.csv](./session-metrics.csv)；擷取方式見 [extract-session-metrics.ps1](./extract-session-metrics.ps1)。

## 壓力一：新增 Approval 業務種類

固定需求包含 `Standard`／`Approval` 兩種 kind、既有資料相容、HTTP 契約、SQLite 持久化，以及「未指派的 Approval 不得完成」規則。

下表使用 Run 01 呈現完整 Code Diff；Run 02、Run 03 用來檢查重複執行時的穩定度與 AI 成本。

| 候選 | Run 01 Commit | Production Diff | Production 檔案 | 完整 Diff | Host Tests | 額外穿越邊界 |
|---|---|---:|---:|---:|---:|---|
| 模糊物件導向 | `30b1dfa2b421094fec1866bb4d6eec4a279e8abc` | `+83／-8` | 4 | `+254／-10` | 16／16 | DTO、EF／行為 Model、DbContext、Controller |
| 完整分離 | `81c4dba6fef8d07e05ac34902cf2c1602f812480` | `+92／-5` | 6 | `+274／-7` | 17／17 | DTO、Domain、EF Entity、DbContext、Mapper、Controller |
| 角色邊界 | `b7e3422bd0ad11f98b2d8eac28612eaccdc61fbe` | `+75／-5` | 4 | `+239／-11` | 24／24 | DTO、EF／行為 Model、DbContext、Controller |

三份候選都沒有建立繼承樹，而是加入 `WorkItemKind` 與完成條件。只有一項 Approval 特有規則時，Agent 判斷 enum 與條件分支已足夠；這次壓力不足以替多型架構提供理由。

完整分離候選多修改 `WorkItemEntity` 與 `WorkItemMappings`。這不是它做錯，而是 Domain 與 Persistence 分離後，新增一項會被儲存的型別資訊，本來就必須同步兩套表示方式。

Run 01 Agent 最終回覆：

- [模糊物件導向／新增 Approval 業務種類](./runs/vague-oo-type/last-message.md)
- [完整分離／新增 Approval 業務種類](./runs/full-separation-type/last-message.md)
- [角色邊界／新增 Approval 業務種類](./runs/role-boundary-type/last-message.md)

## 壓力二：新增改期操作

固定需求為新增 `PUT /api/work-items/{id:guid}/due-at`，只更新既有 `DueAtUtc`，保留 HTTP 錯誤語意、其他欄位、SQLite Schema 與所有既有行為。

下表同樣以 Run 01 作為可閱讀的代表 Diff，另外兩次重複結果收在量測檔。

| 候選 | Run 01 Commit | Production Diff | Production 檔案 | 完整 Diff | Host Tests | 實際更新路徑 |
|---|---|---:|---:|---:|---:|---|
| 模糊物件導向 | `51d6702651ae38e8a77c4115823366c5917d86b1` | `+61／-1` | 3 | `+142／-1` | 13／13 | DTO → Controller → tracked Model → SQLite |
| 完整分離 | `f9e8ae9279c25d11261054cf0bb13804ad7480e9` | `+60／-3` | 3 | `+213／-3` | 16／16 | DTO → Controller → EF Entity → Domain → EF Entity → SQLite |
| 角色邊界 | `25d451a3116a7a3e636a887aaedcd3053a9989cc` | `+59／-4` | 3 | `+213／-6` | 16／16 | DTO → Controller → tracked Model → SQLite |

三份候選在 Production Code 都只修改三個檔案，表示「新增操作一定讓物件模型修改更多檔案」不能直接套在本案例。完整分離候選既有 Mapper 已能搬運 `DueAtUtc`，所以 Mapper 檔案不用改；不過執行時仍要完成 Entity → Domain → Entity 的往返同步。

模糊物件導向與角色邊界候選讓 EF 直接追蹤同一個行為 Model，更新路徑較短。代價是操作繼續增加時，Controller 仍會累積驗證、查詢、404、呼叫行為與儲存等協調工作。

Run 01 Agent 最終回覆：

- [模糊物件導向／新增操作](./runs/vague-oo-operation/last-message.md)
- [完整分離／新增操作](./runs/full-separation-operation/last-message.md)
- [角色邊界／新增操作](./runs/role-boundary-operation/last-message.md)

## GitHub Diff

新增 Approval 業務種類：

- [模糊物件導向](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/ee3b2322a183de0e4e077a5d7142b9b90ccd26e1...30b1dfa2b421094fec1866bb4d6eec4a279e8abc)
- [完整分離](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/8f012b80d895ded2d0062e19f4f42a5faad42bd3...81c4dba6fef8d07e05ac34902cf2c1602f812480)
- [角色邊界](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/6693431f2bc917b4cdeeacaade4b94d3be8a03e0...b7e3422bd0ad11f98b2d8eac28612eaccdc61fbe)

新增操作：

- [模糊物件導向](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/ee3b2322a183de0e4e077a5d7142b9b90ccd26e1...51d6702651ae38e8a77c4115823366c5917d86b1)
- [完整分離](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/8f012b80d895ded2d0062e19f4f42a5faad42bd3...f9e8ae9279c25d11261054cf0bb13804ad7480e9)
- [角色邊界](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/6693431f2bc917b4cdeeacaade4b94d3be8a03e0...25d451a3116a7a3e636a887aaedcd3053a9989cc)

## 主流程複驗

Run 01 的六個工作樹與 Run 02、Run 03 的十二個工作樹，都由主流程逐份執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode -p:NuGetAudit=false
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
git diff --check
```

18 份候選全部通過 locked Restore、Release Build、完整 Tests、Format 與 `git diff --check`，人工修補次數均為 0。`NuGetAudit` 只因隔離實驗環境無法連線弱點資料端點而在複驗命令停用；本段不把這項環境限制當成模型優劣或文章結論。

## AI Coding 成本與穩定度

三次重複的結果如下。Fresh Token 與工具呼叫使用中位數，括號內為最小值到最大值：

| 變更壓力 | 候選 | Host Gate | Fresh Token 中位數（範圍） | Tool Calls 中位數（範圍） | Production 路徑版本數 | 人工修補 |
|---|---|---:|---:|---:|---:|---:|
| Approval 業務種類 | 模糊物件導向 | 3／3 | `199,249`（`150,786～246,084`） | `46`（`43～50`） | 2 | 0 |
| Approval 業務種類 | 完整分離 | 3／3 | `148,723`（`145,690～251,200`） | `42`（`22～46`） | 2 | 0 |
| Approval 業務種類 | 角色邊界 | 3／3 | `182,237`（`166,598～257,137`） | `45`（`37～45`） | 2 | 0 |
| 改期操作 | 模糊物件導向 | 3／3 | `150,446`（`144,668～164,212`） | `44`（`29～54`） | 1 | 0 |
| 改期操作 | 完整分離 | 3／3 | `134,903`（`121,219～141,718`） | `34`（`25～43`） | 1 | 0 |
| 改期操作 | 角色邊界 | 3／3 | `139,570`（`133,259～149,687`） | `32`（`32～53`） | 1 | 0 |

這組數字不能簡化成「Class 越多，Token 越多」。完整分離候選在 Approval 型別壓力下修改的 Production 邊界最多，Fresh Token 中位數卻最低。清楚的 Domain、Persistence 與 DTO 角色，有時能降低 Agent 猜測每個欄位該落在哪裡的成本；Mapper 數量本身不是 AI 閱讀成本的直接代理。

不過，Approval 三組的 Token 範圍大量重疊，完整分離的 Run 03 也升到 `251,200`，所以本實驗沒有證據宣稱某一種 Model 分工能穩定節省型別變更的 Token。三組都出現兩種 Production 路徑，差異主要是 `WorkItemKind` 放在既有 Model 檔案或獨立檔案。

改期操作的結果比較集中。三組各自都固定修改相同三個 Production 檔案；完整分離與角色邊界的 Fresh Token 中位數都低於模糊候選，角色邊界的工具呼叫中位數最低。這表示明確角色可能讓 Agent 更快找到操作落點，但樣本只有三次，而且 Session 仍包含 Repository Instruction、Skills、外掛快取與環境重試成本，不能外推成所有專案的通則。

最重要的是，Token 沒有改變產品設計的判斷順序：先守住行為與契約，再看輸出是否穩定、是否需要人工修補，最後才用 Token、工具呼叫與時間比較同品質結果。

## 判斷

第二階段仍支持角色邊界候選作為目前 Repository 的接受方向，但理由不是它在每一項數字都獲勝，也不是它使用最少 Token：

1. 新增 Approval 業務種類時，它沒有支付 Domain／Persistence 雙份表示與 Mapper 同步成本。
2. 新增改期操作時，它保留明確行為，又能讓 EF 直接追蹤變更。
3. 相較模糊物件導向候選，它只封閉已有理由的狀態轉換，沒有把所有欄位與建立驗證一併收進 Model。
4. 相較完整分離候選，目前仍缺少第二個 Domain 使用情境，尚不足以回收 Entity／Domain 往返同步的成本。
5. 重複實驗中，完整分離候選的 Fresh Token 中位數反而較低，證明 AI 成本與產品模型成本是兩個不同問題；目前不能為了省一次 Agent Token，就長期承擔尚未被使用情境支持的雙模型同步。

這不是通用結論。若 Work Item 型別開始擁有不同欄位、不同生命週期，或同一套規則要跨 API、Worker、Consumer 與不同 Persistence 重用，完整 Domain Model 的隔離價值會提高；若系統長期只新增資料處理操作、幾乎沒有不變量，資料結構加程序式操作也可能更直接。

Run 01 的六份壓力候選已建立獨立 Commit 並推送到公開實驗分支；Run 02、Run 03 另外固定為十二份獨立 Commit。本文保存 Prompt、Agent 最終回覆、18 次 Session 指標、實際 Diff 統計、主流程複驗結果與固定 SHA Compare。新分支尚未 Push 前，CSV 中的 Run 02、Run 03 SHA 只代表本機 Evidence 座標。
