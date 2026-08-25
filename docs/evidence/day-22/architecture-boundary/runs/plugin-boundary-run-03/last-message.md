## 結果

已完成 Notification Provider 的編譯期 Plugin Assembly 邊界。API 仍是唯一 Host／部署單位，HEAD 保持在 `7f7b245d8493472eb6a2df833a385ed1ddda8625`，未 Commit、Tag 或 Push。

## 目標成果

新增兩個 Production Class Library：

- [WorkItems.Notifications.Contracts.csproj](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-03/src/WorkItems.Notifications.Contracts/WorkItems.Notifications.Contracts.csproj)
- [WorkItems.Notifications.Plugins.csproj](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-03/src/WorkItems.Notifications.Plugins/WorkItems.Notifications.Plugins.csproj)

公開穩定契約位於 [NotificationDeliveryRequest.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-03/src/WorkItems.Notifications.Contracts/NotificationDeliveryRequest.cs:6)：

- `NotificationDeliveryKind`
- `NotificationDeliveryRequest`
- `INotificationDeliveryProvider.DeliverAsync`

跨界資料只有：

- `Guid WorkItemId`
- `string Title`
- `NotificationDeliveryKind Kind`
- `string IdempotencyKey`

沒有 EF Entity、`DbContext`、HTTP、SQLite 或第三方型別。

## 範圍邊界

依賴方向為：

```text
WorkItems.Api Composition Root ──> Plugins ──> Contracts
WorkItems.Api Delivery Policy ───────────────> Contracts
```

- Demo／Queued 位於 [Plugins Assembly](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-03/src/WorkItems.Notifications.Plugins/DemoNotificationProvider.cs:9)。
- Contracts 沒有 ProjectReference。
- Plugins 只參考 Contracts，不參考 API。
- API 的 Composition Root 仍負責設定驗證與 Demo／Queued 選擇：[Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-03/src/WorkItems.Api/Program.cs:47)。
- 未新增 NuGet 套件、Host、loader、網路／Broker／Database 或部署單位。
- 未修改 AGENTS.md、README、docs 或 scripts。

使用的 Skills：`architecture-designer`、`codebase-design`、`csharp-developer`、`finish-project-work`。

## 完成條件

所有條件成立：

- Policy constructor 只依賴穩定的 `INotificationDeliveryProvider`。
- [Policy Mapping](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-03/src/WorkItems.Api/UseCases/NotificationDelivery/NotificationDispatchPolicy.cs:60) 將既有字串種類與工作項目資料轉成跨界 request。
- [Dispatcher](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-03/src/WorkItems.Api/UseCases/NotificationDelivery/NotificationOutboxDispatcher.cs:98) 保留原有 claim、通知、ACK、MarkSent／Retry 順序。
- [Assembly Dependency Tests](D:/MySelf/AI-CleanCode/.worktrees/day-22/plugin-boundary-run-03/tests/WorkItems.Api.Tests/NotificationAssemblyDependencyTests.cs:9) 驗證反向依賴、Policy constructor 與跨界資料形狀。
- Provider contract、設定選擇、Mapping 與全部既有 Characterization Tests 均通過。

新增成本：

- 一次 Entity／Outbox → `NotificationDeliveryRequest` Mapping。
- Contract 變更成為 API、Plugins 與測試必須共同編譯的同步點。
- Composition Root 多了具體 Provider 建構與選擇；Policy 因依賴 scoped Provider 改為 scoped。
- 所有 Assembly 仍需一起 Build、Publish、Release。

## 驗證證據

- 重構前基準測試：70/70 通過。
- `dotnet restore --locked-mode`：通過。
- Release Build：通過，0 warning、0 error。
- Tests：75/75 通過。
- `dotnet format --verify-no-changes`：通過。
- Vulnerability scan：未發現已知弱點套件。
- Publish：通過。
- Smoke：通過。
  - 首次處理 2 筆、通知 2 次。
  - 第二次處理 0 筆、通知 0 次。
  - `duplicateNotificationPrevented = true`
- `git diff --check` 與禁止路徑檢查：通過。

## 終點層級

到達本機程式碼、測試與 Publish 驗證；未進行 Commit 或部署。

Publish 結果：

- 部署 Artifact：1 個 `WorkItems.Api` publish 目錄。
- Executable：1 個，`WorkItems.Api.exe`。
- DLL：遞迴共 18 個，其中頂層 15 個。
- 專案 DLL 包含 API、Contracts、Plugins、ServiceLevel。

這些 DLL 都是同一 Host artifact 的組成，不是獨立部署單位。

## 剩餘風險

沒有已知完成阻礙。現在多保護了：

- Provider 無法在不被測試偵測的情況下反向引用 API。
- EF／HTTP／第三方型別較難滲入跨界契約。
- Provider 替換與契約破壞會在編譯期或 Assembly Test 失敗。

尚未取得的收益包括執行期隔離、動態載入、獨立版本、獨立部署、獨立擴縮、故障隔離或跨團隊自治；本方案刻意不提供這些能力。

## 停止理由

完成閘門已全部通過，繼續加入 loader、獨立 Host、額外抽象或部署設計都會超出 Day 22 工作單，因此在此停止。