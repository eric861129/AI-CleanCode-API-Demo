# Policy Inventory：22 份 Repository Policy 的搬移判斷

## 盤點方法

本次掃描 Day 5～Day 29 正文，擷取標題以 `Policy` 結尾的 Markdown Code Block。盤點得到 22 份 Policy、390 行內容與 262 條以 `-` 開頭的條列規則。

「進入 Skill」不表示整段複製。表中的「改寫後合併」代表只保留可重複的判斷流程、必要輸入、停止條件與輸出要求；專案事實仍要留在 Repository Context。

## 完整清單

| Day | 原 Policy | 預定 Reference | 搬移判斷 | 必須留在 Repository 的 Context 範例 |
| --- | --- | --- | --- | --- |
| 5 | Naming Policy | `code-readability.md` | 改寫後合併 | 領域詞彙、公開契約名稱、C# 與 JSON 命名慣例。 |
| 6 | Comment Policy | `code-readability.md` | 改寫後合併 | Controller XML 註解、OpenAPI 文件與版權標頭要求。 |
| 7 | Function Structure Policy | `code-readability.md` | 與函式啟發式原則去重後合併 | 現有分層、團隊偏好的閱讀方式與已知下一次變更。 |
| 8 | Function Heuristics Handoff Policy | `code-readability.md` | 與函式結構去重後合併 | API、Queue、排程與既有呼叫者的實際契約。 |
| 9 | Cleaning Cycle Policy | `testing-and-change-safety.md` | 與測試節奏規則去重後合併 | Build、Test、Format 指令與 Repository 的快速 Gate。 |
| 10 | Model Role Policy | `code-readability.md` | 改寫後合併 | DTO、EF Entity、Domain Model 的現況與 Provider 限制。 |
| 11 | Class Cohesion Policy | `code-readability.md` | 改寫後合併 | 類別目前的 Actor、修改原因與專案規模。 |
| 12 | Testing Discipline Policy | `testing-and-change-safety.md` | 與 Clean Test、Cleaning Cycle 去重後合併 | 測試框架、可靠 Oracle、執行時間與高風險功能清單。 |
| 13 | Clean Test Policy | `testing-and-change-safety.md` | 與測試紀律去重後合併 | 測試命名、Fixture、資料建置與 Acceptance／E2E 邊界。 |
| 14 | Simple Design Policy | `design-and-dependency-boundaries.md` | 與持續設計去重後合併 | 目前需求、已知下一次變更與允許增加的抽象。 |
| 15 | SOLID Change Boundary Policy | `design-and-dependency-boundaries.md` | 改寫後合併 | 真正的變更軸、Actor、Provider 與公開契約。 |
| 16 | Provider Contract Policy | `design-and-dependency-boundaries.md` | 與元件、架構與邊界規則整併 | Provider 能力、錯誤語意、Delivery Guarantee 與取消行為。 |
| 17 | Component Boundary Policy | `design-and-dependency-boundaries.md` | 與架構邊界規則整併 | Consumer、發布節奏、Owner、Build 與 Deployment 拓樸。 |
| 18 | Continuous Design Policy | `design-and-dependency-boundaries.md` | 與簡單設計去重後合併 | 目前變更壓力、技術債與可接受的遷移成本。 |
| 19 | Concurrency Failure-Window Policy | `design-and-dependency-boundaries.md` | 改寫後合併 | Database Provider、Isolation、外部冪等能力與部署拓樸。 |
| 21 | Architecture Independence Policy | `design-and-dependency-boundaries.md` | 與 Clean Boundary、Dependency Rule 整併 | Use Case、Framework、UI、Database 的實際邊界。 |
| 23 | Clean Boundary Policy | `design-and-dependency-boundaries.md` | 與 Provider、Architecture 規則整併 | 第三方 SDK、Adapter、Port、資料轉換與替換壓力。 |
| 24 | Dependency Rule Policy | `design-and-dependency-boundaries.md` | 與架構邊界規則整併 | Assembly、Namespace、型別與 Architecture Test 的實際對象。 |
| 25 | Harm Review Policy | `testing-and-change-safety.md` | 與變更安全及輸出契約整併 | 正式流量、資料、通知、權限與不可逆變更的風險。 |
| 27 | Small-Cycle and Continuous-Improvement Policy | `testing-and-change-safety.md` | 與 Cleaning Cycle 去重後合併 | Checkpoint 尺寸、測試速度、分支策略與復原方式。 |
| 28 | Multi-Agent Collaboration Policy | `collaboration-and-estimation.md` | 改寫後合併 | 實際 Owner、模組、CODEOWNERS、Ruleset 與合併流程。 |
| 29 | Estimation Policy | `collaboration-and-estimation.md` | 改寫後合併 | 團隊 Capacity、歷史案例、外部依賴與承諾權責。 |

## 預定模組

| Reference | 納入的 Policy 數 | 負責的問題 |
| --- | ---: | --- |
| `code-readability.md` | 6 | 名稱、註解、函式、Model 與類別如何表達責任。 |
| `testing-and-change-safety.md` | 5 | 如何選測試節奏、維持 Oracle、縮小失敗範圍並檢查傷害。 |
| `design-and-dependency-boundaries.md` | 9 | 如何依變更壓力決定抽象、元件、並行與架構邊界。 |
| `collaboration-and-estimation.md` | 2 | 如何分工、交接、估算、保留未知與承諾責任。 |

另外規劃 `repository-context-template.md` 與 `review-output-contract.md` 兩份支援文件。它們不是第 23、24 份 Policy，而是讓所有模組取得 Context、回報判斷與停止原因的共用格式。

## 反方 Review 找到的重複群組

### 函式結構與函式啟發式原則

兩份 Policy 都在處理抽象層次、拆分成本、跳轉與下一次改動。若逐段搬入 Skill，Agent 可能在同一個函式上重複執行相似檢查。Skill 應提供一條函式設計流程，再依參數、CQS、DRY、例外與副作用載入細項。

### 測試紀律、整潔測試、清理週期與小週期

四份 Policy 反覆要求有效 Red、行為 Gate、短回饋、失敗復原與原始輸出。共同流程可以合併；TDD、TCR、Acceptance Test、Mutation Testing 等方法則保留選擇條件，不能被寫成每次都要全部執行。

### 簡單設計與持續設計

兩者都要求讓目前需求成立，同時避免替假想未來付出過多成本。Skill 應要求 Agent 列出目前變更壓力與第二個具體使用情境，不能直接指定「越少類別越好」或「先抽象比較安全」。

### Provider、Component、Architecture、Clean Boundary 與 Dependency Rule

這組規則共同處理契約、依賴方向與外部技術隔離，但作用尺度不同。入口要先判斷問題位於 Provider 行為、元件發布、Use Case 邊界或 Assembly 依賴，再載入對應段落，避免所有架構任務都被導向拆 Project。

## 不得搬入 Skill 的 Repository Context

- `WorkItem` 狀態、路由、DTO 與通知契約。
- C# 的 PascalCase、camelCase 與 JSON 命名格式是否為本專案標準。
- Controller Action 是否必須補 XML 註解，以及 OpenAPI 的生成方式。
- EF Core、`DbContext`、SQLite 或其他 Database Provider 的實際能力。
- Build、Test、Format、Coverage、Mutation 與 Architecture Test 的指令。
- Project、Namespace、Assembly、Owner、發布節奏、Deployment 與外部 Provider 拓樸。
- 歷史案例、團隊 Capacity、CODEOWNERS、Ruleset 與承諾權責。

這些資訊可以被 `repository-context-template.md` 要求，卻不能由 Skill 預設答案。

## 必須拒絕或改寫的絕對規則

以下寫法不進入 Skill：

- 所有函式一律採 Stepdown。
- 類別或 Project 超過固定行數就一定拆分。
- 所有需求一律使用 TDD 或 TCR。
- 發生外部副作用就一律採 Outbox。
- 套用 Clean Code 或 Skill 就一定節省 Token。

可重用的是「先取得哪些 Context、如何比較方案、何時停止、最後回報什麼」，不是跨專案都相同的答案。
