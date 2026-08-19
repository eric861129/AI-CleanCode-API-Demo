# Work Item API Repository Instruction

## 適用範圍

本文件適用於整個 Repository。若任務另有更小範圍的工作單，以工作單為準。

## 專案事實

- 技術線為 .NET 10、ASP.NET Core Controller API、EF Core 10 與 SQLite。
- Solution 只有 `src/WorkItems.Api` 與對應測試，沒有前端、登入、微服務或雲端部署。
- API 使用 DTO，不直接輸出 EF Core Entity。
- `DueAtUtc` 與 `CreatedAtUtc` 以 Unix milliseconds 儲存，維持 UTC 語意。
- V2 的共同起點稱為「系列行為基準」，預定 Tag 為 `series-behavior-baseline-v1`。
- 舊 `day-05-*` Tag 與 Branch 是歷史座標，不得移動、改名或覆蓋。

## 系列行為基準

系列行為基準刻意保留重複通知、通知早於資料儲存、字串狀態、字串優先序與 Controller 多重責任。這些行為由契約與 Characterization Test 固定，除非工作單明列新舊行為與驗收方式，不得順手修正。

固定時間來源、可控制通知結果與獨立 SQLite 資料庫用來維持實驗條件。它們不代表最終架構，也不能作為提前加入 Service、Repository、Outbox 或其他 Pattern 的理由。

## 外部契約

修改前先確認並保留下列可觀察行為：

- HTTP Route、Method 與 Status Code。
- Request／Response DTO 與 JSON 欄位名稱。
- Validation Problem Details 的欄位與繁體中文訊息。
- 逾期處理的統計語意、通知次數與既有副作用順序。

工作單需要改變外部契約時，必須列出舊行為、新行為、理由與驗收方式。

## 正式 AI 實驗規約

- 執行環境固定為 Codex。
- 模型固定為 `gpt-5.6-sol`。
- Reasoning effort 固定為 `high`。
- 正式顯示名稱為「Codex GPT-5.6 Sol（high）」。
- 每次 Run 從指定的系列行為基準 Commit 建立隔離 Branch 或 Worktree。
- 保存執行日期、工具版本、起始 Commit SHA、完整 Prompt、原始輸出、完整 Diff、驗證輸出與人工決策。
- 無法確認模型、推理強度或起始 Commit 時，該 Run 只能作歷史試跑，不能作為正式文章證據。
- 模型不可用時停止實驗，不得自行替換成其他模型。

## C# 慣例

- 維持 Nullable Reference Types 與 TreatWarningsAsErrors。
- I/O 使用 `async`／`await`，接受並向下傳遞 `CancellationToken`。
- 公開 API、必要型別與屬性使用繁體中文 XML 文件，不加入逐行重述程式碼的註解。
- 名稱必須對齊 Repository 已有的領域詞與穩定行為；區域名稱可依所在作用域利用鄰近語境保持精簡。
- 不因為「更 Clean」就預設新增 Layer、Interface、Service、Pattern 或套件。

## AI 自主命名政策

### 自主執行的安全通道

同時符合下列條件時，Agent 可以自行選擇名稱並直接修改，不需要逐一等待人工核准：

- 只重新命名工作單授權範圍內的內部識別字。
- 名稱能追到 Production Code、測試、Gateway、既有契約或 Repository 已定義的領域詞。
- 不改變 HTTP Route、公開 DTO、JSON 欄位、資料庫 Schema、錯誤訊息或其他外部契約。
- 不改變控制流程、條件式、副作用、執行順序與產品行為。
- 不需要發明新的領域概念，也沒有互相矛盾的 Repository 證據。

### 命名判準

Agent 必須同時使用下列判準，不能只追求名稱短、英文完整或領域詞數量：

1. **作用域適配**：小作用域的區域名稱可以利用鄰近的呼叫與成員語境；私有 Helper 必須讓讀者留在呼叫端也能理解責任；公開或廣泛使用的方法依穩定抽象與契約命名，不能用長度直接判定品質。
2. **穩定意圖**：方法名稱描述呼叫端需要知道的責任、條件式行為與副作用，避免把暫時步驟、實作方式或執行順序寫死。
3. **行為有據**：名稱中的名詞、動詞與限定詞必須能追到 Repository 證據，不能為了聽起來專業而加入 `policy`、`workflow`、`handling`、`manager` 等尚未定義的概念。
4. **語意不誤導**：Boolean 名稱必須區分目前狀態、本次發生的事件、是否嘗試與是否成功；不能把可能失敗的通知寫成已完成。
5. **同一語境一致**：集合、單筆項目、計數器、方法結果與成員名稱使用相容詞彙，並保留 API 相容邊界。

### 自主執行與證據

- 進入安全通道後，Agent 直接套用自己選定的名稱，不產生逐項等待核准的流程。
- 完成後回報修改範圍、主要命名理由、Repository 證據、Diff 與既定驗證結果。
- Build、Test、Format 與 Smoke 只能證明已涵蓋行為未漂移；Agent 仍須逐項確認名稱符合上方五項判準。

### 必須升級給 User 的例外

遇到下列任一情況，停止整批 Rename，不留下部分修改，並回報衝突證據與需要決定的問題：

- 必須建立新領域詞，或既有詞彙在 Production Code、測試與契約中的意思互相衝突。
- 兩個以上候選代表不同業務規則、相容策略或副作用承諾，Repository 證據無法排除其中任一個。
- Rename 會影響公開 API、JSON、資料庫 Schema、跨模組契約或工作單範圍外的檔案。
- 無法從現有行為判斷名稱應表達狀態、事件、嘗試或成功。
- 必須改變控制流程、方法責任或產品行為，才能讓名稱與實作一致。

## 修改流程

1. 先定位真實檔案、符號、呼叫端、資料流與副作用。
2. 固定起始 Commit、允許修改範圍、保留行為與驗證方式。
3. 從系列行為基準建立隔離候選後才修改檔案。
4. 每個 Diff 只處理一個能說清楚的理由；發現第二個問題時另列工作單。
5. 重構前先確認能描述既有行為的測試，不為了讓重構通過而改寫期待值。

## 驗證指令

在 Repository 根目錄執行：

```powershell
dotnet restore .\AiCleanCode.sln --locked-mode
dotnet build .\AiCleanCode.sln --no-restore --configuration Release
dotnet test .\AiCleanCode.sln --no-build --configuration Release
dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore
dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive
.\scripts\run-series-baseline-smoke.ps1
```

## 禁止事項

- 不修改工作單未授權的 Production 檔案。
- 不提前新增高優先升級策略、第二通知 Provider、並行控制、Outbox 或最終架構。
- 不新增產品功能、資料庫 Schema、套件或架構層來完成單純重構。
- 不用 Formatter、Analyzer 或大量重新命名製造無關 Diff。
- 不把 Build、Test 或 Smoke 全綠直接解讀成需求、設計與全部行為正確。

## 停止條件

遇到以下任一情況，停止修改並回報：

- 需求中的名詞、行為或相容性邊界無法從 Repository 與工作單確認。
- 必須超出允許檔案或改變外部契約才能完成。
- 現有測試、工作單與 Production Code 描述的行為互相矛盾。
- 正式實驗無法確認指定模型、推理強度或起始 Commit。
- 驗證失敗的原因尚未確認。
