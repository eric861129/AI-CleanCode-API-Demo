結果（必要）：已完成。從指定基準 `7f7b245d8493472eb6a2df833a385ed1ddda8625` 建立了最小編譯期 Plugin 邊界，且所有正式驗證通過。

目標成果（必要）：

- 新增穩定通知契約 Assembly：[IWorkItemNotificationSender.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-to-plugin-pressure/src/WorkItems.NotificationContracts/IWorkItemNotificationSender.cs:8)。跨界資料只有標題與冪等鍵兩個 `string`。
- Demo／Queued Provider 已移至外部 Assembly：[NotificationGateways.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-to-plugin-pressure/src/WorkItems.NotificationProviders/NotificationGateways.cs:8)。Provider 除系統 Assembly 外只依賴 Contract。
- 高階流程只依賴 Contract，並在取得 EF Entity 後映射跨界資料：[NotificationOutboxDispatcher.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-to-plugin-pressure/src/WorkItems.Api/UseCases/NotificationDelivery/NotificationOutboxDispatcher.cs:100)。
- 只有 Composition Root 知道具體 Provider 與 Host 組態：[Program.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-to-plugin-pressure/src/WorkItems.Api/Program.cs:48)。
- 新增可重跑的依賴與契約型別測試：[NotificationAssemblyDependencyTests.cs](D:/MySelf/AI-CleanCode/.worktrees/day-22/deferred-to-plugin-pressure/tests/WorkItems.Api.Tests/NotificationAssemblyDependencyTests.cs:19)。

範圍邊界（必要）：剛好新增兩個 Production Class Library；保留單一 Host、單一 publish Artifact。未修改 HTTP Contract、SQLite Schema、Outbox／Lease／Retry／lost ACK／Cancellation、通知順序、Provider 設定值、scripts 或文件；未 Commit、Tag、Push 或部署。

完成條件（必要）：五項任務均成立。值得支付 Assembly／Package 成本的真實壓力，是 Provider 現在由另一團隊維護，必須獨立版本化交付，且在編譯期禁止接觸 API、EF、HTTP 與 Host 組態；在這項壓力出現前，原本同 Assembly 的 seam 已足夠，不值得提前拆分。

驗證證據（必要）：

1. Locked restore：通過。
2. Release build：通過，0 warnings／0 errors。
3. Tests：73/73 通過。
4. Format：通過，無格式差異。
5. Publish：通過；只有 `WorkItems.Api.exe`，Contract／Provider DLL 一起進入同一 publish 目錄。
6. Vulnerability scan：未發現易受攻擊套件。
7. Smoke：首次處理 2 筆／通知 2 次，第二次皆為 0，`duplicateNotificationPrevented: true`。
8. `git diff --check`：exit code 0；僅有 Windows CRLF 提示，沒有 whitespace error。

開發中首輪測試曾為 72/73，原因是新測試誤把 `record` 自動產生的物件方法當成跨界資料；修正檢查範圍後，正式驗證為 73/73。

終點層級（必要）：已達程式碼、測試與本機單一 Artifact publish 驗證；沒有合併、部署或公開環境驗證。

剩餘風險（必要）：取得的是編譯期依賴保護與獨立套件版本能力，不包含獨立程序、故障隔離、獨立擴縮、獨立部署、熱更新或執行期 Plugin 切換；升級 Provider 仍需 Host 在建置時選版並重新發布整個 ASP.NET Core Artifact。Restore 使兩個未實質變更的既有 lock file 顯示 EOL-only `M`，其 Git logical hash 與 index 相同。

停止理由（必要）：實際壓力已被最小邊界滿足，八項驗證全數通過。繼續新增 Loader、Broker、第二 Host 或部署單位既超出需求，也在工作單中明確禁止，因此現在應停止。

使用的 Skills：`architecture-designer`、`codebase-design`、`csharp-developer`、`finish-project-work`。