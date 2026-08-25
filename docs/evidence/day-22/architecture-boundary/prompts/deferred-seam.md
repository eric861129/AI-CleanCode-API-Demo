你正在 `AI-CleanCode-API-Demo` 的隔離 Worktree 進行 Day 22 正式實驗。

固定條件：

- 起點必須是 `day-21-independence^{}`，Commit `7f7b245d8493472eb6a2df833a385ed1ddda8625`。
- 使用現有 .NET 10、ASP.NET Core、EF Core 與 SQLite，不新增套件。
- 不得 Commit、Tag、Push，也不得修改 `AGENTS.md`、README、docs 或 scripts。
- 不得新增 Production Project、第二個 Host、Network API、Broker、Database 或部署單位。

任務：評估並採用「保留現有 seam、延後物理邊界」方案。

Repository 已有 `IWorkItemNotificationSender`、`DemoNotificationGateway`、`QueuedNotificationGateway` 與 Composition Root 的 Provider 選擇。請先追蹤 Notification Delivery 到 Provider 的依賴與資料流，再判斷目前結構是否已足以：

1. 讓 Delivery Policy 不知道具體 Provider。
2. 讓 Demo／Queued 可由設定選擇。
3. 保留未來加入第三個 Provider 的位置。
4. 維持單一 Project、Host 與部署單位。

若現有結構已滿足條件，允許零 Production Diff，不得為了讓實驗看起來有成果而搬檔案、新增 Interface、Factory、Wrapper 或測試。若發現完成本方案所必需的局部缺口，才做最小修改。

必須保留 HTTP、JSON、Problem Details、SQLite Schema、Outbox、Atomic Claim、Lease、Idempotency Key、lost ACK、Cancellation、Retry、Provider 選擇與副作用順序。

完成後執行 Repository 規定的 Restore、Release Build、Tests、Format 與 Smoke。最後回報：

- 是否修改 Production Code；若沒有，說明停止理由。
- 現有 seam 已保護什麼。
- 仍未保護哪些編譯、套件、團隊或部署風險。
- 什麼具體條件出現時才應升級 Namespace、Assembly 或 Deployment 邊界。
- 實際驗證結果。
