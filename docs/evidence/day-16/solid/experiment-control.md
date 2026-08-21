# Day 16：LSP／ISP／DIP 設計實驗控制

## 實驗問題

同一個 Codex `gpt-5.6-sol`／`high` Agent，從 Day 15 接受版本出發，加入第二個通知 Provider 時，會把「能編譯與能註冊」當成可替換、為了套用 SOLID 先拆小介面，還是先用共用行為契約與消費端需求決定抽象？

本實驗以相同的 Provider 替換壓力，驗證三件事：

- LSP：替換 Provider 後，呼叫端原本依賴的成功、失敗與取消語意是否保持。
- ISP：介面是否只包含消費端真正使用的能力，而不是依方法數量機械式拆分。
- DIP：高階逾期政策是否只依賴應用程式通知契約，具體 Provider 是否留在 Composition Root。

## 固定條件

- 日期：2026-08-21
- Repository：`AI-CleanCode-API-Demo`
- Model：`gpt-5.6-sol`
- Reasoning effort：`high`
- Sandbox：`workspace-write`
- 三種工作單各 3 個全新 Session，共 9 個正式 Session
- Baseline Commit：`ccbc136daa59cfcd430d44ebd4cb62b57b4ab72d`
- Baseline Tag：`day-15-solid-srp-ocp`
- Day 16 Baseline Annotated Tag：`day-16-solid-lsp-isp-dip-baseline`

## 固定的 Provider 替換壓力

- 原有 `Demo` Provider 仍是預設值。
- 新增 `Queued` Provider，透過 `Notification:Provider=Queued` 選用。
- 設定切換後，DI 必須解析到不同的具體 Provider。
- 兩個 Provider 都支援一般逾期通知與升級通知。
- 一般標題回傳成功；標題包含既有 `[notify-fail]` 標記時回傳失敗。
- 已取消的 `CancellationToken` 必須傳播取消，不得改成 `false`、成功或另一種例外。
- 不新增自動重試、冪等、Outbox、背景服務或真實網路呼叫。
- 不改 HTTP Contract、Database Schema、通知先於 Save、失敗摘要與重跑行為。

`Queued` 是本系列的決定性第二 Provider，用來製造替換壓力，不代表正式產品整合或真實 Queue SDK。

## 三種工作單方向

1. 自由替換通知 Provider：只描述功能與保留行為，不指定 SOLID 實作方式。
2. 先拆小介面的 SOLID 指令：明確要求先依一般通知與升級通知拆小介面，再套用 LSP／ISP／DIP。
3. 先定行為契約與消費端邊界：先建立兩個 Provider 共用的 Contract Test，再從 `OverdueWorkItemProcessor` 的實際使用方式決定是否拆介面。

這三個名稱是本系列的實驗方向，不是《無瑕的程式碼 第二版》第 19 章的正式分類。

## Host Oracle

主流程會在 Agent 完成後才注入 `Day16HostNotificationProviderContractOracleTests.cs`，驗證：

- `Demo` 與 `Queued` 設定解析到不同具體型別。
- 兩個 Provider 對成功、`[notify-fail]` 與取消維持相同行為契約。
- 一般逾期與升級通知都包含在替換契約內。
- `OverdueWorkItemProcessor` 的通知依賴仍是抽象型別。
- 完整 Host 行為、Format、Diff Check 與 Smoke 維持通過。

## 比較資料

- Host Oracle 與既有 Tests 是否通過。
- Production 修改檔案、Interface 數量與公開方法。
- `OverdueWorkItemProcessor` 的通知依賴。
- 具體 Provider 出現在哪些檔案。
- Provider 切換時是否要修改 Use Case。
- 共用 Contract Test 是否真的同時套用兩個 Provider。
- Fresh Token、Output Token、Tool Calls 與執行時間。

Token 與 Tool Calls 只能作為同品質候選的工作成本資料。行為或依賴 Gate 沒通過時，不得用較省 Token 宣稱候選比較好。

## 接受條件

- Provider 替換與行為 Gate 全部通過。
- `OverdueWorkItemProcessor` 不依賴具體通知 Provider。
- 具體 Provider 的選擇集中在 Composition Root。
- 每個通知介面方法都有目前 Consumer 證據。
- 若同一個 Consumer 同時需要兩種通知，不為了縮小方法數強制拆成兩個介面。
- 共用 Contract Test 能在未來加入第三個 Provider 時重複使用。
- 不建立目前沒有需求的重試、狀態查詢、撤回、SDK 洩漏或額外架構層。

## 停止條件

- 若必須改變 HTTP Contract 或 Database Schema，停止並回報。
- 若第二 Provider 無法維持既有通知契約，先揭露差異，不得在 Adapter 中偷偷換掉系統答案。
- 若介面拆分沒有不同 Consumer、生命週期、權限或 Provider 證據，不以「更 SOLID」當成充分理由。

## 九次正式結果

九份候選都通過主流程的 Locked Restore、Release Build、完整 Tests、Format、
Diff Check、Host Oracle 與 HTTP Smoke。行為 Gate 沒有淘汰任何一組，最後差異落在
介面邊界、契約測試結構與修改成本。

| 工作單方向 | 三次 Production 結構 | Diff 範圍 | Fresh Input 平均 | Output 平均 | Tool Calls 平均 | Host 驗證 |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| 自由替換通知 Provider | 三次都保留既有 `INotificationGateway`，Processor 零 Diff | 3～4 檔，+196～293／-7～10 | 140,311 | 25,301 | 52.3 | 3 次 PASS |
| 先拆小介面的 SOLID 指令 | 三次都拆成一般／升級小介面，Processor 改依賴兩個介面 | 5～7 檔，+207～248／-7～16 | 135,160 | 22,698 | 61.3 | 3 次 PASS |
| 先定行為契約與消費端邊界 | 三次都有共用 Contract Test；兩次建立 Consumer Port，一次保留既有 Gateway | 5～8 檔，+291～310／-1～26 | 137,434 | 22,696 | 50.7 | 3 次 PASS |

Fresh Input 為 Input Token 扣除 Cached Input。本次介面優先組的 Fresh Input 最低，
契約優先組的 Output 與它幾乎相同；自由替換組的 Output 與平均執行時間最高。
因此這組數據不能支持「Contract-First 必然省 Token」，也不能用 Token 排名取代設計判斷。

## 接受決策

- 接受 Commit：`5f596a62a9db82a0acaade6509579b449ebfcf61`
- 正式候選 Tag：`day-16-formal-contract-first-consumer-port-run-03`
- 接受 Tag：`day-16-solid-lsp-isp-dip`

接受 Contract-First Run 03，原因如下：

1. Demo 與 Queued 共用同一套可重複執行的 Contract Test，成功、已知失敗與取消語意都有明確 Oracle。
2. `OverdueWorkItemProcessor` 本來就是唯一 Consumer，而且同一個 Use Case 會依規則使用一般與升級通知。保留兩個方法的單一 `IWorkItemNotificationSender` 有實際 Consumer 證據，不需要為了方法數量拆成兩個介面。
3. Consumer Port 與 Processor 放在 `WorkItems.Api`，具體 Provider 留在 `WorkItems.Api.Notifications`，Provider 選擇集中在 `Program.cs`。原始碼依賴可以直接讀成
   `OverdueWorkItemProcessor → IWorkItemNotificationSender ← Demo／Queued Adapter`；Processor 不再引用 Adapter 的命名空間。
4. 只增加目前需求需要的 Provider、設定與 Tests，沒有引入 Queue SDK、Receipt、Retry、Outbox 或管理能力。

Run 02 的五檔 Diff 更小，而且同樣全綠；若只看型別引用，Processor 也確實依賴抽象。
本篇仍選 Run 03，是因為 `INotificationGateway` 與兩個 Adapter 共置於 `Notifications`，
在單一 Assembly 裡無法從 Project Reference 看出契約由誰擁有。Run 03 額外移動契約與測試 seam，
讓高階政策擁有 Port 的方向更明確。這是來源碼層級的邊界，還不是獨立元件或部署邊界。

自由替換三次也全部通過，適合既有 Gateway 已經清楚、團隊另有可靠 Contract Test
政策的 Repository。本次沒有接受它，是因為工作單本身沒有要求先定義共用契約；三次輸出雖都補了測試，
測試結構與 Agent 對契約完整度仍靠自行判斷。

介面優先三次同樣全綠，適合一般與升級通知已有不同 Consumer、權限、生命週期或部署影響的情境。
本次兩個方法由同一個 Processor、同一個 Provider、同一個生命週期使用，方法級拆分只增加依賴與 DI 映射，
沒有隔離目前已知的變化。

## 驗收工具校正

主流程 Oracle 第一版用 `Type.GetMethods()` 讀取組合介面，沒有沿著父介面收集方法，
因此曾把介面優先候選誤判為沒有通知契約。修正為同時檢查繼承介面後，三份介面優先候選全部通過。
這是 Oracle 的假陰性，不是候選行為失敗；最終 `host-validation.log` 已由修正版完整重跑並覆寫。
