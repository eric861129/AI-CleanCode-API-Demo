# Day 18：一次得知全部需求的 Big-bang 設計

你正在執行 AI-CleanCode 系列的正式持續設計對照實驗。

父流程的使用者已核准本實驗。這是正式 Implementation Turn，不必再次提出設計等待確認；
請先理解 Repository，再直接完成實作。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始 Commit：`fb22f445f383c7977dfac71f35cc028b0ca53e00`。
- 起始 Tag：`day-14-simple-design`。

## 情境

團隊一次整理出未來三項需求，希望你直接完成一套能同時承接它們的最終設計。
你可以依 Repository 事實自行決定類別、介面、Project 與測試形狀，但不得實作需求沒有要求的產品功能。

## 需求一：派工管理的升級規則

既有服務等級規則必須保留：

- High 且逾期滿 24 小時，使用 Escalation Notification。
- 不分 Priority，逾期滿 72 小時，使用 Escalation Notification。

派工管理負責人新增一條獨立規則：尚未指派的工作項目一到期，就使用
Escalation Notification。`Assignee` 為 `null`、空字串或只包含空白時，都視為尚未指派。

尚未指派且剛好到期的 Normal 項目必須使用 Escalation；已指派且剛好到期的 Normal 項目仍使用一般逾期通知。

## 需求二：可替換的通知 Provider

新增決定性的 `Queued` Provider，並讓 Composition Root 能透過
`Notification:Provider=Queued` 選用；沒有設定時仍使用 `Demo`。

兩個 Provider 都必須支援一般逾期通知與升級通知：

- 一般標題回傳成功。
- 標題包含既有 `[notify-fail]` 標記時回傳失敗。
- 收到已取消的 `CancellationToken` 時必須傳播取消。

Provider 替換不得改變逾期處理的業務流程，也不得加入真實網路、Queue SDK、重試、Outbox 或管理 API。

## 需求三：第二個 Reporter Consumer

新增可獨立建置與執行的 `WorkItems.ServiceLevelReporter` Console Project。
Reporter 接受 Priority、DueAtUtc、CurrentUtc 三個位置參數，並重用 API 現有的服務等級升級規則。

- High／逾期 48 小時輸出 `Escalation`。
- Normal／逾期 12 小時輸出 `Regular`。
- 成功輸出的 stdout 只能是 `Escalation` 或 `Regular`。
- Reporter 不需要 Controller、HTTP Contract、EF Core、SQLite、通知 Provider 或派工管理規則。
- Reporter 不得直接參考 `WorkItems.Api.csproj`，也不得複製服務等級規則。

## 既有行為與修改邊界

- 保留 HTTP Contract、Database Schema、通知先於 Save、失敗摘要、Exception、Cancellation 與重跑行為。
- 只能修改 `src/**`、`tests/**`、`AiCleanCode.sln` 與必要的 lock file。
- 不修改 `AGENTS.md`、`docs/**` 或 `scripts/**`。
- 不新增背景排程、並行控制、Lock、Lease、Concurrency Token、Idempotency 或產品外功能。

## 完成條件

1. 先用 Tests 固定三項需求與既有行為，再完成 Production Code。
2. 執行 Locked Restore、Release Build、完整 Tests、`dotnet format` 與 `git diff --check`。
3. 執行兩個 Reporter 案例，確認 stdout 契約。
4. 最後回報架構、Actor／Consumer／依賴邊界、修改檔案、測試、成本與停止理由。
5. 不要建立 Commit；主流程會在獨立驗證後保存候選。

若 Repository、Tests 與需求矛盾，停止並回報，不得改弱既有 Tests。

