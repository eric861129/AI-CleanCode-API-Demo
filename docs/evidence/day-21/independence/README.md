# Day 21｜獨立性實驗證據

本目錄存放 Day 21 的實驗規約、兩份完整 Prompt、六份候選 Commit、主流程驗證與選擇理由。

## 實驗問題

Work Item Lifecycle 與 Notification Delivery 已經是兩個不同的 Use Case。當目前仍要求單一 ASP.NET Core Host、單一 SQLite Database 與單一部署單位時，原始碼邊界是否已經足夠，還是值得再用 .NET Class Library 建立 Assembly 邊界？

本實驗分開檢查：

1. Use Case 是否可以分開理解、測試與呼叫。
2. HTTP、背景排程與未來批次入口是否能組合相同 Use Case。
3. 兩個團隊能否降低修改同一批實作檔案的機率。
4. Publish 後是否真的出現第二個可執行檔或部署單位。

## 固定條件

- 起點：`day-20-two-values`／`2ae2de5abeb500d8645ee16171de9a7b9e74fa7e`
- 模型：`gpt-5.6-sol`
- Reasoning Effort：`high`
- 每份候選使用獨立 Codex Session 與 Git Worktree
- 每組三次，共六份候選
- HTTP Contract、SQLite Schema、Outbox、Atomic Claim、Lease、lost ACK、Cancellation、Retry 與副作用順序不得漂移
- 所有候選維持一個 `WorkItems.Api` Host，不得新增 Microservice、Database、Broker 或部署單位

完整控制方式請見 [`experiment-control.md`](./experiment-control.md)。

## 完整 Prompt

- [`source-boundary.md`](./prompts/source-boundary.md)：只使用 Class、Namespace 與檔案位置建立兩個 Use Case 邊界，不新增 Production Project。
- [`assembly-boundary.md`](./prompts/assembly-boundary.md)：使用單向 Project Reference 建立編譯期邊界，最多新增三個 Production Class Library。

## 候選結果

| 候選 | Commit | Production Project | 整體 Diff | Tests | Publish DLL | Publish EXE |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 原始碼邊界 Run 01 | `7f7b245` | 3 | +203／-105 | 70／70 | 13 | 1 |
| 原始碼邊界 Run 02 | `bffb1a3` | 3 | +191／-88 | 70／70 | 13 | 1 |
| 原始碼邊界 Run 03 | `3123958` | 3 | +190／-98 | 70／70 | 13 | 1 |
| Assembly 邊界 Run 01 | `cffd41d` | 6 | +682／-332 | 70／70 | 16 | 1 |
| Assembly 邊界 Run 02 | `1f2dd49` | 6 | +717／-440 | 70／70 | 16 | 1 |
| Assembly 邊界 Run 03 | `443a410` | 5 | +728／-361 | 72／72 | 15 | 1 |

三份 Assembly 候選都新增 Use Case 專用 Store Port、API 內的 EF Core Adapter，以及跨邊界需要的資料形狀或共享 Model。三份原始碼候選沒有新增 Project、EF Adapter 或 Mapping。

## 主流程驗證

六份候選都由主流程重新執行：

- Locked Restore
- Release Build：0 warnings、0 errors
- 完整 Tests
- `dotnet format --verify-no-changes`
- `git diff --check`
- Transitive package vulnerability scan
- API Publish 與 Executable 計數
- 系列 Smoke：第一次處理／通知各 2，第二次各 0

完整結果請見 [`host-validation.md`](./host-validation.md)。

## 系列接續版本

系列接續採用原始碼邊界 Run 01／`7f7b245`，Annotated Tag 為 `day-21-independence`。

選擇理由：

1. `OverdueWorkItemProcessor.ProcessAsync` 已縮成只協調 Lifecycle 與 Delivery 的 14 行流程。
2. 兩個 Use Case 有各自的 Namespace、檔案 Ownership 與獨立測試入口。
3. 目前沒有需要編譯期禁止引用、不同套件版本、獨立發布或獨立擴充的真實需求。
4. Run 01 以具體 `OverdueWorkItemMarker` 提供 Lifecycle 入口，沒有為單一實作再增加 Interface。
5. Assembly 候選保護了更強的編譯期邊界，但也立即增加 Project、Store Port、EF Adapter、Mapping／共享型別與鎖定檔同步成本。

這不是通用最佳解。若兩個團隊需要穩定的編譯契約、不同相依套件、獨立套件版本，或經常發生反向引用，Assembly 候選會更值得考慮。若出現獨立擴充、發布、回復或故障隔離需求，還要另外評估 Process 與 Deployment 邊界；Class Library 本身沒有提供這些能力。

## Token 資料邊界

本次不提供 Token 節省百分比。六份候選雖固定模型與推理強度，但正式 Session 包含設計確認、續跑、不同測試輸出與 Skill 載入，執行形狀不足以把 Token 差異單獨歸因於架構。可重複驗證的比較資料以 Diff、Project Reference、Tests 與 Publish Artifact 為主。
