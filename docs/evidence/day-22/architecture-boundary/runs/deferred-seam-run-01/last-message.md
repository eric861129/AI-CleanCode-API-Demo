## 結果

已完成評估並採用「保留現有 seam、延後物理邊界」方案。

沒有修改 Production Code，也沒有修改測試、文件或 scripts。停止理由是現有結構已滿足四項條件；新增 Interface、Factory、Wrapper 或搬移檔案只會增加沒有實際用途的間接層。

## 目標成果

通知資料流如下：

```mermaid
flowchart LR
    Entry["Controller／Worker"] --> Processor["OverdueWorkItemProcessor"]
    Processor --> Marker["OverdueWorkItemMarker"]
    Marker --> Outbox[("SQLite Outbox")]
    Processor --> Dispatcher["NotificationOutboxDispatcher"]
    Dispatcher --> Policy["NotificationDispatchPolicy"]
    Dispatcher --> Seam["IWorkItemNotificationSender"]
    Config["Notification:Provider"] --> Root["Composition Root"]
    Root --> Demo["DemoNotificationGateway"]
    Root --> Queued["QueuedNotificationGateway"]
    Demo --> Seam
    Queued --> Seam
```

關鍵順序仍是先儲存狀態與 Outbox，再進行通知傳送，見 [OverdueWorkItemProcessor.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-seam-run-01/src/WorkItems.Api/OverdueWorkItemProcessor.cs:35)。

## 範圍邊界

Notification Delivery 仍完整位於 `WorkItems.Api`，沒有新增 Project、Host、Network API、Broker、Database、套件或部署單位，也沒有 Commit、Tag 或 Push。

需要釐清一項基準事實：整個 Solution 原本就有三個 source project，其中 `WorkItems.ServiceLevelReporter` 是 console executable。因此本次成立的是「通知功能沒有再拆出物理邊界」，不能聲稱整個 Repository 字面上只有一個 Project。

## 完成條件

四項條件皆成立：

1. Delivery Policy 不知道具體 Provider：`NotificationDispatchPolicy` 沒有 Gateway 依賴；Dispatcher 只依賴 [IWorkItemNotificationSender.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-seam-run-01/src/WorkItems.Api/UseCases/NotificationDelivery/IWorkItemNotificationSender.cs:8)。

2. Demo／Queued 可由設定選擇：Provider 對應集中在 [Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-seam-run-01/src/WorkItems.Api/Program.cs:47)。

3. 已保留第三個 Provider 的位置：新增 Adapter 實作既有 interface，再於 Composition Root 加入註冊、設定驗證與映射即可，不需要修改 Policy 或 Dispatcher。

4. Notification Delivery 維持同一 API Project、ASP.NET Core Host 與部署單位。

現有 seam 已保護：

- Delivery Policy 與具體 Provider 的程式碼相依。
- Demo／Queued 的替換位置與共同通知契約。
- `WorkItem`、冪等鍵、`CancellationToken` 與 ACK 結果的傳遞。
- Provider 選擇集中於 Composition Root。
- Outbox、Atomic Claim、Lease、Retry、lost ACK 與副作用順序沒有因 Provider 切換而分岔。

兩個現有 Adapter 位於 [NotificationGateway.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-seam-run-01/src/WorkItems.Api/Notifications/NotificationGateway.cs:63)。

## 驗證證據

- 起始與最終 HEAD：`7f7b245d8493472eb6a2df833a385ed1ddda8625`
- `dotnet restore --locked-mode`：成功
- Release Build：成功，0 warning、0 error
- Tests：70/70 通過，0 失敗、0 略過
- `dotnet format --verify-no-changes`：成功
- Transitive package vulnerability：來源未回報 `WorkItems.Api` 有易受攻擊套件
- Smoke：
  - 首次處理 2 筆、通知 2 次
  - 第二次處理 0 筆、通知 0 次
  - `duplicateNotificationPrevented: true`
- `git status`、`git diff --stat HEAD`、`git diff --check`：皆無輸出，工作樹乾淨

## 終點層級

已完成本機架構評估、Build、Tests、Format、套件檢查與 Smoke。依限制未進行 Commit、Tag、Push 或部署。

## 剩餘風險

現有 seam 尚未保護：

- 編譯：Gateway、interface 與 Dispatcher 位於同一 Assembly，沒有組件引用規則強制隔離。
- 模型耦合：interface 直接接受 `WorkItems.Api.Models.WorkItem`；未來抽出 Provider Assembly 時仍會依賴 API 模型，可能需要先建立穩定且不含 EF 語意的通知輸入契約。
- 套件：未來 Provider SDK 的相依套件、版本衝突與安全風險會進入整個 API。
- 團隊：Namespace 與資料夾不提供所有權、審查或存取控制。
- 部署：無法獨立擴縮、發布、回滾或隔離 Provider 的 CPU、記憶體與故障。
- 執行期：同一 Host 只能選擇一個設定中的 Provider；目前沒有多 Provider 同時路由的需求。

具體升級條件：

- Namespace：某個 Provider 出現多個專屬設定、SDK Adapter、錯誤模型或回呼處理，已形成可命名的內聚模組時。
- Assembly：出現 Provider SDK 套件衝突、需要跨 Host 重用、必須用編譯規則隔離依賴，或有明確獨立團隊所有權時。
- Deployment：有量測證據需要獨立擴縮、故障／資源隔離、安全網段隔離，或獨立發布與回滾時。單純加入第三個 Provider 不構成拆部署理由。

若升級 Deployment，必須先明確定義跨程序的 ACK、冪等、取消、Retry、Lease 與 lost ACK 責任，不能直接把現有 interface 換成 Network API。

## 停止理由

完成閘門已通過且沒有必要缺口。繼續建立抽象或物理邊界只會提前承擔編譯、套件與分散式系統成本。

本次使用的 Skills：`architecture-designer`、`codebase-design`、`finish-project-work`。