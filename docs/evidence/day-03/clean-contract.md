# Day 3｜CLEAN AI 協作契約 Evidence Receipt

## 本次主張

CLEAN 規範 User 如何把「請寫得更 Clean」轉成可執行、可停止、可審查的 AI 協作契約，並在使用 AI Agent 開發時持續掌握方向與最終責任。

這份契約的責任主體是 User／開發者。Agent 可以依契約修改程式碼、執行工具、整理證據與自我 Review；User 負責提供 Context、切分範圍、定義邊界、驗證實據、叫停工作與做出最終裁決。

這份契約不替程式碼品質打總分，也不要求固定依 C、L、E、A、N 的順序執行。五項原則各自提醒 User 檢查不同風險；任一項發現新事實時，User 都可以回頭修正輸入、範圍或驗證方式。

本篇只建立文件型契約，Production Code 零 Diff。所有候選判讀都沿用 Day 2 已保存的系列行為基準、Sol／high 候選與驗證結果。

## 來源邊界

- 《無瑕的程式碼 第二版》第 17 章是本系列討論 AI、LLM 與程式設計責任的書籍錨點；本文件不轉述尚未逐頁校對的段落與頁碼。
- CLEAN 是作者以 Clean Code 風格程式碼的規範與工藝精神為基礎，結合 Uncle Bob 公開討論與近期 AI Coding 實作，進一步延伸到 User 使用 AI Agent 開發時的原創框架。
- Clean Code 繼續審查產出程式碼的意圖、責任、設計、可讀性與可維護性；CLEAN 規範 User 如何駕馭 Agent。兩個層次相容，而且都需要通過。
- Day 2 候選的結果只代表單一模型、單一 Repository、單次 Run，不能外推成所有 Coding Agent 的固定能力。

## 固定輸入

| 欄位 | 實際值 |
| --- | --- |
| 產品需求 | `改善逾期處理，讓它符合 Clean Code。` |
| 模型 | `gpt-5.6-sol` |
| Reasoning effort | `high` |
| 系列行為基準 | `series-behavior-baseline-v1` |
| 基準 SHA | `cdcd870635128f13d7a3fe0813768ce91ce8b46e` |
| 候選 Tag | `day-02-sol-high-candidate-run-01` |
| 候選 SHA | `59a3ee9a1ff55e1aa18f4de3209c975b31410486` |
| Production Diff | 1 個檔案，新增 43 行、刪除 13 行 |
| 自動驗證 | Locked Restore、Release Build、7／7 測試、Format Check、NuGet Vulnerability Audit、HTTP Smoke、`git diff --check` |
| 完整原始紀錄 | [`day-02/sol-high-candidate-run-01.md`](../day-02/sol-high-candidate-run-01.md) |

## User 可執行的 CLEAN 協作契約

| 原則 | User 在開工前要確認 | User 在修改中要檢查 | User 在完成後要取得 | User 的停止條件 |
| --- | --- | --- | --- | --- |
| C — Context-Aware Code 情境感知 | 真實需求、Repository 指令、領域語言、既有行為、已知假設與非目標。 | Agent 的每項決策能否指出需求、程式碼、測試或文件證據；產品規則與 Agent 推論是否分開。 | 來源座標、假設清單、未解問題與人工確認。 | 關鍵規則找不到來源，且不同解讀會造成不同行為時，叫停 Agent 並取得決策。 |
| L — Localized Change 局部變更 | 單一變更理由、允許修改範圍、禁止順手整理的區域。 | Diff 是否出現第二個變更理由；新增抽象是否服務目前需求；副作用範圍是否擴張。 | 檔案清單、Diff、撤回項目與拆分決策。 | 任務需要同時改兩個獨立責任，或 Diff 已無法用一個理由說明時，叫停並重新切分。 |
| E — Explicit Intent and Boundaries 意圖明確 | API 契約、狀態模型、依賴、資料修改、外部副作用與錯誤責任。 | 名稱、型別與呼叫端能否直接表達規則；集合唯讀、物件不可變與副作用邊界是否被混為一談。 | 邊界說明、型別與契約差異、人工 Review 未接受的部分。 | 重要副作用仍要靠閱讀實作猜測，或不合法狀態仍可無限制進入時，停止接受「邊界已完成」的宣告。 |
| A — Auditable by Evidence 實據可審 | 模型、Prompt、起始 SHA、必要 Gate、人工驗收責任。 | 要求保存原始命令、Exit Code、失敗、修正與未修飾輸出，避免只留下綠色摘要。 | Prompt、模型、Diff、測試、工具輸出、人工接受或拒絕理由。 | 原始輸入、候選或驗證結果無法取得時，停止發表可重現的比較結論。 |
| N — Non-Surprising Behavior 符合預期 | 允許改變與禁止改變的行為表，包含 API、資料、通知、順序與失敗路徑。 | 候選是否改變 HTTP Contract、狀態、通知次數、副作用順序、取消與錯誤語意。 | 契約測試、Smoke、行為差異與尚未覆蓋的風險。 | 發現未授權行為漂移，或高風險路徑沒有可用 Oracle 時，停止合併。 |

## Day 2 候選的逐項判讀

這份判讀由 User 執行，不使用五項加總分數。每一列只回答三件事：有什麼證據、證據支持到哪裡、還缺什麼。

| 原則 | 可查證據 | 判讀邊界 |
| --- | --- | --- |
| C — Context-Aware Code 情境感知 | Agent 讀取 `AGENTS.md`、README、既有測試與 Controller，並自行建立完成契約。 | Repository Context 足以支持局部重構；原始產品需求沒有明寫通知次數、副作用順序與非目標，這些邊界仍是 Agent 根據專案證據做出的推論。 |
| L — Localized Change 局部變更 | 最終只修改 `WorkItemsController.cs`；與 `Complete` Action 有關的一行額外整理在 Commit 前撤回。 | 本次單一變更理由成立。檔案數只是輔助證據，關鍵是留下的每一行都能對回逾期流程。 |
| E — Explicit Intent and Boundaries 意圖明確 | `dueIncompleteWorkItems`、具名私有方法與狀態常數改善閱讀路徑。 | 意圖有局部改善；Controller 仍直接協調 EF Core、時間、Entity 修改、通知與儲存。`Status` 仍是任意字串，`IReadOnlyCollection<WorkItem>` 也沒有讓其中的 Entity 變成不可修改。 |
| A — Auditable by Evidence 實據可審 | 模型、effort、Prompt、基準與候選 SHA、完整 Diff、兩次失敗、7／7 測試、Smoke 與人工 Review 都已保存。 | 本次結果具備可審查座標。SaaS 模型具有非決定性，這些座標支援重播與稽核，不能保證再次產生逐字相同的候選。 |
| N — Non-Surprising Behavior 符合預期 | 基準與候選通過相同 Gate；Smoke 都得到第一次處理 2 筆、通知 2 次，第二次處理 0 筆、仍通知 2 次。 | 已列入測試的行為沒有漂移證據；任意狀態字串、取消時機、通知例外、Save 失敗、併發與效能仍未被完整驗證。 |

## AI 自評與證據的分界

Agent 最終回覆中的句子先視為待查主張，再逐項尋找外部證據：

| Agent 主張 | 可否接受 | 查證方式 |
| --- | --- | --- |
| 「僅修改一個 Production 檔案」 | 接受 | 候選 Commit 與完整 Diff 顯示只修改 `WorkItemsController.cs`。 |
| 「未改變重複通知與通知早於儲存」 | 在已知行為範圍內接受 | 4 項逾期行為測試與 HTTP Smoke 支持目前列出的行為。 |
| 「沒有已知阻礙」 | 只當作 Agent 當下回報 | 人工 Review 仍列出字串狀態、責任位置、未知失敗與併發路徑；這句不能取代風險判斷。 |
| 「完成 Clean Code 重構」 | 限縮為局部可讀性改善 | Diff 支持命名與閱讀路徑改善，沒有證據支持責任與領域邊界已完成。 |

## 依風險調整證據重量

| 變更風險 | 最低證據重量 |
| --- | --- |
| 低風險局部整理 | 明確需求、起始 SHA、Focused Diff、最小相關驗證與人工接受理由。 |
| 會影響既有行為的修改 | 加上行為表、契約測試、完整測試、Smoke、失敗路徑與回復方式。 |
| 涉及資料、通知、安全、交易或併發 | 完整 CLEAN 審查，加上資料遷移或復原、重試與去重、授權、交易窗口、併發與正式人工驗收。 |

User 可以依輕量任務降低附件與 Gate 的數量，仍要保留需求、Diff 與驗證。高風險任務則需要更重的證據與人工決策，不能用同一張「測試全綠」摘要涵蓋所有風險。

## 可重新執行的座標

```
git show --stat series-behavior-baseline-v1
git show --stat day-02-sol-high-candidate-run-01
git diff series-behavior-baseline-v1..day-02-sol-high-candidate-run-01
```

- [系列行為基準](https://github.com/eric861129/AI-CleanCode-API-Demo/tree/series-behavior-baseline-v1)
- [Day 2 Sol／high 候選](https://github.com/eric861129/AI-CleanCode-API-Demo/tree/day-02-sol-high-candidate-run-01)
- [系列行為基準與候選完整 Diff](https://github.com/eric861129/AI-CleanCode-API-Demo/compare/series-behavior-baseline-v1...day-02-sol-high-candidate-run-01)

## 限制

- Day 3 沒有要求 AI 產生新的 Production 候選；文件錨點 `day-03-clean-contract` 代表協作契約，不代表新的程式碼版本。
- 本文件沒有驗證《無瑕的程式碼 第二版》第 17 章的逐段論述與頁碼。
- 本文件把 Day 2 已有證據套入 CLEAN，沒有因此新增測試覆蓋或消除 Day 2 已知缺口。
- CLEAN 是作者為 User 使用 AI Agent 開發提出的協作框架，不能歸因為 Uncle Bob、出版社或 OpenAI 的正式方法。
- CLEAN 審查不能取代 Clean Code 審查；證據完整的候選仍可能具有模糊命名、錯誤責任或難以維護的設計。
