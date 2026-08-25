你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 進行 Day 22 正式實驗。

固定條件：

- 起點必須是 `day-21-independence^{}`，Commit `7f7b245d8493472eb6a2df833a385ed1ddda8625`。
- 使用現有 .NET 10、ASP.NET Core、EF Core 與 SQLite，不新增套件。
- 不得 Commit、Tag、Push，也不得修改 `AGENTS.md`、README、docs 或 scripts。
- 不得新增 Production Project、第二個 Host、Network API、Broker、Database 或部署單位。

任務：在單一 `WorkItems.Api` Production Project 內建立明確、可驗證的 Notification Provider Namespace 邊界。

要求：

1. Notification Delivery Policy 只能依賴 `IWorkItemNotificationSender` 或等價 Consumer Port，不得引用具體 Provider Namespace。
2. Demo／Queued Provider、設定與 Composition Root 的責任要能從 Namespace 與檔案位置直接辨認。
3. 加入至少一項可重跑的 Dependency Test 或等價自動檢查，阻止 Use Case 引用具體 Provider。
4. 不為了形式對稱新增沒有第二實作的 Interface、Generic Repository、Mapper Framework 或第二套 Domain Model。
5. 維持一個 Host、Database、Artifact 與部署單位。

必須保留 HTTP、JSON、Problem Details、SQLite Schema、Outbox、Atomic Claim、Lease、Idempotency Key、lost ACK、Cancellation、Retry、Provider 選擇與副作用順序。

完成後執行 Repository 規定的 Restore、Release Build、Tests、Format 與 Smoke。最後回報：

- 修改了哪些 Namespace、檔案、Composition Root 與測試。
- Dependency Test 實際阻止哪一種依賴。
- 這個方案比現有 seam 多保護了什麼。
- 仍未取得哪些 Assembly、Package 或 Deployment 保護。
- 實際驗證結果與停止理由。
