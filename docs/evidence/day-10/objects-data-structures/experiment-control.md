# Day 10 物件與資料結構實驗

## 實驗目的

比較同一個 Codex GPT-5.6 Sol（high）、同一個起始 Commit 與同一組外部契約，在三種 User 指示下，AI Agent 會把 `WorkItem` 的行為、EF Core Persistence 與 HTTP DTO 分到哪裡。

本次不以「類別是不是 `record`」、「屬性是不是 `private set`」或「資料夾數量」直接判定好壞。比較重點是：模型角色、合法狀態、EF 查詢與追蹤、Mapping 同步點，以及下一次修改需要跨越多少邊界。

## 固定條件

- 起始 Commit：`995449b5617fb0606cf9554eaf46707ba53ef401`
- 基準 Annotated Tag：`day-10-objects-data-structures-baseline`
- Codex CLI：`0.145.0`
- 模型：Codex GPT-5.6 Sol
- Reasoning Effort：`high`
- Route、HTTP Method、Status Code、Response JSON、驗證訊息與 SQLite Schema 不得改變。
- 建立、指派、完成、逾期、重跑通知、通知失敗、Exception、Cancellation 與儲存順序不得改變。
- 不得新增套件、Migration、Service、Repository、Provider 或 Outbox。

完整工作單：

- [模糊物件導向 Prompt](./prompts/vague-oo.md)
- [完整 Domain／Persistence／DTO 分離 Prompt](./prompts/full-separation.md)
- [角色邊界 Prompt](./prompts/role-boundary.md)

第一階段產生模型候選後，另以相同的新增型別與新增操作需求做第二階段壓力測試：[查看新增型別／新增操作實驗](./pressure-tests/experiment-control.md)。

## 三份 Agent 輸出

| User 指示 | Session | 候選 Commit／Tag | Diff | 新增測試後總數 |
|---|---|---|---:|---:|
| 只要求「讓 `WorkItem` 更物件導向」 | `01a01868-3ce0-7e60-802f-3199f4aff0b4` | `ee3b2322a183de0e4e077a5d7142b9b90ccd26e1`／`day-10-vague-oo-run-01` | `+219／-50` | 10 |
| 明確要求 Domain Object、EF Entity、DTO 完整分離 | `01a01868-4823-73d3-8b30-66e8c5d137d0` | `8f012b80d895ded2d0062e19f4f42a5faad42bd3`／`day-10-full-separation-run-01` | `+377／-62` | 12 |
| 先限制角色，再只封裝已有狀態轉換 | `01a01868-3cca-7922-8a47-c4c7cb5cdae6` | `6693431f2bc917b4cdeeacaade4b94d3be8a03e0`／`day-10-role-boundary-run-01` | `+136／-25` | 12 |

Agent 最終回覆：

- [模糊物件導向候選](./runs/vague-oo-run-01/last-message.md)
- [完整分離候選](./runs/full-separation-run-01/last-message.md)
- [角色邊界候選](./runs/role-boundary-run-01/last-message.md)

原始 Codex JSONL 未上傳；它包含本機路徑與 Runner 診斷。公開 Evidence 保留完整 Prompt、Agent 最終回覆、Commit、Tag、Diff、主流程驗證與人工決策。

## 候選一：模糊物件導向

Agent 將既有 EF Model 擴成 140 行的行為物件：

- 七個屬性全部改為 `private set`。
- 新增私有建構子與 `Create` Factory。
- 把 HTTP 層已有的 Title、Priority 與 Due Date 驗證再放進 `WorkItem.Create`。
- 新增 `AssignTo`、`Complete`、`MarkOverdue`。
- 保留同一個 EF Entity，不新增 Mapper 或第二個 Domain Model。

這份候選能運作，也能阻止外部任意寫入全部欄位；代價是模糊指示讓 Agent 同時處理「建立驗證」、「字串整理」、「持久化建構」與「狀態轉換」。其中部分規則仍必須留在 Controller，以維持既有 HTTP 驗證訊息，因此形成兩層防線。

## 候選二：完整分離

Agent 依工作單建立三種角色：

- `Domain.WorkItem`：保存領域資料與 `Assign`、`Complete`、`MarkOverdue`。
- `Data.WorkItemEntity`：供 EF Core 映射與 Change Tracking。
- 既有 Request／Response DTO：維持 HTTP 契約。

另新增 `WorkItemMappings`，包含 Persistence → Domain、Domain → 新 Persistence、Domain → tracked Persistence、Domain → Response 四個 Mapping 方法。Production Code 有 10 個 Mapping 呼叫點，建立、指派、完成與逾期各有同步點。

這份候選的隔離最完整，但目前 Repository 只有同一組 HTTP 與 EF 使用情境，也沒有需要獨立保護的複雜不變量。新增欄位時，Domain、Persistence、DTO、EF 設定、Mapping 與測試都可能需要同步；本案例尚未出現足以抵銷這項成本的第二個 Domain 使用情境。

## 候選三：角色邊界

Agent 保留既有 `WorkItem` 作為 EF Tracked Model，Request／Response DTO 也維持獨立，只收回目前已有的狀態寫入：

- `Status` 與 `Assignee` 改成 `private set`。
- 指派改走 `AssignTo`。
- 完成改走 `Complete`。
- 逾期改走 `MarkOverdue`，並用回傳值保留 `ProcessedCount` 語意。
- EF `Where` 仍以可翻譯的屬性運算式篩選，不把任意物件方法塞進查詢。
- 沒有新增第二個 Domain Entity、雙向 Mapper 或 Production 架構層。

這不是完整 Domain Model，而是符合目前證據的混合角色：資料欄位仍供 EF 與查詢使用，已存在的狀態轉換則由物件方法表達。

`MarkOverdue()` 只處理目前流程已有的寫入判斷；排除 `Completed` 的前置條件仍由資料庫查詢負責。若未來新增第二個呼叫入口，必須重新判斷這項限制是否應升級為物件本身的不變量。

## 主流程重新驗證

三份 Agent 輸出完成後，主流程在正常 Host 環境逐份重新執行相同 Gate。Smoke 使用不同連接埠並逐份執行，避免平行 API Process 互相污染結果。

| Gate | 模糊物件導向 | 完整分離 | 角色邊界 |
|---|---:|---:|---:|
| Locked Restore | 通過 | 通過 | 通過 |
| Release Build | 0 warnings／0 errors | 0 warnings／0 errors | 0 warnings／0 errors |
| 完整 Tests | 10／10 | 12／12 | 12／12 |
| Format | 通過 | 通過 | 通過 |
| HTTP Smoke | 首次處理 2、重跑處理 0、兩次通知皆為 2 | 相同 | 相同 |
| NuGet Vulnerability Check | 未發現已知弱點套件 | 未發現已知弱點套件 | 未發現已知弱點套件 |
| `git diff --check` | 通過 | 通過 | 通過 |

三份候選都能執行，API JSON 與 SQLite Schema 也沒有改變。因此人工決策不能只看綠燈數量。

## 人工決策

接受角色邊界候選，導覽 Annotated Tag 為 `day-10-objects-data-structures`。

理由：

1. Request／Response DTO 與 EF Model 的角色已經分開，沒有直接把 EF Entity 當成 HTTP Contract。
2. `Status` 與 `Assignee` 的現有寫入有可命名行為，適合收回物件；Title、Priority 與時間目前沒有獨立狀態規則，不必一起封閉。
3. EF 查詢仍由屬性運算式翻譯到資料庫端，沒有為了物件導向把整張表載入記憶體。
4. 完整 Domain／Persistence 分離雖然合法，但現階段多出四個 Mapping 方法與四個寫入同步點，隔離收益尚不足以抵銷成本。
5. 模糊 Prompt 產生的候選也能運作，但同時擴張建立驗證與持久化邊界，修改面積超過這次已有證據支持的責任。

這個選擇只適用目前 Work Item API。若之後出現多個入口、複雜不變量、獨立生命週期或 Persistence 替換需求，完整 Domain Model 的收益會重新增加，屆時應重新評估。

## GitHub Diff

- [模糊物件導向候選](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-10-objects-data-structures-baseline...day-10-vague-oo-run-01)
- [完整 Domain／Persistence／DTO 分離](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-10-objects-data-structures-baseline...day-10-full-separation-run-01)
- [角色邊界候選](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-10-objects-data-structures-baseline...day-10-role-boundary-run-01)
- [Day 10 最終接受版本](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/day-10-objects-data-structures-baseline...day-10-objects-data-structures)

## 技術資料

- [EF Core：Entity Types](https://learn.microsoft.com/en-us/ef/core/modeling/entity-types)
- [EF Core：Entity Type Constructors](https://learn.microsoft.com/en-us/ef/core/modeling/constructors)
- [EF Core：Client vs. Server Evaluation](https://learn.microsoft.com/en-us/ef/core/querying/client-eval)
- [ASP.NET Core Web API 與 DTO 範例](https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-web-api)
