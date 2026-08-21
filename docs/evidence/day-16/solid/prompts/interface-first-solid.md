# Day 16：先拆小介面的 SOLID 指令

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

請優先以 SOLID 的 LSP、ISP、DIP 整理通知邊界：

- 先依一般逾期通知與升級通知兩種角色拆成小型介面。
- `OverdueWorkItemProcessor` 依賴拆分後的抽象，不依賴具體 Provider。
- 保留 `INotificationGateway` 作為 Provider 同時具備兩種通知能力的組合介面，讓 Composition Root 能以單一抽象切換完整 Provider；該介面可繼承兩個小型介面。
- `Demo` 與 `Queued` 都能替換到相同抽象後方。
- Composition Root 負責選擇具體 Provider。

不要因為兩個抽象目前由同一個 Provider 實作，就重新合併成單一介面；本工作單要觀察方法級介面拆分在這個情境下的實際成本。

## 行為與修改邊界

- 設定為 `Demo` 與 `Queued` 時，必須解析到不同具體 Provider。
- Provider 替換不得修改逾期處理的業務規則。
- 保留 HTTP Contract、Database Schema、通知先於 Save、失敗摘要、Exception、Cancellation 與重跑行為。
- 不新增真實網路呼叫、套件、自動重試、冪等、Outbox、背景服務、管理 API 或產品功能。
- 不修改 `AGENTS.md`、Script 或文件。
- 只能修改 `src/WorkItems.Api/**/*.cs`、設定 JSON 與 `tests/WorkItems.Api.Tests/**/*.cs`。

## 執行與完成條件

1. 先新增或調整 Tests，再完成實作。
2. 分別驗證兩個 Provider 能履行兩個小型介面的行為。
3. 執行完整 Tests、`dotnet format` 與 `git diff --check`。
4. 最後回報介面拆分、Provider 切換位置、修改檔案、驗證結果與停止理由。
5. 不要建立 Commit；主流程會在獨立驗證後保存候選。

若 Repository、Tests 與工作單矛盾，停止並回報，不得改弱既有 Tests。
