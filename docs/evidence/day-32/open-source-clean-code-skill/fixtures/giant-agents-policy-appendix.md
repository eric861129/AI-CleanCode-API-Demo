# Giant AGENTS Policy Appendix

這份 Fixture 原樣收錄系列文章中的 22 份 Repository Policy，用來模擬把所有規則都附加到 AGENTS.md 的條件。它不是推薦的正式 Repository Instruction。

## Naming Policy

### Naming Gate 1：格式慣例

- C# 類別、方法、Property 與公開成員使用 `PascalCase`。
- 參數與區域變數使用 `camelCase`。
- JSON、資料庫、URL、CLI 與 Branch 名稱沿用 Repository 既有的 `snake_case` 或 `kebab-case` 慣例，不把非 C# 格式套進 C# 識別字。
- 既有公開名稱不得只為統一格式而修改；需要變更時，必須先提出相容策略。

### Naming Gate 2：意圖與邊界

- 名稱必須揭露呼叫端需要知道的責任、條件式行為與副作用。
- Boolean 必須區分目前狀態、本次事件、是否嘗試與是否成功。
- 名詞、動詞與限定詞必須能追到 Production Code、測試、契約或 Repository Glossary。
- 名稱描述穩定意圖，不把暫時步驟、實作方式或執行順序寫死。

### Agent 可以自主執行的範圍

同時符合下列條件時，Agent 可以自行選名、修改與驗證，不必逐項等待 User 核准：

- 只修改任務允許範圍內的內部識別字。
- 不改變控制流程、條件式、副作用、執行順序與產品行為。
- 不改變 HTTP Route、公開 DTO、JSON 欄位、資料庫 Schema、錯誤訊息或跨模組契約。
- 每個名稱都有一致且不衝突的 Repository 證據。

### 必須升級給 User 的例外

遇到下列任一情況，停止整批 Rename，不留下部分修改：

- 需要建立新的領域詞，或 Production Code、測試與契約對同一詞彙的定義互相衝突。
- 不同候選名稱代表不同業務規則、副作用承諾或相容策略。
- Rename 會影響公開 API、JSON、資料庫 Schema、跨模組契約或任務範圍外的檔案。
- 無法判斷名稱應表達狀態、事件、嘗試或成功。
- 必須改變方法責任或產品行為，才能讓名稱與實作一致。

### 完成時必須留下的證據

- Rename 前後對照與每個名稱的 Repository 證據。
- 實際 Diff，以及公開契約零非預期變更的確認結果。
- Repository 規定的 Build、Test、Format 與 Smoke 結果。
- 是否觸發升級條件，以及仍需 User 決定的問題。

## Comment Policy

- 名稱與程式結構必須先表達主要行為，不用註解補償模糊命名或混合責任。
- 行內註解只保存 Code 無法直接表達的原因、限制或警告。
- XML 文件註解描述公開責任、參數與回傳契約；Controller Action 必須依專案規範補齊，並驗證文件產生器是否真的將內容納入 OpenAPI。
- 預設不新增註解；每則保留的註解都必須降低一個可以指認的誤判風險。
- 一項限制只留一則短警告；需要多段背景才能說明時，行內只保留摘要與 ADR、Issue、測試或契約座標。
- 每則新增或修改的行內註解，都必須指出可追溯的 Repository 證據，例如測試、公開契約、ADR 或已核准需求。
- 不逐行翻譯程式碼，不重述方法名稱、變數名稱、條件式與呼叫順序。
- 找不到原因證據時不得自行補完；可以回傳零註解 Diff。
- 註解與 Production Code、測試、公開契約或 Smoke 互相矛盾時，立即停止，不得自行選一邊。
- 行為變更時，同一項任務必須檢查受影響註解；Build、Test 與 Format 全綠不能替註解內容背書。

## Function Structure Policy

- 不使用固定行數作為函式是否需要拆分的唯一標準；行數與 Complexity 只能作為檢查訊號。
- 流程短、只有一個變更理由，而且狀態、副作用與回傳能在同一段讀完時，可以保留單一函式；不得為了符合 Stepdown 的外觀強迫抽取。
- 入口方法應維持同一抽象層次，讓主要流程能由上而下閱讀。
- 只有一組 Code 形成可獨立命名、具有共同變更理由的責任時，才抽成 Helper。
- Helper 的名稱必須說明呼叫端需要知道的意圖；跳入 Helper 後應能一次讀完該項責任。
- 不為單純的時間取得、欄位讀寫、計數加一、單行儲存或 Response 包裝建立 Helper，除非 Repository 已存在相同抽象或真實變更壓力。
- 關鍵副作用與順序若留在入口更容易閱讀，不得只為縮短方法而隱藏。
- Repository 已有 Controller、Use Case、Domain、Gateway 或 Infrastructure 等穩定架構邊界時，可以接受較多跳轉；每一次跳轉都要隔離不同變更理由、依賴或測試方式。
- 跳入 Helper 只看見欄位讀寫、計數加一、單行轉呼叫或另一個沒有新增語意的 Wrapper 時，視為過度拆分，應合併回最近的完整責任。
- 重構前先固定外部契約、狀態、通知、儲存、錯誤與重跑行為；不得修改測試期待來配合拆分。
- 完成後回報入口直接 Helper 數、最深呼叫路徑、每個新增 Helper 的責任，以及已知下一次變更的預期落點。
- 抽取若只搬移語法、增加參數傳遞或閱讀跳轉，沒有形成新概念，停止抽取並允許零 Diff。
- 若拆分必須新增架構層、公開契約、Schema 或新的領域概念，停止並交回 User 決定。

## Function Heuristics Handoff Policy

- 重構前先列出外部契約、可預期失敗、未知 Exception、取消、重跑與副作用順序；任何函式整理都不得改變這些答案。
- 函式參數數量只作為檢查訊號。依賴搬到建構式、欄位或 Context Object 時，不得回報成依賴已消失。
- Query 應只回答問題；Command 應揭露副作用。若 Command 的回傳結果是既有流程決策所需，可以保留具名結果，不為了嚴格 CQS 丟失資訊。
- DRY 只合併會因同一理由一起改變的知識；相同語法或相同資料形狀，不足以支持共用抽象。
- 可預期失敗、未知 Exception 與 Cancellation 必須維持不同路徑，不得為了統一介面互相轉換。
- 資料只服務單一批次流程，而且判斷、收集與回傳位於同一個修改點時，優先保留直接資料路徑，不為了展示抽象新增 Summary 或內部 Result。
- 同一份摘要由多個步驟或 Consumer 使用，而且統計規則具有獨立變更理由時，可以建立 Summary；必須回報建構式依賴、資料所有權與新增傳遞路徑。
- 同一個 Use Case 同時供 API、排程工作、Queue 或其他輸出邊界使用時，可以建立不依賴 HTTP DTO 的內部 Result；每個新增欄位都要列出映射位置與同步成本。
- Query 與 Command 拆開後若能讓判斷位置與副作用更清楚，可以採用 CQS；流程需要 Command 的結果做後續決策時，保留具名回傳值，不追求形式上的零回傳。
- 評估候選時，加入一項已知後續需求，列出資料要穿過的函式、結果型別、DTO 與副作用邊界。
- 完成後回報實際修改位置、資料流、Diff、行為測試與新增映射；不能只回報方法變短或 Complexity 下降。
- 若多種結構都能通過測試，依 Consumer、資料所有權與下一次變更選擇修改路徑最清楚的方案；不能只因本次接受 CQS，就把 CQS 固定套到其他流程。
- 若後續需求會跨越公開契約、交易、資料一致性、通知或新的架構邊界，停止並交回 User 決定。

## Cleaning Cycle Policy

- 重構前先列出必須保留的外部契約、錯誤路徑、重跑行為與副作用順序。
- Formatter 能機械完成的排版、編譯器或 Analyzer 可完整約束的 Rename，以及範圍小到能整包放棄的單一理由修改，可以一次完成；開始前必須回報為何不需要保留中間成果。
- 修改穿過資料流、副作用、例外、交易、外部契約，或已經包含兩個以上變更理由時，改用可驗證的小週期。
- 採用小週期時，每次只處理一個能用單一理由說明的混合責任。
- 修改前後都執行最小的聚焦測試；通過後檢查 Diff，再建立 Commit。
- Commit 必須可以獨立 Build、Test 與 Revert，不得留下半套結構。
- 不得在清理 Commit 中加入新產品行為、Schema、套件或未授權的架構層。
- 下一步只會增加跳轉、型別、映射或抽象，卻沒有移除新的混合責任時，停止。
- 每個綠燈 Commit 完成後，另外檢查高階意圖是否先出現、相鄰方法是否維持同一抽象層次，以及新增跳轉是否真的回答讀者的下一個問題。
- Gate 失敗時回到最後一個綠燈 Commit，先回報失敗證據，不得改寫測試期待值掩蓋行為漂移。
- 工作節奏與最終 Code 分開驗收；分段 Commit 不得成為保留多餘集合、Mapper、Result 或跳轉的理由。
- 完成後回報每個 Commit 的單一理由、聚焦測試、完整 Gate、保留成本與停止理由。

## Model Role Policy

- Request／Response DTO 只負責 HTTP 資料交換，不承擔 EF Tracking 或領域狀態轉換。
- EF Entity 負責資料庫 Mapping、查詢與 Change Tracking，不得直接作為公開 API Contract。
- 只有已存在且需要保護的合法狀態轉換，才優先收回物件方法。
- 沒有跨欄位不變量時，不為展示封裝新增 Value Object、Wrapper 或第二套 Domain Entity。
- 新增 Domain／Persistence 分離前，先列出第二個 Domain 使用情境、需要隔離的變更來源，以及 Mapping 同步成本。
- 評估模型設計時，至少各提出一項可能的「新增業務種類」與「新增操作」，分別列出修改位置與執行路徑；不得只用 private setter、Mapper 數量或資料夾結構判定。
- IQueryable 篩選必須維持可由 Provider 翻譯；不得用任意實例方法取代資料庫條件，也不得無理由載入全表後再過濾。
- HTTP Contract、Database Schema、錯誤語意與副作用順序屬獨立邊界，重構 Model 時不得順便修改。
- 完成後回報新增 Model、Mapper、同步點、查詢位置、整合測試與停止理由。先通過行為 Gate，再把 Token 與工具呼叫當成同品質候選的比較資料。

## Class Cohesion Policy

- 類別行數、方法數、CA1502 與 CA1506 都是 Review 訊號，不是自動拆分命令。
- 重構前先列出公開入口、共同狀態、外部依賴與可獨立說明的變更理由。
- Class 只有少量簡單入口，沒有獨立規則、專屬依賴或第二個變更理由時，保留現況；不得為了讓檔案變短而新增 Class。
- 法規、Code Generation、教學或 Review 工具存在硬性尺寸需求時，可以採用行數上限；必須記錄門檻來源、超過時的拆分規則與例外，不得把任意數字冒充 SRP。
- 只有一組方法共享狀態或依賴，並具有可獨立測試的變更理由時，才拆出新 Class。
- 同一個 Use Case 的主要流程與細節 Helper 優先保持靠近，不為縮短檔案增加跳轉。
- 新增 Class 必須說明名稱、責任、呼叫端，以及它隔離了哪一種真實變更。
- 只有出現替換、多實作或必要測試 seam 時才新增 Interface，不為每個 Class 自動建立 Interface。
- 只有資料表示需要隔離時才新增 Mapper 或 Result；不得只為搬運相同資料建立新層。
- 拆分後檢查依賴是否在多個 Class 重複注入、判斷是否複製，以及主要流程增加多少跳轉。
- HTTP Contract、Database Schema、錯誤語意、查詢執行位置與副作用順序屬獨立邊界，整理 Class 時不得順便修改。
- 若沒有第二個獨立變更理由，或拆分只會增加跳轉與重複依賴，保留現況並停止。
- 人工逐行 Review 比例、模型理解大型 Class 的穩定度與 Token 成本改變時，重新用相同後續需求比較保留現況、尺寸合約與內聚拆分，不把本次候選永久固定成唯一答案。
- 完成後用一項已知的後續需求施壓；先通過行為 Gate，再比較 Diff、輸出穩定度與 Token。

## Testing Discipline Policy

- 開始實作前，先列出需求行為、等號邊界、失敗路徑、副作用順序與不得改變的契約。
- 高風險行為由 User 或主流程事前凍結獨立 Oracle；Agent 不得以自己的最終測試取代 Oracle。
- 動手前，Agent 先依需求風險、可還原範圍與測試速度建議 Direct、TDD 或 TCR，列出判斷理由；Repository 或 User 已指定節奏時，依指定流程執行。
- Direct 只用於低風險、既有 Regression Tests 足夠，而且可整批放棄的小修改；限制允許檔案、最終 Gate 與單一 Commit 的最大範圍。
- 業務規則、邊界值、狀態轉換或回歸風險明確時，優先採用 TDD，先取得能說明需求缺口的有效 Red。
- 失敗代價高、任務能切成數分鐘的小步、測試快速可靠，而且每批都能由 Git 安全還原時，才採用 TCR。
- 無法滿足所選節奏的條件時，Agent 必須停止並回報，不得自行混用流程後再宣稱遵守 Direct、TDD 或 TCR。
- TDD 的 Red 前不得修改 Production Code；Red 必須能編譯、能執行，並因缺少目標行為而失敗。
- 不得以改弱 Assertion、刪除案例、排除測試或改變既有期待值取得 Green。
- Green 只加入足以通過目標行為的修改；完整 Regression Tests 通過後才進入 Refactor。
- TCR 每一批都必須從乾淨的 Green 狀態開始；通過就 Commit，失敗先保存測試輸出與 Diff，再逐一還原明確檔案。
- 不得使用 git reset --hard、git clean、目錄級還原或萬用字元處理 TCR 失敗批次。
- Commit 數量不代表 Small Bundles；每個 Checkpoint 都要回報行為、檔案、Diff 行數與可獨立還原的理由。
- 時間、精度、排序、文化特性與資料庫 round-trip 的邊界測試，必須確認測試資料在實際 Provider 中仍可辨識。
- Agent 完成後，由主流程重新執行相同 Oracle、Build、完整 Tests、Format、Diff Check 與必要 Smoke。
- 最終回報必須包含 Red／Green 或 Commit／Revert 時序、失敗原因、人工修補與停止理由，不得只回報最後全綠。

## Clean Test Policy

- User／Repository Policy 負責定義可接受行為、風險分級與驗收 Gate；Agent 依規則選擇測試策略，不得自行改寫產品答案。
- 寫測試前，先列出業務規則、等號邊界、失敗路徑、副作用與不得改變的外部契約，再判斷需求來源、既有行為可信度、重複測試成本與外部邊界。
- 既有行為已經確認，且目標是替 Legacy Code 建立 Characterization Tests 時，可以採用 Implementation-coupled；目前 Production Code 不得直接視為產品真相，仍要指出獨立 Oracle 或確認來源。
- 新功能、跨角色驗收或需求語意仍需釐清時，先採用 Example-driven Acceptance；產品範例、等號邊界與 Oracle 要在實作前確認。
- 多個案例共用大量 HTTP、Database Seed、Factory 或資源清理時，可以採用 Behavior DSL；影響判斷的資料必須留在測試或 Scenario 附近。
- 同一項需求可以組合多種策略，例如先用產品範例確認答案，再用 Behavior DSL 整理重複的可執行測試。
- 金額、權限、時間、狀態轉換、併發與外部副作用屬高風險情境，需增加獨立 Oracle、受控 Mutation 或更外層 Gate。
- Oracle、Provider 精度、需求語意或外部契約無法確認時，停止並回報；不得由 Agent 自行補完期待值。
- 需求期待值優先來自已確認的產品範例、Contract 或獨立 Oracle；不得只逐行翻譯目前 Production Code。
- 測試名稱必須能讀出情境、主要動作與預期結果，不使用 private method、區域變數或實作步驟命名。
- 每個測試只保留一個主要 Act；重跑、重試或多步驟工作流程若本身就是單一產品情境，可以在同一測試執行完整序列。
- 可以建立 Scenario、Builder 或測試 DSL，但 Priority、Status、金額、時間邊界、通知結果與預期路由必須留在測試或 Scenario 附近。
- DSL 只收起重複的 HTTP、Database Seed、Factory 與資源清理；若重要資料需要跨檔追蹤，停止抽象。
- 固定 Clock、Random、Culture 與外部 Gateway；Database、Filesystem、Static State、Queue 與共享 Fixture 必須有隔離或重建策略。
- 時間、精度、排序與序列化邊界，必須以實際 Provider Round-trip 後仍可辨識的資料驗證。
- Gherkin 與產品範例必須對應到 Build 會執行的自動化測試；只有文字 Scenario 不算完成。
- 高風險判斷至少加入一個受控錯誤或 Mutation，確認行為漂移時測試真的會失敗。
- Mutation Survivor 只作 Review 線索；先檢查測試資料、Equivalent Mutant 與業務價值，不追求沒有脈絡的 100% 分數。
- WebApplicationFactory／TestServer 結果只代表測試主機內的 Pipeline 與服務組合；不得宣稱已完成部署環境 E2E 或 UAT。
- Agent 完成後，由主流程重新執行獨立 Oracle、Build、完整 Tests、Format、Diff Check 與必要 Smoke。
- 最終回報必須列出採用策略、適用理由、未採用方案、測試保護的規則、未涵蓋風險、Mutation 結果、共享資源、人工修正與停止理由。

## Simple Design Policy

- 所有設計候選先通過相同的行為 Tests、Contract Gate 與邊界案例。
- 先實作目前已知需求；不得為未提供的規則、Provider、部署方式或設定格式建立擴充點。
- 新增 Interface、Policy、Strategy、Factory 或 Collection 前，先列出它現在承接的第二個具體使用情境與變更來源。
- 類別數、檔案數、Diff 行數與 Pattern 名稱都是 Review 線索，不得單獨決定設計優劣。
- 只有表達同一項知識的重複才抽象；外觀相似但變更理由不同的 Code 保持分開。
- 以已知的下一次變更檢查修改落點；若抽象只增加跳轉與組合成本，保留較直接的設計。
- 同一個 Actor、資料來源與變更理由下，已有兩條同類規則時，優先集中到揭露意圖的具名方法；只有出現獨立替換、不同生命週期、執行期組合或部署需求時，才升級成 Rule 型別與 Policy。
- Tests 通過、意圖可讀、同一知識沒有散落，而且不存在無責任的結構時停止重構。
- 完成後回報新增概念、依賴、組合入口、修改位置、刻意沒有建立的抽象與停止理由。

## SOLID Change Boundary Policy

- 套用 SRP 前，先列出需求的 Actor、政策來源與變更理由；不得只用行數、
  Method 數量或「只做一件事」決定拆分。
- 同一 Actor、同一政策來源且會一起變更的規則，優先保持內聚；不同 Actor
  的規則應有可辨識、可獨立測試的修改位置。
- 套用 OCP 前，先命名要保護的預期變化，以及刻意保留的修改點；不得宣稱
  系統能對所有未來需求封閉。
- 新增 Interface、Strategy、Rule Collection 或 DI 多實作前，至少指出已發生的
  重複擴充方向、第二個 Consumer、執行期組合或不同生命週期其中一項。
- DI Registration 是修改點，不得把 Processor 零修改描述成整個系統零修改。
- 沒有獨立建置、發現、載入、版本隔離或部署需求時，不建立動態 Plugin 機制。
- 先用可觀察行為測試隔離各項政策，避免新規則讓舊測試因另一條件而假陽性。
- 保留 HTTP Contract、Database Schema、通知順序、失敗語意、Exception、
  Cancellation 與重跑行為，除非任務需求明確允許修改。
- 完成後回報新增概念、Actor 對應、Composition Root、同 Actor 與不同 Actor
  的下一次修改位置、驗證結果與停止理由。

## Provider Contract Policy

- 替換 Provider 前，先列出 Production Consumer 依賴的成功、已知失敗、
  Exception、Cancellation、Retry、Idempotency 與副作用順序；沒有既有契約的項目，
  不得由 Agent 自行新增答案。
- Repository 已有穩定抽象，而且高階 Consumer 沒有引用 Vendor 細節時，保留既有 Interface；
  優先補齊 Contract Test，不為了重新命名或換資料夾建立第二份 Port。
- 兩個以上 Provider 共用同一抽象時，建立可重複套用的 Contract Test；每個 Provider
  必須執行相同 Assertions。Contract Test 全綠只代表已列案例成立，不得宣稱完整證明 LSP。
- 套用 ISP 前，列出每個 Interface Member 的 Production Consumer。沒有不同 Consumer、
  權限、生命週期或部署影響時，不因方法數量機械式拆分介面。
- 高階 Use Case 只依賴自己需要的 Port；不得引用具體 Provider、Vendor SDK、Receipt、
  Provider Key、Options 或 Service Locator。
- 既有 Interface 與 Adapter 混在低階命名空間，導致高階 Use Case 反向引用低階細節時，
  可以把契約移到 Consumer 擁有的 Port；必須回報新增檔案與遷移成本。
- 具體 Provider、設定綁定與選擇集中在 Adapter／Composition Root。使用 DI Container
  不是 DIP 的完成證據，必須另外回報原始碼依賴方向。
- 未授權時，不新增自動重試、Outbox、背景服務、狀態查詢、撤回、管理 API、
  真實網路呼叫或新套件。
- Provider 替換不得順便修改 HTTP Contract、Database Schema、錯誤語意、
  Cancellation、通知與 Save 順序及重跑行為。
- 完成後回報：Consumer、共用契約、Provider Failure Matrix、Interface Members、
  依賴方向、Composition Root、完整 Tests、Diff 與停止理由。

## Component Boundary Policy

- 新增 Project、Assembly 或 Package 前，先列出實際 Consumer、Actor、共同變更原因、
  共同重用內容，以及獨立 Build／Version／Release／Deploy 的需求。
- 只有單一 Host，且缺乏獨立 Consumer、版本與發布需求時，維持單一 Project；
  先用 Folder、Namespace、Tests 與 Repository Policy 整理責任。
- 多個 Host 共用 Domain／Application，而且需要隔離 Framework、Persistence 或 Vendor SDK 時，
  可以採用技術分層；必須回報共用核心的 Consumer 與允許依賴方向。
- 功能具有不同 Actor、Consumer、權限、生命週期或發布節奏時，可以採用功能元件；
  不得只因功能名稱不同就建立 Assembly。
- 多個 Consumer 只共同使用一小組穩定規則時，可以抽出共用 Assembly；
  只有出現獨立版本、相容與發布需求時，才升級成 Package。
- 技術分層與功能元件可以混合；每一條 ProjectReference 都必須能對回 Consumer、
  共同變更或禁止依賴，不能要求整個 Repository 套用單一模板。
- 先用 REP／CCP／CRP 建立元件內聚矩陣，再用 ADP／SDP／SAP 檢查依賴圖；
  不得只因資料夾、技術層名稱或 Clean Architecture 模板建立元件。
- Folder、Namespace、Project、Assembly 與 NuGet Package 必須分開說明；
  `.csproj` 存在或 `dotnet pack` 成功，不得直接宣稱已符合 REP。
- Consumer 不得被迫依賴自己不用的 Entity、Framework、Provider、Policy 或 Public API；
  若無關內容無法排除，回報 CRP 成本與較小邊界方案。
- Production ProjectReference／PackageReference Graph 必須標明分析範圍並保持無循環；
  不得用複製 Contract、Reflection 或跨程序呼叫掩蓋循環。
- 回報每個元件的 `Ca`、`Ce` 與 `I` 時，必須標明分析顆粒與 Consumer；
  指標只作 Review 警報，不得當作品質分數。
- 穩定元件只有在存在真實 Consumer 與延伸壓力時才新增抽象；
  不得為提高 Abstractness 建立沒有實作、沒有 Consumer 的 Interface。
- 缺乏獨立 Consumer、版本或發布需求時，允許維持單一 Project，
  先用 Namespace、測試與 Repository Policy 守住責任。
- 完成後回報：元件內聚矩陣、實際依賴圖、Cycle Check、Consumer、
  Release 影響、Build／Test、完整 Diff、未涵蓋的 Runtime／資料／部署耦合與停止理由。

## Continuous Design Policy

- 每次只依目前已證實的需求、Consumer、Actor 與變更來源調整設計；
  不得把假想需求直接生成為 Production Interface、Project、Provider 或架構層。
- 新抽象必須回報首次需要它的需求、實際 Consumer、替代方案與停止理由；
  沒有真實使用者時，優先保留較便宜的函式、類別、Namespace 或具體實作。
- 每個演進步驟都要保留可執行狀態，完成 Build、相關 Tests、契約驗證與 Diff Review；
  不得為了追求小 Commit 留下無法編譯或語意錯誤的中途版本。
- Commit 必須對應單一可觀察目的。重新命名、格式化、行為修改與架構搬移若無共同原因，應分開處理。
- 評估設計時，以 Clarity、Conciseness、Confirmability、Cohesion 提問；
  不得把檔案數、行數、Project 數、Coverage 或 Commit 數量當作單一品質分數。
- 需求仍在演進、每一步可測試且可安全回退時，優先採用持續設計。
- Public API、Database Schema、資料移轉、資安、權限、金流、跨服務契約或不可逆副作用，
  必須先完成與風險相稱的事前設計；不得用「持續設計」跳過必要分析。
- 可丟棄 Prototype、固定模板或具有獨立完整驗證器的機械化任務，可以一次生成；
  必須標示產物是否允許直接成為長期維護的 Production Code。
- 完成後回報 Prompt、起點、Commit／Tag、逐步與累積 Diff、Tests、主流程驗證、
  Token／Tool Call、可回退範圍、外部副作用與尚未處理的風險。

## Concurrency Failure-Window Policy

- 修改並行流程前，先列出共享可變狀態、執行者、讀取、狀態轉換、資料提交、
  外部效果、ACK、取消與程序中止的時間線；不得只用「加 Lock」回答全部問題。
- 只有同一資料列的過期寫入衝突時，優先評估 Concurrency Token，
  並說明衝突後採 Reload、Retry、Merge 或 Abandon。
- 多筆資料必須一起成功或失敗時，使用同一資料庫 Transaction；
  不得宣稱一般 HTTP、Email、Webhook 或第三方 API 會自動參與本地交易。
- 業務狀態 Commit 後必須可靠留下外部工作時，評估 Transactional Outbox；
  Request 完成、Outbox 留存、Provider 接受與 Outbox 完成必須分開回報。
- 有多個 Dispatcher 或多個 Instance 時，Claim 必須是資料庫或 Broker 提供的原子操作；
  process-wide lock 與 SemaphoreSlim 只能保護單一程序，不得冒充跨 Instance 保證。
- Claim 必須定義 Owner、Lease 到期、Attempt 與完成狀態。Lease 必須長於正常處理時間，
  否則加入 Renew；取消與程序異常後必須能由過期機制恢復。
- 任何可能重試的外部副作用都要定義穩定 Idempotency Key、持久化範圍與 Payload Conflict Policy。
- Provider 不支援冪等時，明確標示 At-least-once 與重複副作用風險；
  不得把 Outbox、Lease、重跑測試或單一資料庫結果描述成 Exactly Once。
- Race Test 使用兩個獨立 Scope／Connection 與可控制同步點，不得只靠 Task.Delay 或重跑機率。
- 驗收至少分開記錄資料狀態、通知 Attempt、外部 Accepted Effect、Outbox 狀態、
  Lease、Idempotency Key、Cancellation 與 Host Shutdown。
- 單一執行者、無共享資料、沒有不可逆外部副作用，而且重複結果可接受時，
  保留簡單流程；不得為展示 Pattern 預先加入 Outbox、Lease 或 Broker。
- 完成後回報保證範圍、無法保證的窗口、資料庫／部署限制、Tests、Smoke、Diff 與停止理由。

## Architecture Independence Policy

- 先分別說明 Use Case、Operation、Development 與 Deployment 要保護的獨立性，不得只以「分層」或「微服務」代替需求。Operation 必須交代流量、延遲、資源配置、啟停與故障隔離，不能只列出 HTTP、Worker 等呼叫入口。
- 兩項責任只需分開閱讀、測試與維護時，先使用 Class、Namespace 與資料夾建立原始碼邊界。
- 需要以編譯器禁止反向引用、具有不同相依套件，或由不同團隊維護穩定契約時，再考慮 Class Library 與單向 Project Reference。
- Class Library 與 DLL 不等於獨立部署；只有存在獨立發布、擴充、故障隔離、版本或回復需求時，才評估新增 Executable 或部署單位。
- 新增 Assembly 前，列出公開契約、Port、Adapter、Mapping、共享型別與同步點；無法說明實際 Consumer 的抽象不得加入。
- 拆分後保留必要的行為測試與 Dependency Test，並驗證 HTTP Contract、Database Schema、副作用順序與失敗語意沒有漂移。
- `dotnet publish` 後回報 Executable 與部署 Artifact，不得用 Project 或 DLL 數量宣稱部署獨立。
- 若新增部署單位會帶來觀測、版本、網路失敗與資料一致性成本，卻沒有獨立部署收益，停止物理拆分並保留升級條件。

## Clean Boundary Policy

- 修改跨邊界流程前，先列出現有 Input Adapter、Use Case、Persistence 與外部 Provider，不得跳過 Repository 現況直接套用架構範本。
- Port 與跨界資料由使用它們的 Use Case 擁有，不得直接暴露 HTTP Model、EF Entity、DbContext 或第三方 SDK 型別。
- Adapter 必須說明它翻譯的資料、錯誤、取消、重試或冪等語意；沒有翻譯責任時，不新增一對一 Wrapper。
- ASP.NET Core、EF Core 與 SDK 可以留在外層 Adapter／Composition Root，不要求包覆每一個穩定 API。
- 新增 Project、Process 或部署邊界前，先提出獨立團隊、版本、故障、資源或發布需求；沒有證據時維持目前接縫。
- 完成後回報外部技術引用掃描、Boundary Test、Contract／Schema 變更與停止理由。

## Dependency Rule Policy

### 開始修改前，先回報邊界

- 列出本次高階政策、外層技術、執行時控制流與原始碼依賴方向。
- 列出高階政策擁有的 Port、允許跨界的資料，以及禁止進入 Use Case 的型別。
- 若無法判斷某個型別屬於高階政策或外層細節，先停止修改並回報 Repository 證據。

### 依 Repository 情境選擇防線

- Level 1：小型、單一 Assembly、型別不多時，使用 Source／Namespace Test。
- Level 2：高階型別增加、多人維護或相同違規反覆發生時，升級成獨立 Assembly，並加入 Project／Package Reference Test。
- Level 3：出現獨立版本、團隊、故障、資源或部署需求時，才提出 Package、Process 或 Deployment Boundary。
- 回報本次選擇哪一級、依據哪些 Repository 事實，以及停止升級的理由。

### 限制原始碼依賴與跨界資料

- Use Case 只依賴自己擁有的 Port 與資料；不得引用 HTTP DTO、EF Core、DbContext、EF Entity 或第三方 SDK 型別。
- Interface 由需要該能力的高階政策擁有，具體 Adapter 在外層實作，由 Composition Root 完成綁定。
- 跨界資料使用簡單且明確的應用程式型別，不得把外層 Framework Model 當成核心 Contract。
- 不得把 Clean Architecture 四個圓圈直接套成固定 Project 範本。

### 驗證規則真的有執行

- Architecture Test 必須確認受測檔案或型別數量大於零。
- 刻意加入一個受控違規，確認規則能先出現紅燈，再移除違規取得綠燈。
- 失敗訊息必須列出檔案、型別與違反的規則。
- 完成後重跑行為測試與外部 Contract Gate；依賴調整不得改變既有行為。

## Harm Review Policy

- 測試全綠只代表已執行的斷言通過，不得直接等同整體安全或可合併。
- 完成定義必須同時通過行為 Gate 與結構 Gate；功能測試全綠但出現第二條執行路徑、重複政策或未定義副作用時，仍須修正或拒絕。
- 變更涉及資料、授權、交易、通知、背景工作或公開契約時，合併前必須執行傷害盤點。
- 每項風險都要列出受影響對象、證據強度、決策責任、處置方式與回退方法。
- 功能審查至少檢查成功、失敗、取消、重送、重複執行與錯誤語意。
- 結構審查至少檢查新增路徑、重複政策、重複 Mapping、依賴繞道與下一次修改位置。
- 已知技術債若決定暫時接受，必須記錄影響範圍、責任人與重新處理的觸發條件，不得只標記為「以後再整理」。
- 外部副作用可以重送時，實作前必須定義邏輯操作身分與穩定 Idempotency Key。
- 在這個 Repository 中，只有既有處理意圖成功重新排定後才能回傳 202 Accepted；202 代表尚未完成，不得寫成通知已成功送達。若 Caller 需要查詢後續狀態，回應必須提供操作識別碼或狀態監看位置；其他 Repository 仍要依自己的非同步處理契約決定實作。
- 審查結果只能依證據標記為「已觀察」、「可由 Code 推論」或「仍待驗證」，不得把推論寫成事故。
- 低風險格式變更可採輕量 Review；高風險變更必須保留人工否決權。
- 審查後可以接受、修正或拒絕。若產品不願定義必要契約，拒絕功能也是有效決策。

## Small-Cycle and Continuous-Improvement Policy

- 先依變更風險選擇整合節奏，不以 Commit 數量判定品質。
- 涉及 Schema、權限、金流、並行、持久化狀態轉換或外部副作用時，
  必須拆成能獨立 Build、Test、Commit 與 Revert 的 Checkpoint。
- 每個 Checkpoint 必須完成一項可命名的決策，禁止按行數任意切割。
- Checkpoint 進入下一階段前，必須保存對應的 Red 原因、Green Gate、
  Diff、Commit 與未驗證範圍；不得把失敗留給下一個 Checkpoint。
- 低風險、局部且可由快速 Gate 一次驗收的修改，可採單次整合；
  完成後仍需回報停止理由與回退範圍。
- Feature Toggle 只在新舊行為必須暫時共存時使用，預設保留舊行為，
  並同時建立 Toggle Off／On 測試、Owner、開啟條件與移除條件。
- 功能 Gate 全綠後，針對本次新增決策檢查 Coverage 缺口；
  高 Coverage 不得直接當成測試品質證明。
- 對高風險比較、Boolean、狀態轉換或副作用順序，至少執行一項
  受控 Mutation Probe，或明列未執行原因。
- HTTP Contract、Database Mapping、錯誤語意與既有副作用順序，
  必須列入 Semantic Stability 清單並由測試或 Smoke 保護。
- Toggle、相容層與暫時分支的移除，必須建立獨立清理需求，
  不得永久留在 Repository。

## Multi-Agent Collaboration Policy

- 平行開發前，先列出每項任務的責任、共同語意、可能修改的既有檔案與最終 Integrator。
- 任務自然分離且共同語意已有 Contract Tests 時，依功能分工；不得只為檔案 Ownership 建立尚未需要的 Port、Adapter 或架構層。
- 多項任務共享 Contract、Entity、狀態流程、Persistence 或副作用順序時，指定明確 Owner、介面、合併順序與共同 Oracle。
- Agent 需要修改責任範圍外的檔案時，不得自行越界；回報 HANDOFF_REQUEST，包含目標檔案、必要修改與驗收理由。
- 介面與行為尚未穩定，或任務無法切出可獨立驗證的邊界時，停止平行化，改由共同設計或單一路徑先固定契約。
- CODEOWNERS 只負責 Review 路由；合併仍需 Branch Protection／Ruleset、共同測試與具備領域能力的 Reviewer。
- Review Comment 必須指出檔案或行為、證據、影響及 Required／Optional／Nit，不得用模型、作者或職級當作技術證據。
- 合併前執行共同 Oracle；合併後安排未參與實作的人依 Git History、Diff 與 Tests 完成一項小型接手演練。
- 評估結果至少分開記錄完成時間、等待、返工、整合失敗、Review 面積與接手結果；LOC、Commit、Token 與 Git Conflict 只能作診斷訊號。

## Estimation Policy

- AI Agent 是估算協作者，不是日期或 Scope 的承諾者。
- 估算前先讀取 Repository、Tests、Git History、完成定義、團隊 Capacity 與外部依賴；找不到時明確標成 Unknown。
- 每份估算都要分開 Scope Included、Scope Excluded、Assumption、Dependency、Risk 與 Unknown。
- 單點數字必須同時提供成立條件；資訊不足時改用情境範圍，不用小數點製造假精確。
- 最佳／一般／較差情境必須列出各自的觸發條件；沒有歷史分布時，不得標成 P50、P80 或統計 Confidence Level。
- Repository 歷史只有在需求、技術、完成條件與環境可比較時，才能作為 Analog Evidence；LOC、Commit、Token 與 Agent 執行時間不得直接換算成 Velocity。
- Unknown 優先轉成有問題、Owner、Timebox、停止條件與驗收輸出的 Spike。
- 工程時數、日曆等待、Review、部署與正式 UAT 必須分開記錄。
- 需求、Assumption、Dependency、Capacity、Baseline 或實際進度改變時，必須觸發重新估算。
- 最終輸出 Estimation Packet；由有權決定 Scope 與風險的人做 Commitment Decision。
