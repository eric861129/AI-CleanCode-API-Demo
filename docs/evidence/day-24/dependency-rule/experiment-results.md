# Day 24 Dependency Rule 實驗結果

## 結論

本次接受以高階政策實際責任為範圍的 Dependency Rule。Day 23 的 Boundary Test 能阻止 `UseCases` 目錄引用 EF Core 與 SDK，卻漏掉位於 API 根目錄的 `OverdueWorkItemProcessor`。同一個 Processor 直接接收 `WorkItemsDbContext` 後，Build 與兩項 Architecture Test 仍然通過，形成可重現的假綠燈。

接受版本把 Processor、Port 與 `OverdueProcessingSummary` 收回 `WorkItems.Api.UseCases.OverdueProcessing`，由 Controller 在 HTTP 邊界映射既有 `ProcessOverdueResponse`。外層 Adapter 仍由 Composition Root 組裝，Use Case Source 不引用 ASP.NET Core、API Delivery Contract、EF Core、`DbContext`、EF Entity 或通知 SDK 型別。

## 固定條件

- 起點：`day-23-clean-boundaries^{}`／`3630a0adcd0de17c70b5740948dbb2b49f26dc47`
- 模型：`gpt-5.6-sol`
- Reasoning Effort：`high`
- Codex CLI：`0.145.0`
- 單一隔離 Git Worktree
- 不修改 HTTP Contract、SQLite Schema、Outbox、Retry、Cancellation、lost ACK、並行 Claim 或 Idempotency Key 語意
- 不新增套件、Migration、Assembly、微服務或部署 Artifact

## 三階段結果

| 階段 | 受控狀態 | 實際結果 | 判讀 |
| --- | --- | --- | --- |
| 假綠燈 | Processor 增加直接接收 `WorkItemsDbContext` 的建構式，舊測試不變 | Release Build 成功；Production Boundary Tests 2 項全部通過 | 舊規則只讀取 `UseCases` 目錄，根目錄 Processor 不在檢查集合 |
| 紅燈 | Processor 進入 Use Case Namespace，補強 Source／Namespace Rule，暫時保留 DbContext | Build 成功；3 項 Architecture Test 中 1 項失敗 | 失敗訊息列出 `WorkItems.Api.Data` 與 `WorkItemsDbContext`，證明規則已抓到同一個違規 |
| 真正綠燈 | 移除 DbContext；Processor 只依賴兩個 Port；Controller 映射 HTTP DTO | 最終 Architecture Test 4 項通過；完整測試 88 項通過 | 執行時仍能到達外層 Adapter，原始碼依賴則回到高階政策 |

第一次目標測試曾使用 xUnit v3 不支援的舊式 `--filter`，Runner 明確回報未知選項並執行零項測試。該次不列入任何綠燈證據；正式階段改用 `--filter-class`，並設定最低預期測試數，避免零測試誤判。

## 執行時控制流與原始碼依賴

執行時控制流會走向外層：

```text
Controller／Background Worker
  → IOverdueWorkItemProcessor
  → OverdueWorkItemProcessor
  → IOverdueWorkItemMarker
  → EfCoreOverdueWorkItemMarker → WorkItemsDbContext
  → INotificationOutboxDispatcher
  → EfCoreNotificationOutboxDispatcher
  → IWorkItemNotificationSender → Notification Adapter／SDK
```

原始碼依賴則透過 Port 反轉：

```text
Delivery／Composition Root ───────→ Use Cases
Persistence Adapter ─────────────→ Use Case Ports／Policies
Notification Adapter ────────────→ Notification Sender Port
Use Cases ───────────────────────→ BCL 與其他 Use Case 型別
Use Cases ──不依賴───────────────→ HTTP DTO／EF Core／DbContext／Entity／SDK
```

`Program.cs` 同時認識 Port 與具體 Adapter，負責在執行時完成綁定。高階政策不需要在 Source Code 中引用具體類別，也能透過動態派送執行外層實作。

## 跨邊界資料

接受版本的 `OverdueProcessingSummary`、`NotificationDispatchSummary` 與 `WorkItemNotification` 由 Use Case 擁有，只使用 `Guid`、字串、數值、`DateTimeOffset` 與陣列等 BCL 型別。

HTTP 專用的 `ProcessOverdueResponse` 留在 `Contracts`，由 Controller 在 Delivery 邊界映射。Use Case 不需要知道 ASP.NET Core 或對外 Response DTO，JSON 欄位與回傳語意保持不變。

## Architecture Test 的能力與限制

最終四項 Architecture Test 可重跑確認：

- 已列出的 API 協調器、Port、政策與跨界資料由 `WorkItems.Api.UseCases` Namespace 擁有。
- API Use Case Source 沒有指定的 Delivery、Framework、Persistence、Entity 或 SDK 引用。
- 獨立的 `WorkItems.ServiceLevel` 高階政策 Assembly 沒有外層 Project／Package Reference。
- 模擬通知 SDK 不反向引用 API Project。

這些測試不能理解所有 C# 與業務語意，也不能自動找到未加入保護清單的新高階型別。Source 字串掃描還可能因註解或同名詞彙產生誤判，因此仍須搭配行為測試與人工 Review。

小型單一 Assembly、型別不多且邊界穩定時，Source／Namespace Test 的成本較低。當高階政策持續增加、多人維護、違規反覆發生、手動清單難以維護，或需要編譯器強制 Project Reference 方向時，才值得升級為獨立 Assembly。

## Diff 與 Commit

- 接受 Commit：`bb157ed784732ad38a842a7c37b2faf870408a8b`
- Annotated Tag：`day-24-dependency-rule`
- Diff：9 個檔案，`+154／-35`
- Processor 檔案移入 `UseCases/OverdueProcessing`
- 測試：86 增至 88，新增 2 項 Architecture Test

## 主流程重新驗證

主流程沒有只採信 Agent 的完成訊息，另行重新執行：

| Gate | 結果 |
| --- | --- |
| `dotnet restore --locked-mode` | 通過 |
| Release Build | 通過，0 warning／0 error |
| 完整測試 | 88 項全部通過 |
| `dotnet format --verify-no-changes` | 通過 |
| 套件弱點掃描 | 未發現來源已知的弱點套件 |
| 系列 Smoke | 第一次處理 2 筆並嘗試 2 次通知；第二次皆為 0，沒有重複通知 |

## Session 成本

- 執行時間：834.135 秒
- Fresh Input Token：173,208
- Output Token：24,958
- Reasoning Token：10,719
- Command Call：91

Fresh Input 以 `Input Token - Cached Input Token` 計算。這是包含 Repository 探索、假綠燈、紅燈、修正與完整驗證的單次 Session，沒有同品質控制組，因此不能用來宣稱 Dependency Rule 一定節省 Token。

## 接受與不擴張的理由

本次接受 Source／Namespace Test，因為 API Use Case 仍在單一 Assembly、型別數量有限，而且已經出現一個真實掃描盲點。把協調器與摘要收回 Use Case Namespace，也讓規則的保護範圍能直接說明。

既有 `WorkItems.ServiceLevel` 已是獨立高階政策 Assembly，因此補上 Project Reference 規則，讓這條依賴方向交給編譯器與專案結構共同保護。

本次沒有再把所有 Use Case 拆成新的 Project。現在新增 Assembly 只會增加 Project Reference、DI、建置與跨 Project 導覽成本，尚未有多人維護或反覆違規的證據支持這項成本。

## 相關檔案

- [實驗規約](experiment-control.md)
- [完整 Prompt](prompts/dependency-rule-false-green-red-green.md)
- `runs/dependency-rule-run-01/raw.jsonl`
- `runs/dependency-rule-run-01/last-message.md`
- `runs/dependency-rule-run-01/run-metadata.json`

