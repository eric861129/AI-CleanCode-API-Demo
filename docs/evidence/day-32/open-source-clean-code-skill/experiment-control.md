# Day 32 開源 Clean Code Skill 實驗控制

## 實驗目的

比較相同的 Codex GPT-5.6 Sol（high）在三種 Policy 提供方式下，完成同一項 Work Item API 需求時的行為正確性、結構品質與輸出穩定度：

1. 只提供 Repository Context，不額外提供系列 Clean Code Policy。
2. 將系列 22 份 Policy 全部附加到 `AGENTS.md`。
3. Repository Context 留在 `AGENTS.md`，通用判斷由固定版本的 `clean-code-ai-collaboration` Skill 提供。

三種條件各執行三次，共九個隔離 Session。只有行為與品質 Gate 相同的候選，才比較 Token、工具呼叫與執行時間。

## 固定條件

- 基準 Tag：`day-28-team-productivity`
- 基準 Commit：`65e68e7977dec0284cd9450d1a82a0f38c448db0`
- 模型：`gpt-5.6-sol`
- Reasoning effort：`high`
- 正式顯示名稱：Codex GPT-5.6 Sol（high）
- 每個 Run 使用獨立 detached Worktree。
- User config、Plugins、Apps、Memories、Multi-agent 與 Skill search 停用。
- 三組使用相同任務 Prompt、基準程式碼、Host Oracle、驗證指令與最多三十分鐘的執行窗口。
- `AGENTS.md` 與 Skill 是實驗 Fixture，不列入候選 Product Diff。
- Skill 條件固定版本、Git Commit、Tag、Skill tree 與 SHA-256。

## 唯一變因

唯一刻意改變的是通用 Clean Code Policy 的提供方式。三種條件都會取得相同的 Repository 專屬事實與相同需求；只有 Skill 條件能在 Repository 內發現 `clean-code-ai-collaboration`。

## 固定需求

在 Work Item API 新增重新排定到期時間的能力：

- Route 固定為 `PUT /api/work-items/{id:guid}/due-at`。
- Request JSON 固定為 `{ "dueAtUtc": "..." }`。
- 找不到 Work Item 時回傳 `404 Not Found`。
- `Completed` 工作項目不得重新排定，回傳 `409 Conflict`，資料不得改變。
- 新到期時間必須嚴格晚於 `TimeProvider.GetUtcNow()`；等於或早於目前時間時回傳 `400 ValidationProblemDetails`，資料不得改變。
- `Overdue` 工作項目成功重新排到未來後，狀態恢復為 `Open`。
- `Open` 工作項目成功重新排定後，狀態維持 `Open`。
- 成功時回傳既有 `WorkItemResponse`，不增加或刪除 JSON 欄位。
- 成功重新排定必須更新 `ConcurrencyToken`，並保留 `CreatedAtUtc`。
- 本功能不得建立、重新排定或傳送任何通知，也不得修改既有 Outbox 記錄。
- 不新增資料表、Migration、NuGet 套件、Project 或架構層。

## 事前 Host Oracle

Host Oracle 在 Agent 完成後才注入候選 Worktree，Agent 在實作期間無法讀取。Oracle 驗證：

- Overdue 與 Open 的成功路徑。
- `DueAtUtc == now` 的等號邊界。
- Completed 與不存在識別碼的拒絕路徑。
- `CreatedAtUtc`、`ConcurrencyToken`、通知嘗試與 Outbox 的副作用。
- 既有 Response 欄位與既有測試仍保持穩定。

## 判讀順序

1. Codex Session 是否完成且留下可檢查的 Commit／Diff。
2. Restore、Release Build、完整 Tests、Format 與 Smoke 是否通過。
3. Host Oracle 與架構守門是否通過。
4. 人工檢查 Context 誤判、無關 Diff、過度抽象、規則誤用與輸出缺漏。
5. 三次 Run 的實作落點、命名、抽象與失敗型態是否一致。
6. 只有前述品質相同時，才比較 Token、工具呼叫與執行秒數。

## 限制

- 九個 Session 只能描述這個 Repository、這項需求、這個模型版本與這組 Prompt。
- Agent 的執行時間不等於團隊交付時間。
- Skill 被載入不代表每條規則都會被遵守。
- Token 較少不代表設計較好；品質不同時不以效率指標排名。
- Skill 是本系列的開源工程成果，不是 Robert C. Martin 或出版社的官方工具。
