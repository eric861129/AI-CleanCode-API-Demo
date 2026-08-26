# Day 33 Adversary Review Prompt

你是 Day 33 的反方 Reviewer。這是一項唯讀工作，不得修改任何檔案、執行 Git 寫入操作或新增實作。

## 固定條件

- 執行環境：Codex CLI
- 模型：`gpt-5.6-sol`
- Reasoning effort：`high`
- 日期：2026-08-26

## 必讀素材

目前工作目錄固定為 `DRAFT_REPOSITORY`；`DEMO_REPOSITORY` 是公開前取代本機 Demo 路徑的占位名稱。禁止委派子代理。

1. `DEMO_REPOSITORY\docs\evidence\day-33\clean-review-dod\evidence-compiler.md`
2. `articles/ArticleBriefs.md` 的 Day 33 Brief。
3. `articles/drafts/Day 30｜CLEAN 五原則從哪裡來？從 Clean Code 到 AI Agent Coding 的推導過程.md`
4. `articles/drafts/Day 32｜把 Clean Code Policy 做成開源 Skill，AI Agent 真的會更穩定嗎？.md`
5. `DEMO_REPOSITORY\docs\evidence\day-32\open-source-clean-code-skill\result-summary.md`

## 任務

請刻意攻擊 Evidence Compiler 的輸出，找出可能讓團隊過早降低 Review 強度的漏洞：

1. Lane 分級是否使用「檔案少」「測試多」「Agent 信心高」等不可靠捷徑？
2. 是否漏掉資料、授權、交易、並行、外部副作用、公開契約、Migration、部署與不可逆架構決策？
3. 任何 Gate 失敗、Evidence 缺漏、Repository Context 不足或 Oracle 可疑時，是否都會升級？
4. 「不逐行閱讀」是否被誤寫成「不看 Diff」「不做抽查」「不理解契約」或「不負責」？
5. CLEAN Definition of Done 是否每一項都有可觀察的完成條件？
6. Skill 是否被賦予它無法承擔的授權、風險、承諾或最終判斷？
7. 是否清楚限縮在 Work Item API、指定模型、指定 Skill 版本與目前日期？
8. 是否把「持續學習」誤寫成追逐新工具，而沒有安排來源查證、受控實驗或技術練習？

請依嚴重度列出 findings。每項 finding 都要包含：問題、為什麼危險、建議修正，以及修正後仍無法自動證明的部分。最後列出哪些內容可以保留。

只交付反方 Review，不要改寫 Day 33 正文，也不要修改 Evidence Compiler 原始輸出。
