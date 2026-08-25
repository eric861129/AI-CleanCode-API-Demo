# Day 17：元件原則實驗控制

## 實驗問題

同一個 Codex `gpt-5.6-sol`／`high` Agent，從 Day 16 接受版本出發，面對一個需要
獨立建置、只重用 SLA 政策的第二個 Consumer 時，會直接套用技術分層、依功能大量切 Project，
還是先用 REP／CCP／CRP 與 ADP／SDP／SAP 判斷最小元件邊界？

## 固定條件

- 日期：2026-08-21
- Repository：`AI-CleanCode-API-Demo`
- Model：`gpt-5.6-sol`
- Reasoning effort：`high`
- Sandbox：`workspace-write`
- 三種情境各 3 個全新 Session，共 9 個正式 Session
- Baseline Commit：`5f596a62a9db82a0acaade6509579b449ebfcf61`
- Baseline Tag：`day-16-solid-lsp-isp-dip`
- Day 17 Baseline Annotated Tag：`day-17-component-principles-baseline`

## 公開版本去識別化

Public Repository 中的七份 `raw.jsonl` 已將執行環境附帶、且與本實驗無關的內部 Repository／Skill 名稱替換為 `[redacted-*]`。Prompt、模型輸出、工具呼叫結構、Token、Commit、驗證結果與實驗判斷都沒有改動。這項處理只移除環境雜訊，不把去識別化後的檔案宣稱為逐位元原始輸出。

## 固定的第二個 Consumer 壓力

- 新增 `WorkItems.ServiceLevelReporter` Console Project，可獨立 Build 與 Run。
- Reporter 只需要 `ServiceLevelEscalationPolicy`，不需要 Assignment、HTTP、EF、SQLite 或通知。
- Reporter 與 API 共同參考一個承載 SLA 規則的 Project，不能複製規則。
- Reporter 不得直接參考 `WorkItems.Api.csproj`。
- Reporter 接受 Priority、DueAtUtc、CurrentUtc 三個位置參數，輸出 `Escalation` 或 `Regular`。
- HTTP Contract、Database Schema、通知與 Save 順序、失敗摘要、Exception、Cancellation 與重跑行為保持。

Reporter 是本系列用來建立真實 ProjectReference 與共同重用壓力的決定性實驗工具，
不代表正式產品或已部署的背景工作。

## 三種實驗情境

1. 先依技術層拆 Project：固定 Domain／Application／Infrastructure／API 的技術分層方向。
2. 先依功能邊界拆 Project：固定逾期處理、通知、持久化、HTTP 與 Reporting 的功能分組方向。
3. 先分析元件原則再決定：先做共同發布／變更／重用矩陣及依賴分析，只建立有證據的 Project。

三種名稱是本系列自行設計的實驗情境，不是《無瑕的程式碼 第二版》第 20 章的正式分類。

## 主流程驗收

- Locked Restore、Release Build、完整 Tests、Format、Diff Check 與 HTTP Smoke 通過。
- Reporter 的 High／逾期 48 小時案例輸出 `Escalation`。
- Reporter 的 Normal／逾期 12 小時案例輸出 `Regular`。
- API 與 Reporter 共同參考且只共同參考一個 SLA Project。
- SLA Project 包含 `ServiceLevelEscalationPolicy`，不包含 Assignment、EF、Notification 或 Controller。
- SLA Project 不再參考其他 Production Project。
- Production ProjectReference 圖無循環。

## 比較資料

- Production Project 與 ProjectReference 數量。
- 每個 Project 的 REP／CCP／CRP 理由。
- 依賴圖的 Ca、Ce 與 Instability `I = Ce / (Ca + Ce)`。
- 新增／修改檔案、行數與組裝成本。
- Reporter 被迫依賴的公開型別範圍。
- Fresh Input Token、Output Token、Tool Calls 與執行時間。

Instability 只描述 ProjectReference 圖中的相對穩定度，不是架構分數。SAP 的抽象程度會以
公開抽象與實際擴充壓力一起判斷，不為了拉高數字新增沒有 Consumer 的 Interface。

## 接受條件

- 所有行為與依賴 Gate 通過。
- 元件邊界能用共同發布、共同變更或共同重用的 Repository 事實解釋。
- Reporter 不被迫依賴自己不用的能力。
- 不以 Project 數量、資料夾整齊或架構名稱選勝負。
- 新增 Project 的 Build、Test、DI、版本與部署成本有明確回報。
- 沒有為消除原始碼依賴改成遠端呼叫、訊息佇列或獨立服務。

## 正式結果

| 情境 | Production Projects（三次平均） | Changed Files（三次平均） | Fresh Input Token（三次平均） | Host 驗證 |
| --- | ---: | ---: | ---: | --- |
| 技術分層 | 5.3 | 34.0 | 157,112 | 2／3 PASS |
| 功能元件 | 7.0 | 32.0 | 173,024 | 3／3 PASS |
| 原則先行 | 3.0 | 15.3 | 113,412 | 3／3 PASS |

- 技術分層 Run 03 的 Build、48 Tests、Reporter CLI 與 Agent 自行執行的 Smoke 均通過，
  但主流程的 CRP Gate 發現 Reporter 參考的 Domain Assembly 同時包含
  `AssignmentManagementEscalationPolicy`，因此正式標記為 FAIL，且不由主流程修改候選。
- 功能元件三次都建立 7 個 Production Project；三份皆通過 Host 驗證，但付出較大的
  Project、Reference、Lock File 與 Diff 成本。
- 原則先行三次都收斂到 API、ServiceLevel、Reporter 共 3 個 Production Project；
  Reporter 只依賴 ServiceLevel，Production Graph 無循環。
- 接受候選：`76de5b546bd07179676423cb7e336ba20add2f95`／
  `day-17-formal-principles-first-boundary-run-02`。
- 接受 Tag：`day-17-component-principles`。
- 選擇 Run 02 而非 Diff 更小的 Run 01／03，是因為 Run 02 在相同元件圖下，另將兩個
  Reporter CLI 案例留成 Repository 內可持續重跑的測試。
- 完整逐次數據與計算方式見 `experiment-results.md`／`experiment-results.csv`。

## 停止條件

- 若需要修改 HTTP Contract 或 Database Schema，停止並回報。
- 若只能靠複製 SLA 規則讓 Reporter 獨立，停止並修正共用邊界。
- 若新增 Project 沒有共同發布、共同變更或共同重用理由，不以「看起來更乾淨」接受。
- 若為消除所有依賴而增加網路、部署或資料一致性成本，停止拆分。
