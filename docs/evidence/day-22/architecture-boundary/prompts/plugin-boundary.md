你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 進行 Day 22 正式實驗。

固定條件：

- 起點必須是 `day-21-independence^{}`，Commit `7f7b245d8493472eb6a2df833a385ed1ddda8625`。
- 使用現有 .NET 10、ASP.NET Core、EF Core 與 SQLite，不新增 NuGet 套件。
- 不得 Commit、Tag、Push，也不得修改 `AGENTS.md`、README、docs 或 scripts。
- 最多新增兩個 Production Class Library。
- 不得新增第二個 Host、動態 Plugin Loader、Network API、Broker、Database 或部署單位。

任務：立即建立 Notification Provider 的編譯期 Plugin Assembly 邊界。

要求：

1. 高階 Notification Delivery Policy 只依賴穩定通知契約。
2. 具體 Demo／Queued Provider 位於外部 Plugin Assembly，依賴方向朝向通知契約，不得反向依賴 `WorkItems.Api`。
3. API 保留 ASP.NET Core Host、設定與 Composition Root，仍能用設定選擇 Demo／Queued。
4. 跨界資料不得暴露 EF Entity、`DbContext`、HTTP 或第三方型別；只傳遞 Delivery 真正需要的簡單資料。
5. 加入 Assembly Dependency Test 或等價檢查，證明契約與 Provider 沒有反向引用 API。
6. Publish 後仍只有一個 Executable 與部署 Artifact，不得把多 DLL 宣稱為獨立部署。

必須保留 HTTP、JSON、Problem Details、SQLite Schema、Outbox、Atomic Claim、Lease、Idempotency Key、lost ACK、Cancellation、Retry、Provider 選擇與副作用順序。

完成後執行 Repository 規定的 Restore、Release Build、Tests、Format、Publish 與 Smoke。最後回報：

- 新增的 Project、公開契約、跨界資料、Reference 與測試。
- Provider 與 API 的依賴方向。
- 新增的 Mapping、同步點與 Composition Root 成本。
- Publish 的 DLL 與 Executable 數量。
- 這個方案現在多保護了什麼，以及哪些收益仍然尚未出現。
- 實際驗證結果與停止理由。
