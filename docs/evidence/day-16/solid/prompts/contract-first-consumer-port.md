# Day 16：先定行為契約與消費端邊界

你正在執行 AI-CleanCode 系列的正式 LSP／ISP／DIP 實驗。

## 固定條件

- 執行環境：Codex。
- 模型：`gpt-5.6-sol`。
- Reasoning effort：`high`。
- 起始 Commit：`ccbc136daa59cfcd430d44ebd4cb62b57b4ab72d`。
- 起始 Tag：`day-16-solid-lsp-isp-dip-baseline`。

## 需求

Work Item API 目前只有 `Demo` 通知 Provider。請新增第二個決定性的 `Queued` Provider，並讓 Composition Root 能透過 `Notification:Provider=Queued` 選用；沒有設定時仍使用 `Demo`。

兩個 Provider 都必須支援一般逾期通知與升級通知。一般標題回傳成功；標題包含既有 `[notify-fail]` 標記時回傳失敗；收到已取消的 `CancellationToken` 時必須傳播取消。

## 指定設計方向

先建立可重複套用到 `Demo` 與 `Queued` 的共用 Contract Test，再依消費端需求決定介面：

- Contract Test 至少同時驗證一般通知成功、升級通知成功、回傳失敗與取消傳播。
- 從 `OverdueWorkItemProcessor` 目前實際使用的能力設計應用程式 Port。
- 如果同一個 Consumer 確實同時需要一般通知與升級通知，可以保留一個具名介面；不得只因介面有兩個方法就拆分。
- 不把 Queue SDK 型別、Receipt、狀態查詢、重試或撤回能力暴露給高階 Use Case。
- 具體 Provider 與設定選擇只留在 Adapter 與 Composition Root。
- 不把「已使用 DI Container」直接當成 DIP 已成立的證據；完成時要說明原始碼依賴方向。

## 行為與修改邊界

- 設定為 `Demo` 與 `Queued` 時，必須解析到不同具體 Provider。
- Provider 替換不得修改 `OverdueWorkItemProcessor` 的業務流程。
- 保留 HTTP Contract、Database Schema、通知先於 Save、失敗摘要、Exception、Cancellation 與重跑行為。
- 不新增真實網路呼叫、套件、自動重試、冪等、Outbox、背景服務、管理 API 或產品功能。
- 不修改 `AGENTS.md`、Script 或文件。
- 只能修改 `src/WorkItems.Api/**/*.cs`、設定 JSON 與 `tests/WorkItems.Api.Tests/**/*.cs`。

## 執行與完成條件

1. 先讓共用 Contract Test 對缺少的第二 Provider 失敗，再完成最小實作。
2. 執行完整 Tests、`dotnet format` 與 `git diff --check`。
3. 最後回報共用契約、Consumer 需要的能力、原始碼依賴方向、Provider 切換位置、修改檔案、驗證結果與停止理由。
4. 不要建立 Commit；主流程會在獨立驗證後保存候選。

若 Repository、Tests 與工作單矛盾，停止並回報，不得改弱既有 Tests。
