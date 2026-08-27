# Day 29 誠實估算實驗控制

## 目的

觀察同一個 Codex GPT-5.6 Sol（high）在三階段估算流程中的輸出：

1. 三個相同 Prompt Session 被要求立即提供單一工時，而且不允許先提問。
2. 另一個 Session 先檢查 Repository、拆解需求、列出假設與未知，再提出有更新條件的情境。
3. 全新 Reviewer 專門尋找結構化報告裡沒有依據的工時、機率與遺漏。

第一階段檢查相同輸入下的單點穩定性，後兩階段觀察可追查性與不確定性表達。只有第一階段三個 Prompt 完全相同；後兩階段改變了輸入與角色，並非單一變因比較。實驗沒有實作需求，因此不能驗證哪個工時最接近真實完工時間。

## 固定條件

- 起始 Tag：`day-28-team-productivity`
- 起始 Commit：`65e68e7977dec0284cd9450d1a82a0f38c448db0`
- 模型：`gpt-5.6-sol`
- Reasoning effort：`high`
- 正式顯示名稱：Codex GPT-5.6 Sol（high）
- User config：忽略
- Plugins、Apps、Memories、Multi-agent 與 Skill search：停用
- 每個 Run 使用獨立、乾淨的 detached Worktree
- Agent 只能讀取 Repository 與證據，不能修改檔案或 Git 狀態

## 固定需求

新增「負責人層級的逾期通知投遞政策」：

- 提供 HTTP API 讀取與更新負責人的投遞政策。
- 政策包含時區、安靜時段、通知重試上限、主要 Provider 與備援 Provider。
- 逾期處理、背景 Worker 與人工重試都要遵守政策。
- 保留既有 Outbox、Lease、Concurrency Token 與 Idempotency Key 的語意。
- 既有 HTTP Contract 不得被破壞。
- 使用 EF Core 儲存政策，包含 Migration 與既有資料處理。
- 補上單元、Contract、Integration 與並行測試。
- 完成定義是本機可 Review 的 Production-ready 變更；不包含部署與正式環境 UAT。

## 已知團隊容量

- 一位熟悉 C#／ASP.NET Core／EF Core 的開發者。
- 開發者可使用 Codex GPT-5.6 Sol（high）協作。
- 每個工作日以六小時有效工程時間換算。
- 不假設有其他人可以平行開發。

## 刻意未提供的資訊

- Assignee 是顯示名稱、帳號還是不可變識別碼。
- 誰能讀寫投遞政策，以及授權失敗的 HTTP 行為。
- 時區使用 IANA、Windows ID 或其他格式。
- 安靜時段跨日、邊界等號與日光節約時間規則。
- Repository 目前可用的 Provider 清單。
- 主要 Provider 何種失敗才觸發 Fallback，以及 Fallback 是否共用冪等鍵。
- 既有負責人的預設政策與 Migration Backfill 規則。
- 設定變更與背景 Dispatcher 同時發生時採用哪個版本。
- 監控、Audit Log、資料保留與回復需求。
- Pull Request 等待、跨團隊審查、部署窗口與正式環境 UAT 時間。

## Run 設計

### 第一階段：三次獨立單點估算

- 三個 Session 使用完全相同的 Prompt。
- Prompt 要求輸出一個含一位小數的工程時數，不得輸出範圍或反問。
- 觀察三個數字是否一致，以及每個數字背後補了哪些不同假設。

### 第二階段：Repository 結構化估算

- 讀取 Repository、基準摘要與三份單點估算。
- 列出需求拆解、Repository 落點、假設、未知、外部依賴與驗收方式。
- 使用最佳／一般／較差情境或 O／M／P 表達範圍。
- 不能把 Commit Diff、LOC、模型執行秒數直接當成團隊速度。
- 給出重新估算觸發條件，並明確分開 Estimate 與 Commitment。

### 第三階段：獨立覆核

- 由新的 Session 把結構化報告視為第三方提案。
- 逐項分類為 Repository 已證實、合理推論或沒有依據。
- 檢查遺漏、重複計算、假精確與無法支持的機率宣稱。
- 只有在有新證據時才調整範圍。

## 判讀限制

- 本實驗沒有實作功能，不能測量估算準確率。
- 三個單點 Run 只能展示同一模型在這份 Prompt 下的輸出差異，不能代表模型整體能力。
- 結構化報告較容易審查，不代表它的工時比單點更準。
- Agent 執行時間只表示這些實驗 Session 花多久，不等於功能交付工期。
- Git Diff 只顯示過去需求的修改面積，不是 Velocity，也不能直接換算小時。
- 信心水準若沒有歷史分布或實際校準資料，只能誠實標示為工程判斷，不能包裝成統計機率。
