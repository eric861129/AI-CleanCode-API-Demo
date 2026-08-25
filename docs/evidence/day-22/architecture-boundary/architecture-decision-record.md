# ADR：目前保留通知接縫，等跨團隊套件壓力出現再升級 Plugin Assembly

- 狀態：Accepted
- 決策日期：2026-08-24
- 系列基準：`day-21-independence`／`7f7b245d8493472eb6a2df833a385ed1ddda8625`
- 系列接受標籤：`day-22-architecture-boundary`

## 情境

Notification Delivery 已透過 `IWorkItemNotificationSender` 呼叫 Demo／Queued Provider，具體型別只在 Composition Root 依設定選擇。未來可能加入第三個 Provider，但目前仍由同一團隊維護、使用同一版本、隨同一個 ASP.NET Core Host 建置與部署。

現在沒有下列需求：

- Provider 獨立套件與版本。
- 跨團隊穩定契約。
- 獨立程序、故障隔離或資源配置。
- 獨立部署、擴充、回復或值班責任。

## 決策

目前保留現有 Consumer Port、兩個 Provider 與 Composition Root，不新增 Production Code、Dependency Test、Class Library、動態 Loader 或部署單位。

`day-22-architecture-boundary` 與 `day-21-independence` 指向同一個 Code Commit。零 Diff 是本次架構決策的結果，不是遺漏實作。

## 現在取得的保護

- Notification Delivery 只依賴通知能力，不依賴 Demo／Queued 具體型別。
- Provider 由 Composition Root 依設定選擇。
- 新增第三個 Provider 時有既存擴充位置。
- HTTP、EF、Outbox、Retry 與 Provider 組裝責任仍可分開閱讀。

## 刻意延後的項目

### Namespace Dependency Test

Namespace 候選能在 CI 阻止 Use Case 引用具體 Provider，但三份候選都需要 12 個檔案、約 423～450 行 Diff。現況尚未觀察到反向引用或團隊誤用，因此先不支付搬移與維護測試規則的成本。

### Plugin／Package Assembly

Plugin 候選能提供編譯期依賴方向與簡單跨界契約，但會增加兩個 Production Project、Project Reference、lock file、兩個 DLL 與更多 Mapping／測試。現況沒有獨立套件、版本或 Ownership，先不建立物理邊界。

### Process 與 Deployment 邊界

Class Library 不會產生程序或部署獨立性。現在沒有獨立啟停、故障隔離、擴充、發布或回復需求，因此不新增第二個 Host 或 Artifact。

## 重新評估條件

出現任一條件時，重新評估相對應邊界：

1. Use Case 多次直接引用具體 Provider，或 Code Review 經常攔截同一類依賴：加入 Namespace Dependency Test。
2. Provider 由不同團隊維護，或需要獨立套件、版本與相依套件：升級 Contract＋Provider Assembly／Package 邊界。
3. Provider 需要獨立啟停、資源配置或故障隔離：評估第二個 Process。
4. Provider 需要獨立發布、擴充、回復與值班責任：評估獨立 Deployment，並處理網路失敗、觀測、版本與資料一致性。
5. Persistence 或 Framework 出現真實替換／風險需求：另行定義該細節的 Adapter 邊界，不沿用通知案例直接複製結構。

## 壓力測試結果

模擬「Provider 由另一團隊以獨立版本套件交付」後，從相同起點再升級 Plugin Boundary，Commit 為 `7571118`：

- 新增 Contract 與 Provider 兩個 Production Class Library。
- 跨界資料只保留 Provider 真正需要的簡單 CLR 型別。
- API 流程不依賴具體 Provider，只有 Composition Root 組裝 Provider。
- 依賴測試阻止 Contract／Provider 反向引用 API 或外層型別。
- 73 項測試、Release Build、Format、Vulnerability Scan、Publish 與 Smoke 全數通過。
- 仍是 1 個 `WorkItems.Api.exe` 與 1 個部署 Artifact。

這次壓力測試說明邊界可以在需求出現後升級；沒有證明所有延後決策都免費，也沒有把模擬需求併入目前系列版本。

## 後果

### 正面

- 不為尚未存在的套件、團隊或部署需求預付結構成本。
- 保留日後升級 Namespace、Assembly、Process 與 Deployment 的明確路徑。
- 架構決策能由具名觸發條件重新檢查，不依賴「乾淨架構應該有幾層」的印象。

### 負面與限制

- 目前沒有編譯器或 Dependency Test 阻止未來開發者跨 Namespace 引用具體 Provider。
- Provider 仍隨 API 一起建置、版本化與部署。
- 團隊必須在 Review 中確認既有 seam 沒有被繞過，直到觸發條件值得加入自動防線。

## 驗證

詳細實驗、Token／工具資料、主流程重新驗證與候選 Commit，見 [實驗結果](experiment-results.md)。
