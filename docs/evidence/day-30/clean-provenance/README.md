# Day 30｜CLEAN 來源矩陣與反方 Review

## 文件目的

本文件保存 Day 30 的來源追溯結果，回答作者如何從 Clean Code 的品質觀念、Uncle Bob 公開貼文、AI Coding 經驗與本系列個案，整理出由 User 負責的 CLEAN 五原則。

這是文件型來源稽核，沒有修改 Production Code，也沒有新增模型效能比較。第一輪由 AI 擔任 Evidence Mapper，整理來源與代表個案；第二輪改以反方 Reviewer 檢查錯誤歸因、一對一硬配及證據缺口。兩輪位於同一項文章整理工作，不視為相互獨立的實驗。

## 來源邊界

| 來源類型 | 本次使用範圍 | 無法支撐的主張 |
| --- | --- | --- |
| Robert C. Martin《無瑕的程式碼 第二版》 | Code、Design、Architecture、Craftsmanship 的品質觀念與工程責任。 | CLEAN 五原則出自本書，或作者認可 CLEAN。 |
| Robert C. Martin 兩則 X 貼文 | 減少逐行閱讀 Agent Code，改以測試、結構與品質關卡驗收的公開工作方式。 | 所有 Repository 都能免除逐行 Review，或貼文提出 CLEAN。 |
| Day 2～29 文章與公開 Evidence | Work Item API 在命名、函式、測試、設計、並行、架構、團隊與估算情境中的結果。 | 個案能代表所有模型、技術棧、團隊與風險。 |
| 作者 AI Coding 經驗 | CLEAN 的問題分類、User 責任、中文名稱、Review 問題與停止條件。 | 已由獨立研究證實，或已涵蓋所有 AI Coding 風險。 |

## CLEAN 來源矩陣

| CLEAN | Clean Code 品質基礎 | AI Coding 問題 | User 責任 | 代表個案 |
| --- | --- | --- | --- | --- |
| C — Context-Aware Code 情境感知 | 有意義的命名、領域語言、簡單設計、架構邊界、團隊合作。 | Agent 以常見模式補完缺少的 Repository 事實。 | 查證需求、Repository 規則、領域語言、既有行為、團隊與部署情境；證據不足時標示未知。 | Day 2 模糊清理、Day 10 Model Role、Day 22 邊界升級條件、Day 28 團隊拓樸。 |
| L — Localized Change 局部變更 | 小而聚焦、單一改變理由、持續設計、小週期。 | 順手重構、過度拆分、大批修改會擴大錯誤與回復範圍。 | 定義單一變更理由、允許與禁止範圍、Checkpoint 與停止條件。 | Day 4 局部整理、Day 7 函式拆分、Day 9 分段 Commit、Day 27 小週期。 |
| E — Explicit Intent and Boundaries 意圖明確 | 命名、型別、物件角色、SOLID、元件原則、Dependency Rule。 | Agent 自行推論 Model 角色、行為契約、依賴與副作用順序。 | 明確定義名稱語意、資料角色、狀態、依賴方向、跨界資料、錯誤與副作用。 | Day 5 命名、Day 10 Model Role、Day 16 行為契約、Day 21 獨立性、Day 24 Dependency Rule。 |
| A — Auditable by Evidence 實據可審 | 測試紀律、驗收測試、可重複的證明、小週期、誠實估算。 | Agent 自我報告可能省略失敗、環境限制、未測風險與人工取捨。 | 保存 Prompt、執行條件、起始版本、Diff、原始驗證、失敗紀錄、人工決策與未知。 | Day 12／13 測試、Day 19 並行時間線、Day 25 反證、Day 26 Evidence Packet、Day 29 估算來源。 |
| N — Non-Surprising Behavior 符合預期 | 測試、行為契約、並行、架構獨立、不造成傷害。 | 內部重構可能改變 HTTP Contract、資料、通知、順序、取消與失敗路徑。 | 先定義可觀察行為與禁止變更項目，再依風險建立 Unit、Acceptance、E2E、契約與並行驗證。 | Day 13 邊界測試、Day 16 Provider 替換、Day 19 重複通知、Day 23／24 架構重組、Day 25 重送行為。 |

## 代表個案與公開座標

| 問題 | 公開來源 | 能支撐的判斷 |
| --- | --- | --- |
| 模糊 Clean Code 指令讓 Agent 自行補完範圍 | [Day 2 Evidence](../../day-02/sol-high-candidate-run-01.md) | C、L、E 的形成起點，但候選本身沒有證明三項原則。 |
| Naming Policy 讓 Agent 依 Repository 規則自主命名 | [Day 5 Evidence](../../day-05/naming-comparison.md) | E 可以被寫成可重複規則；仍無法保證所有名稱符合每個團隊偏好。 |
| 分段驗證與小週期限制尚未驗證的修改 | [Day 9 Evidence](../../day-09/cleaning-cycle/experiment-control.md)、[Day 27 Evidence](../../day-27/small-cycles-improvement/) | L 與 A 能限制風險範圍並留下回復位置；不表示一次重寫永遠較差。 |
| Model Role 與 E2E 固定資料及行為邊界 | [Day 10 Evidence](../../day-10/objects-data-structures/experiment-control.md) | E 定義角色，N 保護外部答案；無法支撐所有 CRUD 都需要多套 Model。 |
| 測試、Mutation 與 24 小時等號邊界 | [Day 13 Evidence](../../day-13/) | 全綠只代表目前 Oracle 涵蓋的行為，A 與 N 不能只靠測試數量判定。 |
| 並行與通知失敗窗口 | [Day 19 Evidence](https://github.com/eric861129/AI-CleanCode-API-Demo/tree/day-19-concurrency-race/docs/evidence/day-19/concurrency) | N 必須包含外部副作用與失敗路徑，A 需要保存可重建的時間線。 |
| 架構邊界與依賴方向 | [Day 23 Evidence](../../day-23/)、[Day 24 Evidence](../../day-24/) | C、E、N 同時參與邊界判斷；資料夾或 Project 數量不是充分證據。 |
| 固定 Commit 與 Evidence Packet | [Day 26 Evidence](../../day-26/repeatable-proof/) | A 要求可重跑座標與原始輸出；重跑不保證 SaaS 模型逐字重現。 |
| AI 單點估算與 Repository 校準 | [Day 29 Evidence](../../day-29/honest-estimation/) | A 也適用於假設、未知與更新條件；不代表校準範圍已成為交付承諾。 |

## 反方 Review 紀錄

| 第一輪可能主張 | 反方問題 | 最終裁決 |
| --- | --- | --- |
| 每個 CLEAN 字母可對應一個主要章節。 | 命名同時影響 C、L、E；測試同時影響 C、A、N。為何要強制一對一？ | 拒絕。改採跨章節、跨案例的多對多來源矩陣。 |
| Day 2～29 已證明 CLEAN 涵蓋 AI Coding 的主要風險。 | 單一 Work Item API 沒有涵蓋安全、隱私、授權、成本與所有技術棧。 | 拒絕。矩陣只解釋框架形成過程，不宣稱完整 Coverage。 |
| CLEAN 來自第二版的四層品質觀念。 | 這句容易讓讀者以為書中已提出五原則，忽略作者的原創整理。 | 限縮。第二版提供品質基礎；CLEAN 的名稱、分類與 User 責任屬作者定義。 |
| 把 CLEAN 寫進 Prompt 後，Agent 可以自行遵守。 | 誰確認 Context、接受風險、解讀證據並做最後決策？ | 拒絕。CLEAN 約束 User 操作 Agent 的方式，工具只能協助執行部分規則。 |
| Clean Code 風格一定會節省 Token。 | 系列個案同時存在長名稱、抽象層與更多工具呼叫成本，沒有跨任務統計。 | 拒絕。只保留「可能降低錯誤搜尋與理解成本」的待驗證假設。 |

## 本次結論與限制

1. CLEAN 是作者原創的 User 協作框架，沒有直接出現在《無瑕的程式碼 第二版》或兩則 X 貼文中。
2. Clean Code 規範產出的 Code、Design、Architecture 與 Craftsmanship；CLEAN 規範 User 如何提供情境、限制範圍、說清楚邊界、要求實據並保護行為。
3. 五項 CLEAN 是多對多的 Review 視角，沒有固定順序，也不該被當成五項可互相抵銷的分數。
4. 本矩陣只說明作者如何從既有來源與個案形成 CLEAN，不證明五項原則已涵蓋所有 AI Coding 風險。
5. 本次沒有 Production Code Diff、Token 比較或新的候選接受決策。

## 公開來源

- Robert C. Martin，[2026-04-14 X 貼文](https://x.com/unclebobmartin/status/2044114698451476492)。
- Robert C. Martin，[2026-07-23 X 貼文與討論串](https://x.com/unclebobmartin/status/2080257779395154409)。
