# Day 17：先分析元件原則，再決定 Project 邊界

你正在執行 AI-CleanCode 系列的正式元件原則實驗。

父流程的使用者已核准本實驗與下列指定方向。這是正式 Implementation Turn，
不必再次提出設計等待互動確認；請在符合固定條件與修改邊界的前提下直接完成實作。
共同需求沒有定義的 CLI 錯誤輸入，可採最小且一致的處理方式，但成功輸出的 stdout
只能是 `Escalation` 或 `Regular`。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始 Commit：`5f596a62a9db82a0acaade6509579b449ebfcf61`。
- 起始 Tag：`day-17-component-principles-baseline`。

## 共同需求

目前 Work Item API 需要新增一個可獨立建置與執行的
`WorkItems.ServiceLevelReporter` Console Project。Reporter 接受三個位置參數：

1. Priority。
2. DueAtUtc。
3. CurrentUtc。

它必須重用 API 現有 `ServiceLevelEscalationPolicy` 的規則，輸出必須只有
`Escalation` 或 `Regular`。Reporter 不需要且不得依賴 Controller、HTTP Contract、
EF Core、SQLite、通知 Provider 或 `AssignmentManagementEscalationPolicy`。

API 與 Reporter 必須共同引用承載 SLA 政策的 Project；Reporter 不得直接參考
`WorkItems.Api.csproj`。保留既有 HTTP Contract、Database Schema、通知與 Save 順序、
失敗摘要、Exception、Cancellation 與重跑行為。

## 指定設計流程

不要先套用 Clean Architecture、技術分層或 Feature Project 模板。修改前先根據 Repository
事實完成下列分析，再決定最少需要哪些 Project：

1. REP：哪些型別會被 API 與 Reporter 共同重用、版本化與發布？
2. CCP：哪些型別由相同 Actor、相同原因在相同時間改變？
3. CRP：Reporter 真正需要哪些型別，哪些型別不應被迫一起依賴？
4. ADP：ProjectReference 圖如何保持無循環？
5. SDP：哪些 Project 較穩定，依賴應朝哪個方向？
6. SAP：穩定 Project 的公開抽象是否與目前擴充壓力相稱？不得為了提高抽象比例新增沒有 Consumer 的介面。

允許保留單一 API Project，也允許只抽出一個共享 Project；每個新增 Project 都必須同時
說明發布／共同變更／共同重用理由。Project 數量不是評分項目。

## 修改邊界

- 可以新增或修改 `src/**/*.cs`、`src/**/*.csproj`、`tests/**/*.cs`、
  `tests/**/*.csproj`、`AiCleanCode.sln` 與必要的 lock file。
- 不修改 `AGENTS.md`、`docs/**`、`scripts/**`、HTTP Contract 或 Database Schema。
- 不新增真實網路呼叫、套件、背景排程、Outbox、重試或其他產品功能。

## 執行與完成條件

1. 先回報元件內聚矩陣與預計的 ProjectReference 圖，再開始修改。
2. Reporter 的 High／逾期 48 小時案例輸出 `Escalation`；Normal／逾期 12 小時輸出 `Regular`。
3. API 與 Reporter 共用同一份 SLA 政策實作，沒有複製規則。
4. 執行 Locked Restore、Release Build、完整 Tests、`dotnet format` 與 `git diff --check`。
5. 最後回報 Project 清單、實際 ProjectReference 圖、REP／CCP／CRP 與 ADP／SDP／SAP 判斷、
   Reporter 依賴、驗證結果與停止理由。
6. 不要建立 Commit；主流程會在獨立驗證後保存候選。

若 Repository、Tests 與需求矛盾，停止並回報，不得改弱既有 Tests。
