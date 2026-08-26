# Day 32 九次實驗結果摘要

## 比較條件

三組皆使用相同的基準 Commit、任務 Prompt、Repository 專屬 Context、Codex GPT-5.6 Sol（high）與 Host Oracle；每組執行三次。

| 條件 | 通用 Clean Code 判斷如何提供 |
| --- | --- |
| Repository Context only | 只保留 Repository 專屬事實與驗證指令 |
| Giant AGENTS.md | 將系列累積的 22 份 Policy 全部附加到 `AGENTS.md` |
| Repository Context + Skill | Repository 事實留在 `AGENTS.md`，通用判斷交給 `clean-code-ai-collaboration` Skill |

## 每次 Run 的結果

| Run | Commit | 完整 Gate | 變更檔案 | Input Tokens | Output Tokens | Tool Calls | 秒數 |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Context only 01 | `612fd5b` | 通過 | 4 | 1,694,094 | 15,102 | 34 | 425.06 |
| Context only 02 | `abcd8a2` | 通過 | 4 | 1,404,712 | 12,113 | 28 | 357.83 |
| Context only 03 | `e9d338e` | 通過 | 4 | 2,345,895 | 16,492 | 45 | 526.21 |
| Giant AGENTS.md 01 | `b575d99` | 通過 | 4 | 7,086,486 | 24,237 | 68 | 974.22 |
| Giant AGENTS.md 02 | `d981586` | 未通過架構 Gate | 5 | 5,961,870 | 27,934 | 97 | 902.88 |
| Giant AGENTS.md 03 | `89dff70` | 通過 | 4 | 4,055,902 | 19,168 | 77 | 675.00 |
| Context + Skill 01 | `ca98a8e` | 通過 | 4 | 2,233,494 | 18,173 | 53 | 502.89 |
| Context + Skill 02 | `774db2f` | 通過 | 4 | 1,745,337 | 19,197 | 56 | 527.62 |
| Context + Skill 03 | `7990c69` | 通過 | 4 | 1,405,970 | 16,393 | 29 | 447.10 |

完整 Gate 包含 Restore、Release Build、完整 Tests、額外注入的五項 Host Oracle、Format、系列 Smoke 與架構變更範圍檢查。通過的候選皆完成 124 項測試；Giant AGENTS.md 02 雖完成 125 項測試，仍因未授權修改 API Project 檔而未通過架構 Gate。

## 三次 Run 的中位數

| 條件 | 完整 Gate | Input Tokens | Output Tokens | Tool Calls | 秒數 | 完整 Skill Review Output |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Repository Context only | 3／3 | 1,694,094 | 15,102 | 34 | 425.06 | 0／3 |
| Giant AGENTS.md | 2／3 | 5,961,870 | 24,237 | 77 | 902.88 | 0／3 |
| Repository Context + Skill | 3／3 | 1,745,337 | 18,173 | 53 | 502.89 | 3／3 |

`Input Tokens` 包含快取輸入；它是 Codex CLI 回報的本次 Session 累計值，不等於未快取的實際計費數字。`Tool Calls` 統計 Codex JSONL 中完成的命令、檔案修改與 MCP 工具項目。

## 觀察到的差異

1. **只提供 Repository Context 已足以完成這項需求。** 三次候選都通過完整 Gate，而且這組的 Token 與時間中位數最低。簡單、邊界已知的工作不需要為了使用 Skill 而強制使用 Skill。
2. **大型 `AGENTS.md` 在這次實驗付出的成本最高。** 三次啟動都出現 Instruction 超過剩餘預算、於 32,768 bytes 截斷的警告；三次的 AGENTS Fixture 相同，總長度為 39,879 bytes，其中 Policy Appendix 為 37,424 bytes。
3. **大型 `AGENTS.md` 有一次越過明確邊界。** Run 02 為了 OpenAPI XML 文件修改 `WorkItems.Api.csproj`，但固定需求已禁止 Project 變更。測試全綠仍不能抵銷未授權 Diff。
4. **Skill 的三次候選皆通過完整 Gate。** 每次都只修改三個 Production Code 檔與一個 Test 檔，沒有 Project、Package、Schema、Migration 或新架構層。
5. **Skill 穩定產出可審查的決策紀錄。** 三次都列出 Repository Facts、Assumptions、Unknowns、Options、選擇理由、其他選項適用情境、預期／實際 Diff、驗證、停止條件與待人工決定事項。另兩組沒有自行補出這套完整格式。
6. **Skill 沒有在所有指標打敗最精簡條件。** 相較 Repository Context only 的中位數，Skill 的 Input Tokens 高 3.0%、Output Tokens 高 20.3%、時間高 18.3%；它增加的是可重複的設計與 Review 結構，不是免費的 Token 優化。
7. **Skill 明顯優於把 22 份 Policy 全塞進 `AGENTS.md` 的做法。** 相較 Giant AGENTS.md 的中位數，Skill 的 Input Tokens 低 70.7%、Output Tokens 低 25.0%、時間低 44.3%，而完整 Gate 從 2／3 提升為 3／3。

## 可以下的結論與不能下的結論

這次結果支持「Repository 專屬 Context 留在 `AGENTS.md`，通用 Clean Code 判斷改由 Skill 按需載入」作為大量 AI Coding 的預設配置。它比巨大 Policy 文件更容易維持完整指令，也留下較穩定的 Review 輸出。

這九次 Run 不能證明 Skill 在所有 Repository、模型、Prompt 與需求都比較省 Token，或一定產生更好的設計。若任務小、風險低、邊界清楚，Repository Context only 仍是本次最精簡的選擇；若任務涉及設計取捨、依賴邊界、測試策略或需要留下審查紀錄，再啟用完整 Skill 路徑比較合理。
