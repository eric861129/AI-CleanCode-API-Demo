# Day 18：持續設計實驗控制

## 實驗問題

同一個 Codex `gpt-5.6-sol`／`high` Agent，從 Day 14 接受版本出發時，若一次得知
Day 15～17 的全部需求，會形成什麼架構？相較於需求逐步出現的既有 Commit 鏈，
兩條路線在 Clarity、Conciseness、Confirmability、Cohesion、回退能力與下一次修改面積上有何差異？

## 固定條件

- 日期：2026-08-24。
- Repository：`AI-CleanCode-API-Demo`。
- Model：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- Sandbox：隔離 Git Worktree 搭配 `danger-full-access`。正式 Run 會忽略 User Config，
  並停用 Plugins、Apps、Memory、多 Agent 與 Skill Search，避免與程式實驗無關的啟動載入。
- Big-bang 使用 3 個全新 Session。
- Baseline Commit：`fb22f445f383c7977dfac71f35cc028b0ca53e00`。
- Baseline Tag：`day-14-simple-design`。

## 兩條設計時間線

### 一次得知終局需求

Agent 在同一個 Session 同時取得三項壓力：

1. 不同 Actor 維護未指派升級規則。
2. 新增可替換的 `Queued` 通知 Provider。
3. 新增只重用 SLA 規則的獨立 Reporter Consumer。

Prompt 只提供需求與既有行為邊界，不指定 Day 15～17 已接受的類別、介面或 Project 形狀。

### 逐步接受真實回饋

沿用已完成且可追溯的接受 Commit：

1. Day 14：`fb22f445f383c7977dfac71f35cc028b0ca53e00`。
2. Day 15：`ccbc136daa59cfcd430d44ebd4cb62b57b4ab72d`。
3. Day 16：`5f596a62a9db82a0acaade6509579b449ebfcf61`。
4. Day 17：`76de5b546bd07179676423cb7e336ba20add2f95`。

這條路線包含每一日獨立的需求、測試、人工選擇與 Commit，因此不宣稱它只改變 Prompt 時機。

## 未預告的下一項壓力

Big-bang 代表版本與 Day 17 接受版本都會收到相同需求：新增可由設定啟用的
`BackgroundService`，讓排程 Worker 與既有 HTTP Action 共用同一個逾期處理 Use Case。

Day 18 只建立第二個執行入口並觀察修改面積，不加入 Lock、Lease、Concurrency Token、
Outbox、Idempotency 或 Exactly-once 宣稱。Day 19 才會用雙 Worker 實驗檢查競態與失敗窗口。

## 主流程驗收

- Locked Restore、Release Build、完整 Tests、Format、Diff Check 與 HTTP Smoke 通過。
- Big-bang 終點保留 Day 15～17 的既有行為契約。
- Reporter 的 High／逾期 48 小時案例輸出 `Escalation`。
- Reporter 的 Normal／逾期 12 小時案例輸出 `Regular`。
- Worker 預設停用；啟用後會使用既有逾期處理 Use Case，並傳遞 Cancellation。
- Worker 不複製升級、通知、儲存或錯誤統計規則。
- 不提前加入 Day 19 才要驗證的並行控制方案。

## Four Cs 與比較方式

- Clarity：需求意圖、執行入口與依賴方向能否直接讀懂。
- Conciseness：新增概念是否已被目前需求使用，是否出現預備未來的結構。
- Confirmability：每一步是否有獨立測試、Commit 與可重跑 Gate。
- Cohesion：類別與元件是否依真實 Actor、Consumer 與變更理由聚合。
- 回退能力：任一需求是否能回到前一個已驗證 Commit，而不連帶放棄其他需求。
- 修改面積：下一項 Worker 壓力需要碰觸的 Production／Test 檔案、行數與依賴。
- 執行成本：Fresh Input Token、Output Token、Tool Calls 與時間只作同品質候選的成本資料。

## 解讀限制

- Big-bang 與既有 Commit 鏈包含不同 Session、Prompt 與人工選擇，不能當成單一變因實驗。
- 小 Commit 不自動代表 Four Cs 改善；每項判斷都要能對回 Code、Test、依賴或 Git 證據。
- 一次設計不必然錯誤。Public API、Database Schema、法規、資料移轉與外部契約等不可逆風險，仍需要事前設計。
- 本案例是小型 .NET API，不把 Token、檔案數或結果外推成所有專案的通則。

## 啟動失敗紀錄

正式 Run 前曾以 `workspace-write` 啟動三個平行 Session，再以單一 Session 重試。
兩次都卡在 Windows Sandbox Helper，連 `Get-Location`、`git status` 或唯讀 Skill 檔案都無法完成，
且四個 Worktree 都維持零 Diff。原始輸出保留在 `runs/preflight-*-sandbox-failure-*`，
不列入 Big-bang 正式結果。後續正式 Run 改用上述隔離 Worktree 設定；因此本篇不會把
Day 18 Token 與先前不同 Runtime 設定的 Day 15～17 Token 當成單一變因比較。
