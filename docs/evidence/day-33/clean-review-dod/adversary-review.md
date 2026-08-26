# Day 33 反方 Review

整體判定：**目前版本不宜直接成為團隊降低 Review 強度的正式規則。** 最大問題不是缺少風險名詞，而是 Lane 2 的定義與實例已經違反自身及 Day 33 Brief 的高風險邊界。

## Findings

### 1. 阻斷：Lane 2 實例同時涉及持久化資料與公開契約，卻沒有升級 Lane 3

- **問題**：Lane 2 允許新增或調整 API 行為，並把 `PUT /api/work-items/{id}/due-at` 列為代表案例；但它會修改 `DueAtUtc`、狀態與 `ConcurrencyToken`，也新增 HTTP Route、Request／Response Contract。[Evidence Compiler:64](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:64)、[Day 32:95](<DRAFT_REPOSITORY/articles/drafts/Day 32｜把 Clean Code Policy 做成開源 Skill，AI Agent 真的會更穩定嗎？.md:95>)。這和 Lane 3 將「資料、並行、公開契約相容性」列為高風險，以及 Brief 要求資料與公開契約保留高強度 Review，直接衝突。[Evidence Compiler:76](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:76)、[ArticleBriefs:819](DRAFT_REPOSITORY/articles/ArticleBriefs.md:819)
- **為什麼危險**：團隊會學到「只要沒有 Migration、修改局部，就能把公開 API 與持久化狀態降成 Lane 2」。這正是可能過早降低 Review 強度的制度漏洞。
- **建議修正**：依目前 Brief，凡修改持久化資料或公開 HTTP 契約，一律進入 Lane 3。Lane 2 應限縮為不碰公開契約、持久化狀態及並行控制的內部 Use Case 行為。若作者想允許「向後相容的新端點」進 Lane 2，必須先另行修改 Brief，並定義消費者、版本與相容性證據。
- **修正後仍無法自動證明**：下游消費者是否依賴未記錄行為、並行更新是否遺失、真實 Client 是否相容，以及資料回復流程是否可用。

### 2. 阻斷：共同升級規則沒有完整涵蓋 Repository Context 不足與可疑 Oracle

- **問題**：共同規則只寫「必要 Gate 失敗、證據缺漏、Diff 越界」必須升級；沒有明列 Repository Context 不足、Skill 不適用、Oracle 可疑或互相矛盾。[Evidence Compiler:46](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:46)。而「必要 Gate」也可在看到失敗後被事後解釋成不適用。報告明知 Day 12 曾有錯誤測試資料，卻沒有把「Oracle 可疑」提升成所有 Lane 的共同觸發條件。[Evidence Compiler:23](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:23)
- **為什麼危險**：錯誤 Oracle 可以完整、可重跑且全綠；缺少 Repository Context 時，分類者也可能根本不知道自己漏了哪些 Gate。
- **建議修正**：在看候選前固定 Gate 適用矩陣。任何預定 Gate 的失敗、未執行、結果不確定或不可重現，都不得維持原 Lane。Repository Context 不足、Skill 不適用，以及 Spec／Production Code／Tests 互相矛盾時，也必須升級或停止；Lane 3 遇到這些情況則直接阻擋交付。
- **修正後仍無法自動證明**：Oracle 本身正確、Context 已完整，以及未知問題已全部被發現。

### 3. 高：實驗沒有比較 Review 強度，卻被寫成「可以較輕 Review」的證據

- **問題**：Day 32 比較的是 Context、巨型 `AGENTS.md` 與 Skill 三種指令配置，不是逐行 Review、聚焦 Review與證據抽查的缺陷檢出率。所有成功候選仍通過完整 Tests、Host Oracle、Smoke、Format 與架構 Gate。[Day 32 result:27](DEMO_REPOSITORY/docs/evidence/day-32/open-source-clean-code-skill/result-summary.md:27)。但 Compiler 把「低風險任務可以使用較輕 Review」列在實驗觀察下，同時又承認 Lane 分界、缺陷逸出率與抽查比例尚未實驗。[Evidence Compiler:165](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:165)、[Evidence Compiler:148](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:148)
- **為什麼危險**：讀者可能把「不用 Skill 也通過完整 Gate」誤讀為「降低人工 Review 也一樣安全」。
- **建議修正**：把這項結論改標為待驗證的〔工程判斷〕。現有實驗只能證明該固定任務不必依賴 Skill，不能證明較輕 Review 的缺陷逸出率可接受。
- **修正後仍無法自動證明**：不同 Reviewer、缺陷類型與抽查比例下的漏判率；需要植入已知缺陷的盲測實驗。

### 4. 高：Lane 1 仍使用檔案或修改類型作為低風險捷徑

- **問題**：Lane 1 直接列出文件、格式、私有識別名稱及「純內部 Mapping」。這些都不是可靠的風險證明。[Evidence Compiler:52](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:52)。文件可能是公開規格或 Runbook；私有名稱可能被 Reflection、DI 或序列化使用；Mapping 即使位於內部，也可能改變資料與 Response。報告另以「只有四個檔案」描述 Day 32，但 Day 30 已明確說檔案數只能當線索。[Evidence Compiler:70](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:70)、[Day 30:98](<DRAFT_REPOSITORY/articles/drafts/Day 30｜CLEAN 五原則從哪裡來？從 Clean Code 到 AI Agent Coding 的推導過程.md:98>)
- **為什麼危險**：「檔案少、測試多、容易回退」可能取代真正的影響分析。可回退只降低復原成本，不代表事故機率或影響低。
- **建議修正**：Lane 1 必須以可觀察影響分類，不以檔案類型、檔案數、測試數或 Agent 信心分類。至少排除 Runtime、Build、部署、Generated Artifact、Reflection、序列化、資料、權限及操作文件影響。
- **修正後仍無法自動證明**：動態呼叫、外部文件讀者及 Repository 外消費者是否存在。

### 5. 高：部署沒有成為明確的 Lane 3／停止條件

- **問題**：Lane 3 已列 Migration、授權、交易、並行、外部副作用與公開契約，但沒有明列部署、環境設定、Secret、Feature Flag、CI/CD 或基礎設施變更。[Evidence Compiler:76](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:76)。Day 32 Skill 原本已把部署列為 Full Path 觸發條件。[Day 32:52](<DRAFT_REPOSITORY/articles/drafts/Day 32｜把 Clean Code Policy 做成開源 Skill，AI Agent 真的會更穩定嗎？.md:52>)
- **為什麼危險**：小型設定 Diff 可能改變正式環境、資料庫連線、流量路由或回復能力，卻因「檔案少、沒有 Production Code」被歸入低風險。
- **建議修正**：部署、環境設定、Secret、CI/CD、Feature Flag、資料回填與 Rollback 一律列入 Lane 3。就目前 Work Item API Repository 而言，未授權的部署內容應直接停止，而不只是升級 Review。
- **修正後仍無法自動證明**：正式環境設定與 Repository 是否一致、Rollback 是否真的可行、部署後資料是否仍可回復。

### 6. 高：「聚焦 Diff」可能被解讀成不用看完整 Diff

- **問題**：概念定義要求看完整 Diff，DoD 也要求完整 Diff；但 Lane 1 的最低證據只寫「聚焦 Diff」。[Evidence Compiler:34](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:34)、[Evidence Compiler:53](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:53)、[Evidence Compiler:100](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:100)
- **為什麼危險**：Reviewer 可能只開指定符號，漏掉同一 Diff 中的測試削弱、Generated File、專案設定或額外修改。
- **建議修正**：明寫「所有 Lane 都必須先檢視完整 Diff 與所有 Changed Files；Lane 1 省略的是對已證明低風險 Implementation 的逐行語意審查，不是省略任何 Diff Hunk」。
- **修正後仍無法自動證明**：未逐行理解的內部程式碼不存在交互作用或隱藏語意變更。

### 7. 高：CLEAN DoD 多數是行動敘述，不是可判定的完成條件

- **問題**：雖宣稱每項都已改寫成 User 動作，但「確認沒有用通則補猜」、「確認不必從 Implementation 猜規則」、「第三人能重建判斷」、「依風險執行測試」都缺少證據欄位、通過門檻與例外處理。[Evidence Compiler:88](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:88)、[Evidence Compiler:94](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:94)、[Evidence Compiler:108](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:108)、[Evidence Compiler:117](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:117)
- **為什麼危險**：任何人都可以憑「我確認過了」勾選完成，DoD 會退化成自我宣告。
- **建議修正**：每項加入 Evidence ID／連結、可觀察 Pass Criteria、Owner、獨立 Reviewer、結果、例外理由與期限。把「沒有補猜所有 Context」改成「列出已查證事實、來源、Assumption、Unknown，且所有會影響 Lane 的 Unknown 已處理」。
- **修正後仍無法自動證明**：清單是否完整、Reviewer 是否具備足夠領域知識，以及未列出的 Unknown 是否存在。

### 8. 中：Skill 的「授權 Gate」用語仍可能被誤讀為授權來源

- **問題**：責任矩陣一方面說 Skill 能承載「授權 Gate」，另一方面又說 Skill 不能承載修改授權。[Evidence Compiler:132](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:132)
- **為什麼危險**：團隊可能把「Skill Gate 通過」誤認為 User 已批准修改；「修改授權」也容易和系統的 Authorization／RBAC 混淆。
- **建議修正**：改稱「變更授權證據檢查」。明寫 Skill 只能檢查 Prompt 或 Repository 是否存在授權聲明，不能驗證請求者身分、擴張 Scope、批准風險或決定 Merge。
- **修正後仍無法自動證明**：授權者身分、授權是否仍有效，以及實際修改是否符合組織權限。

### 9. 中：結論有範圍限制，但證據版本仍不足以重建

- **問題**：報告有列 Work Item API、Codex CLI、`gpt-5.6-sol`、`high`、日期與 Skill `v0.1.0`，這部分方向正確。[Evidence Compiler:3](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:3)。但「既有 Work Item API 證據」沒有固定 Evidence Packet 清單、Repository Commit、Skill Commit／Digest；Lane 表格單獨被引用時也不帶這些限制。
- **為什麼危險**：同名 Tag、文件或 Evidence 後續更新後，讀者無法確認這份判斷實際依據哪一版，也容易把 Lane 當成跨 Repository 通則。
- **建議修正**：增加唯讀輸入清單，固定每份 Evidence 的 Commit SHA 或內容雜湊；在 Lane 標題旁重申「僅為本系列條件下待驗證的候選制度」。
- **修正後仍無法自動證明**：同一模型 ID 背後的服務版本一致、非決定性 Run 可重現，以及其他 Repository 的外部有效性。

## 可以保留的內容

- 「不逐行閱讀」、「不 Review」、「不負責」三者的區分清楚，可以原樣保留。[Evidence Compiler:30](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:30)
- 「其他綠燈不能抵銷 Gate 失敗」的原則正確；補齊 Context、Oracle 與 Gate 適用性規則後可保留。
- Migration、Authentication／Authorization、交易、並行、外部副作用及不可逆架構決策已被辨識為高風險；需修正 Lane 2 的矛盾並補上部署。
- Skill、`AGENTS.md`、Prompt、Tests／Gates 與工程師的責任矩陣整體邊界正確，尤其「Skill 不承擔風險接受、正確性保證與最終簽名」應保留。
- 未知清單確實分成來源查證、受控實驗與技術練習，沒有把持續學習寫成追逐新工具，可以保留。[Evidence Compiler:142](DEMO_REPOSITORY/docs/evidence/day-33/clean-review-dod/evidence-compiler.md:142)
- 模型、Reasoning effort、日期、Work Item API 與 Skill `v0.1.0` 的限制已存在；補上精確 Commit／Evidence Manifest 後即可形成可稽核邊界。
- 沒有使用 Agent 信心高或測試數量多作為正式 Lane 條件；這項防線可保留，但應移除檔案數與修改類型可能形成的替代捷徑。

本次使用 Skill：`code-review`。僅採用規格／標準雙軸及可定位 finding 的方法；依你的禁止委派與唯讀要求，未執行其子代理或 Git diff 流程。