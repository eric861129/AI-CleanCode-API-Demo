# Day 33 Evidence Compiler Prompt

你是本系列最後一篇文章的 Evidence Compiler。這是一項唯讀工作，不得修改任何檔案、執行 Git 寫入操作或新增實作。

## 固定條件

- 執行環境：Codex CLI
- 模型：`gpt-5.6-sol`
- Reasoning effort：`high`
- 日期：2026-08-26
- 實驗性質：整理既有證據，不新增 Work Item API 功能

## 必讀素材

目前工作目錄固定為 `DRAFT_REPOSITORY`。Draft 內的路徑請從這個目錄解析；`DEMO_REPOSITORY` 是公開前取代本機 Demo 路徑的占位名稱。禁止委派子代理。

1. `articles/ArticleBriefs.md` 的 Day 33 Brief。
2. `articles/drafts/Day 01｜第三個參賽系列：我為什麼還想寫 AI 時代的 Clean Code？.md`
3. `articles/drafts/Day 12｜TDD、TCR 與小批次如何限制 AI 的修改？.md`
4. `articles/drafts/Day 19｜兩個 Worker 同時執行為什麼會重複通知？從 Race Condition 到 Outbox 與冪等設計.md`
5. `articles/drafts/Day 23｜Controller、EF Core 與第三方 SDK 都是外部細節：用六角形架構守住 Use Case.md`
6. `articles/drafts/Day 25｜AI 通過功能測試仍可能重複通知：如何同時審查行為與程式結構？.md`
7. `articles/drafts/Day 27｜小週期與持續改進如何阻止 AI 累積大批風險？.md`
8. `articles/drafts/Day 29｜AI 給出 48、84、156 小時：工程師如何把單點工期改成誠實估算？.md`
9. `articles/drafts/Day 30｜CLEAN 五原則從哪裡來？從 Clean Code 到 AI Agent Coding 的推導過程.md`
10. `articles/drafts/Day 31｜哪些 Clean Code Policy 值得離開 AGENTS.md，變成可重用 Skill？.md`
11. `articles/drafts/Day 32｜把 Clean Code Policy 做成開源 Skill，AI Agent 真的會更穩定嗎？.md`
12. `articles/docs/clean-code-second-edition-37-chapter-reading-guide.md` 的〈永遠不會停止學習〉與全書收束。
13. `articles/docs/day-12-ai-coding-testing-sources.md` 的兩則 Uncle Bob X 貼文查證邊界。
14. `DEMO_REPOSITORY\docs\evidence\day-30\clean-provenance\README.md`
15. `DEMO_REPOSITORY\docs\evidence\day-32\open-source-clean-code-skill\result-summary.md`

不要讀取 Day 32 的 `raw.jsonl`，結果摘要與文章已足以回答本次問題。

## 任務

請以繁體中文產出一份可供作者裁決的稽核報告：

1. 先區分「不逐行閱讀所有 Implementation」、「不 Review」與「不負責」三者。
2. 建立三條 Review Lane：
   - 低風險、機械化且可逆的聚焦 Review／證據抽查。
   - 中風險的契約與完整 Diff Review。
   - 高風險的逐行與跨邊界 Review。
3. 每條 Lane 都必須列出：適用範圍、最低必要證據、人工責任、升級條件，以及 Work Item API 的實例。
4. 把 CLEAN 五原則整理成一份 Definition of Done。每一項都要是 User 能執行或驗收的動作，不得假設 Agent 自己會負責。
5. 列出 Skill、`AGENTS.md`、Prompt、Tests／Gates 與工程師各自能承載及不能承載的責任。
6. 列出目前證據仍回答不了的問題，並為每項未知指定下一步：來源查證、受控實驗或技術練習。
7. 限縮結論到本系列已執行的 Work Item API、Codex GPT-5.6 Sol（high）、Clean Code AI Collaboration Skill `v0.1.0` 與現有證據；不得外推成所有 Repository 都能降低審查強度。
8. 清楚標示哪些是來源事實、哪些是本系列實驗觀察、哪些是作者工程判斷。

只交付稽核報告，不要撰寫 Day 33 正文，也不要替作者作最後決策。
