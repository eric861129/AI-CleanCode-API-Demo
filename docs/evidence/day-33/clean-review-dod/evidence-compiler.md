# Day 33 Evidence Compiler 稽核報告

稽核日期：2026-08-26  
固定環境：Codex CLI／`gpt-5.6-sol`／Reasoning effort `high`  
範圍：既有 Work Item API 證據、Clean Code AI Collaboration Skill `v0.1.0`  
性質：唯讀證據整理，不新增功能，不替作者作最終裁決

## 一、證據標示方式

- 〔來源事實〕：來自書籍研究筆記、原始貼文查證或既有文件；其中第二版各章精確論證、中文版術語與頁碼仍待原書校書。
- 〔實驗觀察〕：本系列在固定 Repository、模型、Prompt、起始 Commit 與 Gate 下實際得到的結果。
- 〔工程判斷〕：根據目前證據提出、仍待作者採用或調整的 Review 方法、風險分級與責任配置。

## 二、稽核結論摘要

〔來源事實〕Uncle Bob 的兩則 X 貼文支持的是：降低逐行閱讀 Agent Code 的比例後，測試、QA、結構與品質指標必須承擔更多審查工作。貼文沒有交代足夠的系統規模、風險等級與團隊條件，也沒有主張「測試全綠即可不 Review」。

〔實驗觀察〕本系列同時出現兩種結果：

- Day 32 的 Context-only 候選三次都通過完整 Gate，證明邊界清楚的工作不一定需要重量級 Policy 或 Skill。
- Day 25 的功能候選有 91 項測試全綠，仍建立第二條通知路徑；相同 POST 可產生兩次 Provider Attempt。
- Day 23 的 Architecture Test 能攔截已寫入規則的依賴，卻不能自行發現所有責任放錯位置的設計。
- Day 12 的錯誤測試資料曾阻止正確 Production Code，證明測試紀律不能替代 Oracle 審查。
- Day 19 的 Concurrency Token、Outbox、Lease 與 Idempotency Key 各自只保護部分失敗窗口，沒有單一 Gate 能證明端到端 Exactly Once。

因此，目前證據支持「依風險調整 Review 強度」，不支持「取消 Review」或「將責任交給 Agent、Skill 或測試」。

---

## 三、「不逐行閱讀」、「不 Review」與「不負責」不是同一件事

| 概念 | 稽核定義 | 是否有現有證據支持 |
| --- | --- | --- |
| 不逐行閱讀所有 Implementation | 不把人工注意力平均放在每一行；依風險改看契約、完整 Diff、關鍵路徑、獨立 Oracle、架構與副作用證據。 | 有條件支持。來源貼文與本系列都支持調整注意力配置。 |
| 不 Review | 沒有人獨立檢查需求、Diff、契約、測試涵蓋、工具輸出、未知與越界修改。 | 不支持。Day 25 已證明功能全綠候選仍可能不能接受。 |
| 不負責 | 將風險分級、契約決定、Merge／Release、事故與後果歸給 Agent、Skill 或 Gate。 | 不支持。現有工具只能執行部分規則，不能接受風險或替團隊簽名。 |

〔工程判斷〕「少看 Code」只能表示改變 Review 方法，不得被用來描述責任轉移。即使採用最低強度 Lane，仍須有人確認它真的符合低風險條件。

---

# 四、三條 Review Lane

以下 Lane 屬〔工程判斷〕，是供作者裁決的候選制度，不是書籍、X 貼文或 Skill 已證明的通則。

所有 Lane 共用一項規則：任何必要 Gate 失敗、證據缺漏或實際 Diff 越界，都必須升級，不得用其他綠燈抵銷。

## Lane 1：低風險、機械化且可逆的聚焦 Review／證據抽查

| 項目 | 稽核建議 |
| --- | --- |
| 適用範圍 | 私有識別名稱調整、格式、文件、純內部 Mapping，或可整批放棄的局部修改。不得涉及公開契約、Schema、持久化狀態、權限、交易、並行或外部副作用。 |
| 最低必要證據 | 固定需求與起始版本；允許／禁止範圍；實際變更檔案清單；聚焦 Diff；相關測試或靜態檢查；Format／Diff Check；證明沒有修改契約、資料與副作用的範圍檢查。 |
| 人工責任 | 人工確認風險分類成立，抽查改動符號與呼叫端，確認沒有語意變更、測試被削弱或額外檔案被碰觸，再決定是否接受。 |
| 升級條件 | Diff 超出預定符號或檔案；修改測試 Oracle；出現多個合理設計；碰到 Route、JSON、資料、通知、時間邊界、依賴方向；任何 Gate 失敗。 |
| Work Item API 實例 | 只調整逾期流程內部的私有區域變數名稱或純 Mapping，可走本 Lane；若改名會影響 DTO、JSON 或 Provider 契約，立即升級。 |

〔實驗觀察〕Day 12 的 Direct 三次都通過 Host Oracle，表示低風險、可整批放棄的修改不必預設套用最重流程；但它沒有證明所有小 Diff 都安全。

## Lane 2：中風險的契約與完整 Diff Review

| 項目 | 稽核建議 |
| --- | --- |
| 適用範圍 | 新增或調整明確 API／Use Case 行為，但變更仍局部、沒有 Migration、外部副作用或跨 Instance 一致性問題；契約、狀態與邊界可以事前完整列出。 |
| 最低必要證據 | 事前行為矩陣與獨立 Oracle；完整 Diff；Restore、Release Build、完整 Tests、Format、Smoke、Architecture Scope Gate；成功、拒絕、等號邊界及不得產生的副作用；測試異動理由。 |
| 人工責任 | 人工確認 API 與狀態契約、逐個 Changed File Review、檢查 Assertions 是否真的保護需求，確認實際 Diff 與授權範圍一致。 |
| 升級條件 | 新增 Schema／Migration；開始呼叫通知或其他外部系統；引入交易、並行或權限；修改公開相容性；Oracle 不完整；架構 Gate 或任一必要 Gate 失敗。 |
| Work Item API 實例 | Day 32 的 `PUT /api/work-items/{id}/due-at`：須檢查時間等號、`Open／Overdue／Completed`、`CreatedAtUtc`、Concurrency Token、Response Contract，以及通知與 Outbox 必須維持零副作用。若實作開始更動 Schema 或通知流程，轉入 Lane 3。 |

〔實驗觀察〕Day 32 Context-only 與 Skill 組各三次通過完整 Gate，且都限制在四個檔案；但這只證明固定的 DueAt 任務，不足以替其他 API 自動降級。

## Lane 3：高風險的逐行與跨邊界 Review

| 項目 | 稽核建議 |
| --- | --- |
| 適用範圍 | 資料與 Migration、Authentication／Authorization、交易、並行、背景工作、外部副作用、公開契約相容性、不可逆架構決策，以及失敗可能影響使用者或正式資料的修改。 |
| 最低必要證據 | 所有 Changed Lines 逐行 Review；Caller 到外部效果的完整路徑；資料與副作用時間線；事前 Oracle；成功、失敗、取消、重試、Lost ACK、並行與回復案例；完整 Gate；必要的故障注入、Mutation Probe、重跑、Sandbox／Rollback／補償方案；已知無法保證的窗口。 |
| 人工責任 | 人工定義業務操作身分、錯誤與重試語意、交易邊界、Provider 能力與風險接受；確認測試沒有把錯誤契約固定成綠燈；決定是否阻擋 Merge／Release。 |
| 升級條件 | Lane 3 不再降級。證據不足時應停止交付，改為增加領域、安全、資料庫或維運 Reviewer，或先完成受控實驗與技術演練。 |
| Work Item API 實例 | Day 19 的雙入口逾期處理、Outbox、Lease、lost ACK 與 Idempotency；Day 25 的人工通知重試、`202 Accepted` 與第二條通知路徑；Day 23 的 Use Case／EF Core／SDK 邊界。 |

〔實驗觀察〕Day 25 已證明「完整功能測試全綠」不能取代高風險 Diff 與結構 Review；Day 19 則證明資料庫成功不等於外部效果只發生一次。

---

# 五、CLEAN Definition of Done

以下每一項均改寫成 User 必須執行或驗收的動作，不能以「Agent 已遵守」代替。

## C — Context-Aware Code／掌握真實情境

- [ ] User 固定需求、起始 Commit、Repository Instruction、領域詞彙與既有行為。
- [ ] User 將重要內容分成已查證事實、Assumption 與 Unknown。
- [ ] User 確認資料庫、Provider、部署拓樸、Owner 與操作環境沒有被 Agent 用通則補猜。
- [ ] 任何會改變契約、資料或風險的 Unknown，均已停止實作、取得答案或明確列入後續驗證。

## L — Localized Change／限制變更範圍

- [ ] User 定義單一變更理由、允許檔案、禁止項目與停止條件。
- [ ] User 檢查實際 Changed Files 與完整 Diff，確認每項修改都能對回需求。
- [ ] 高風險工作已切成可命名、可驗證、可回退的 Checkpoint。
- [ ] 未授權的順手重構、Project／Package／Schema 變更已被拒絕或另行取得授權。

## E — Explicit Intent and Boundaries／說清楚意圖與邊界

- [ ] User 明確定義輸入、輸出、狀態、等號邊界、錯誤、取消、重試與副作用順序。
- [ ] User 指定公開契約、資料契約、依賴方向與決策 Owner。
- [ ] User Review 名稱、型別、Port、Adapter 與責任位置，確認不必從 Implementation 猜測規則。
- [ ] 多個合理方案存在時，User 已比較代價與適用條件並留下選擇理由。

## A — Auditable by Evidence／留下可審查實據

- [ ] User 保存 Prompt、模型、Reasoning effort、日期、起始 Commit、Repository Instruction 與實際 Diff。
- [ ] User 保存原始測試／工具輸出、失敗紀錄、Red／Green 或 Checkpoint 時序，不只保存成功摘要。
- [ ] User 執行或見證獨立 Host Oracle 與適用 Gate，並記錄未執行項目及理由。
- [ ] User 記錄人工接受、修改、拒絕、風險接受與未知。
- [ ] 第三人能依證據重建判斷；若 SaaS 或環境無法逐字重現，限制已被揭露。

## N — Non-Surprising Behavior／守住可預期行為

- [ ] User 在實作前固定成功、失敗、取消、重送、重複執行、並行與外部副作用的預期。
- [ ] User 依風險執行 Unit、Contract、Integration、Acceptance、Smoke、E2E 或並行測試。
- [ ] User 檢查 HTTP Contract、資料、Schema、通知次數、順序、Idempotency Key 與錯誤語意是否漂移。
- [ ] 全綠後，User 仍檢查 Oracle 缺口、第二條執行路徑、未授權 Diff 與工具無法觀察的風險。

---

# 六、責任承載矩陣

| 載體 | 能承載的責任 | 不能承載的責任 |
| --- | --- | --- |
| Skill | 跨 Repository 的判斷流程、必要輸入、方案比較、授權 Gate、停止條件、Lightweight／Full Path 與輸出契約。 | Repository 事實、產品契約、修改授權、風險接受、正確性保證及最終簽名。 |
| `AGENTS.md` | Repository 專屬架構、領域語言、命令、Provider 能力、禁止事項、編碼與驗證規則。 | 巨型通用教材、單次臨時需求、實際執行證據與風險承諾；內容過長還可能被截斷。 |
| Prompt | 本次需求、原因、起始版本、允許／禁止範圍、完成條件與停止條件。 | 永久 Repository 規範、未提供的領域事實、獨立驗證及風險接受。 |
| Tests／Gates | 可執行 Oracle、回歸行為、契約、架構禁令、格式、Build 與部分副作用證據。 | 自動發現所有未知、修正錯誤 Oracle、判斷需求是否合理、證明完整安全或替人決定 Merge。 |
| 工程師 | 選擇 Context、定義契約與 Oracle、分配 Lane、解讀證據、接受或拒絕風險、Merge／Release 與事故責任，並持續學習及重新驗證。 | 不應假裝自己能預知所有未知，也不必對所有低風險 Implementation 平均逐行投入注意力；但不能把最後責任轉交工具。 |

〔實驗觀察〕Day 32 中，Skill 組完整 Gate 為 3／3、完整 Review Output 為 3／3；Context-only 同樣 3／3，但成本較低；Giant `AGENTS.md` 為 2／3，且三次都有 32,768 bytes 截斷警告。此結果支持分工設計，不證明 Skill 永遠優於其他配置。

---

# 七、目前證據回答不了的問題

| 未知 | 為何仍未知 | 指定下一步 |
| --- | --- | --- |
| 第二版 Ch37 與全書收束的精確論證、中文版術語及頁碼 | 現有閱讀指南明確標示尚未逐章原書校書。 | **來源查證**：以作者持有的繁體中文版逐頁核對，保留版本與頁碼。 |
| Uncle Bob 的工作方式適用哪些系統規模與風險 | 兩則貼文未提供完整專案、團隊與風險條件。 | **來源查證**：尋找同一討論串、演講、訪談或長文；找不到時永久保留未知。 |
| 三條 Lane 的實際分界值 | 現有系列沒有比較不同 Diff 大小、風險與 Reviewer 判定的一致性。 | **受控實驗**：建立已知風險與植入缺陷的任務集，盲測 Lane 分類與漏判率。 |
| 降低逐行閱讀後的缺陷逸出率 | 本系列沒有正式環境缺陷率、事故率與長期維護資料。 | **受控實驗**：比較逐行 Review、聚焦 Review與證據抽查的缺陷發現率及時間。 |
| Evidence Sampling 要抽查多少才足夠 | 尚無統計基線，也沒有不同 Reviewer 的一致性資料。 | **受控實驗**：固定缺陷分布，測量不同抽查比例的檢出率。 |
| Skill `v0.1.0` 是否能跨 Repository、語言與模型保持效果 | Day 32 只有一支 Work Item API、一項 DueAt 任務與九次 Run。 | **受控實驗**：在不同技術棧、風險類型、模型與 Skill 版本重跑。 |
| Skill 對長期維護、Token 與返工的總成本 | Day 32 只記錄單次 Session；Skill 相對 Context-only 還增加時間與輸出。 | **受控實驗**：對同一模組連續執行多輪需求、Bug 修正與交接。 |
| TDD／TCR 是否降低正式缺陷 | Day 12 只有九次實驗，流程、權限及測試組織仍有混雜因素。 | **受控實驗**：擴充任務數，固定 Oracle、缺陷與環境，追蹤後續回歸。 |
| SQLite 結果在 SQL Server、PostgreSQL、多節點與慢 Provider 下是否成立 | SQLite Writer、Isolation 與 Lease 時序不同，現有實驗不能外推。 | **技術練習**：以 Production-like Database、雙 Instance、故障注入與 Lease 過期演練重跑。 |
| Provider 端冪等與 lost ACK 的真實保證 | Demo Provider 可控制，真實服務未必持久化 Key 或維持相同 Payload 契約。 | **技術練習**：在 Provider Sandbox 驗證重送、Key 保存、Payload Conflict 與恢復流程。 |
| 安全、隱私、授權與效能是否被 CLEAN／Lane 充分涵蓋 | Work Item API 個案未完整覆蓋這些面向。 | **技術練習**：執行 Threat Modeling、Authorization Matrix、資料分類與效能基準演練。 |
| 團隊如何配置風險 Owner、否決權與事故責任 | 現有證據只有單一作者與 Agent 工作流，沒有組織治理驗證。 | **技術練習**：建立 RACI、Merge／Release 權限與事故桌上演練。 |

---

# 八、結論邊界

〔來源事實〕持續學習的研究筆記將重點放在跨語言、狀態、型別、副作用、並行與抽象的理解，以及持續閱讀、實驗、重構與 Review；但正式引用仍須回到原書校書。

〔實驗觀察〕在本系列的 Work Item API、Codex GPT-5.6 Sol（high）與 2026-08-26 前既有證據下：

- 低風險、邊界清楚的任務可以使用較輕的 Review。
- 測試、Skill 與 Architecture Gate 能承擔部分可重複檢查。
- 功能全綠、結構測試通過或 Skill 成功載入，都不足以單獨證明候選可接受。
- Clean Code AI Collaboration Skill `v0.1.0` 相較巨型 `AGENTS.md` 留下較穩定的 Review Output；相較 Context-only 則增加 Token、時間與工具成本。
- 高風險的資料、授權、交易、並行、外部副作用、公開契約與不可逆架構決策，仍需要逐行與跨邊界 Review。

〔工程判斷〕目前最穩健的候選結論是「按風險重新配置人工注意力」，不是「AI 讓工程師不用讀 Code」。這項判斷只限本系列條件，不能外推成所有 Repository 都可以降低審查強度。

## 九、留給作者裁決的項目

1. 是否採用三條 Lane，以及 Lane 1 是否一律排除公開契約與持久化資料。
2. Lane 2 進入 Lane 3 的明確觸發條件與團隊 Owner。
3. 哪些 Gate 失敗必須直接阻擋 Merge，哪些可以補證後再審。
4. 高風險變更需要哪些角色共同簽名。
5. CLEAN DoD 要成為團隊標準、文章建議，或僅作本系列的決策框架。
6. 哪些未知排入下一輪來源查證、受控實驗或技術練習。

本次使用 Skill：`write-chiyu-articles`。用途限於維持繁體中文、系列事實邊界與「不替作者補寫立場」；未用它替作者決定 Review Policy。