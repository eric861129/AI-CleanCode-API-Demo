# Skill Package Design：短入口、模組化 Reference 與 Repository Context

## 設計目標

Day 31 的目標不是把前面 22 份 Policy 接成一個更長的檔案，而是分開兩種不同生命週期的資訊：

1. 跨 Repository 可重複的判斷流程。
2. 只有目前 Repository 才能提供的事實。

Skill 負責第一類；`AGENTS.md`、Repository 文件、測試與單次 Prompt 共同提供第二類。

## 三種方案

| 方案 | 優點 | 主要問題 | 決策 |
| --- | --- | --- | --- |
| 把 22 份 Policy 全放進一個 `SKILL.md` | 規則集中，表面上最完整。 | 入口過長、每次載入無關規則、重複與衝突難以維護。 | 拒絕。 |
| 一份 Policy 建立一個 Skill | 單檔短小，可以獨立修改。 | 觸發範圍重疊，產生 22 個近似 Skill，User 與 Agent 都難以選擇。 | 拒絕。 |
| 一個短入口搭配模組化 `references/` | 先確認任務與 Context，再只讀取需要的判斷模組。 | 需要設計 Router、共用輸入與模組邊界。 | 接受並留待 Day 32 驗證。 |

接受第三種方案不代表它已被證明最好。Day 31 只確認它最符合目前的維護需求；實際載入、遵循與輸出品質仍要由 Day 32 的三組 Run 驗證。

## 預定目錄

```text
clean-code-ai-collaboration/
├─ SKILL.md
└─ references/
   ├─ code-readability.md
   ├─ testing-and-change-safety.md
   ├─ design-and-dependency-boundaries.md
   ├─ collaboration-and-estimation.md
   ├─ repository-context-template.md
   └─ review-output-contract.md
```

## 每個位置負責什麼

| 位置 | 應保存的內容 | 不應保存的內容 |
| --- | --- | --- |
| Skill | 可重複的判斷流程、Trigger、必要輸入、停止條件與輸出契約。 | 專案名稱、固定路徑、領域答案、測試通過宣告與人工風險接受。 |
| `AGENTS.md` | 架構現況、領域詞彙、指令、契約、Provider 能力、Owner 與 Repository 禁止事項。 | 每次任務的臨時需求，或跨 Repository 重複貼上的整套 Clean Code 教材。 |
| 單次 Prompt | 本次變更原因、允許與禁止範圍、起始版本、完成條件與時間限制。 | 假裝永久成立的架構事實，或未經查證的通用最佳解。 |
| Tests／Evidence | 可觀察行為、Oracle、原始輸出、Diff、失敗紀錄與可重跑結果。 | 單靠 Agent 摘要產生的成功宣告。 |
| 人工決策 | 風險接受、例外、取捨、責任與最後是否採用。 | 交給 Skill 自動替團隊承諾的日期、架構與風險。 |

## `SKILL.md` 入口草案

下列內容是設計草案，不是已安裝或已驗證的 Skill：

```markdown
---
name: clean-code-ai-collaboration
description: Review or guide AI coding changes with reusable Clean Code decision processes while preserving repository-specific context, behavior contracts, and human responsibility.
---

# Clean Code AI Collaboration

1. Read the repository instructions and the current task before selecting a module.
2. Complete the required repository context. Do not infer missing domain, architecture, provider, test, ownership, or deployment facts.
3. Load only the references needed for the current change:
   - code readability
   - testing and change safety
   - design and dependency boundaries
   - collaboration and estimation
4. State the applicable rules, alternatives, trade-offs, and stop conditions before recommending a structure.
5. Preserve behavior truth in tests and evidence. Keep risk acceptance and the final decision with the human owner.
6. Return the review output contract. If critical context is missing or rules conflict, stop and report the unresolved questions.
```

入口只負責選路與保護邊界，不複製四份主題 Reference 的全部內容。

## Repository Context Template 草案

```text
Repository:
Task:
Change Reason:
Domain Terms:
Current Architecture:
Public Contracts:
Data and External Side Effects:
Provider Capabilities:
Test and Validation Commands:
Allowed Scope:
Forbidden Scope:
Owners and Consumers:
Deployment Context:
Known Risks:
Unknowns:
```

缺少任何欄位不一定要停止。只有在缺少的資訊會改變行為、資料、外部副作用、公開契約、依賴方向或風險接受時，Skill 才應停下並要求查證。

## Review Output Contract 草案

```text
Applicable References:
Repository Facts Used:
Assumptions:
Unknowns:
Options Considered:
Selected Option and Reason:
When Other Options Fit Better:
Behavior That Must Not Change:
Expected Diff Boundary:
Validation Plan:
Evidence Produced:
Stop or Escalation Conditions:
Human Decisions Required:
```

這份輸出刻意要求保留替代方案的適用情境。Skill 不能只把當天接受的做法包成唯一 Policy，否則換一個 Repository 或變更壓力時，原本的好決策就會變成錯誤命令。

## CLEAN 在 Skill 設計中的責任

### C — Context-Aware Code 情境感知

Skill 只能攜帶「應查哪些 Context」與「缺少哪些資訊時要停止」，不能把 Work Item API、EF Core、團隊拓樸或部署方式假設成每個 Repository 的事實。

### E — Explicit Intent and Boundaries 意圖明確

Skill、`AGENTS.md`、Prompt、Tests／Evidence 與人工決策各有明確責任。當同一條規則同時混入通用流程與專案答案時，先拆開再打包。

## Day 32 預定驗證

使用相同 Repository、起始 Commit、Codex `gpt-5.6-sol`、Reasoning effort `high`、任務、工具、步驟限制、事前 Oracle 與驗證 Gate，比較三種 Policy 提供方式：

1. 沒有額外 Clean Code Policy。
2. 全部 Policy 放在 `AGENTS.md`。
3. Repository Context 留在 `AGENTS.md`，通用判斷由固定版本 Skill 提供。

只有三組候選先通過相同行為與品質 Gate，才比較：

- 是否出現 Context 誤判或不適用規則。
- Diff 是否落在預定邊界。
- 是否重複要求 User 提供相同指示。
- Agent 是否依輸出契約保留替代方案、停止原因與人工決策。
- 可取得的工具呼叫與 Token 指標。

若三組品質不同，不得用 Token、速度或工具呼叫次數宣稱 Skill 較好。若 Skill 結構、來源、授權、隱私或 Context 邊界仍有疑問，停止發布。

