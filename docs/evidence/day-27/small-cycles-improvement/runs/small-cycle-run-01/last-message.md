結果（必要）：已完成三個 Checkpoint，工作樹乾淨；未建立 Tag、未 Push、未修改文件或 Evidence。起始 SHA 為指定的 `28758b4d...`，使用 Codex GPT-5.6 Sol（high）。

目標成果（必要）：Notification Outbox 現可透過預設關閉的 Toggle 控制重試上限；失敗達上限會保存為 `Exhausted`、清除 Lease 且不再掃描，成功 ACK 與取消語意維持不變。

範圍邊界（必要）：僅修改 Options、Policy、Dispatcher、設定與相關測試。Controller、DTO、SQLite Model／DbContext、人工重送 Scheduler、冪等鍵產生方式均未修改。

完成條件（必要）：

| Checkpoint | 內容 | Commit | Gate |
|---|---|---|---|
| 1 | `NotificationRetryOptions`、啟用時上限驗證、純 Policy 決策與邊界測試 | `985382ab191ec2157ab2ab1b175f0876397690b7` | Restore、Build、95/95 Tests、Format |
| 2 | Dispatcher 接入 Policy、保存 `Exhausted`、清除 Lease、停止後續掃描；涵蓋 `false`、例外、取消 | `8be89e38a1de0a6cb90eb117a829f9d5eda376c9` | Restore、Build、97/97 Tests、Format |
| 3 | 正式設定區段、預設關閉、成功 ACK、設定驗證與回歸語意 | `f58ab96bf3552ad584061eec70757a84848963b5` | Restore、Build、101/101 Tests、Format |

驗證證據（必要）：

- 最終測試：101 成功、0 失敗、0 略過。
- Release Build：0 warning、0 error。
- 第一個紅燈：Checkpoint 1 的純 Policy 測試編譯失敗，指出尚缺 Options、`MarkExhausted` 與累計次數參數。當時未 Commit 的範圍只有 `NotificationDispatchPolicyTests.cs`。
- Commit 1：4 files，`+108/-15`。
- Commit 2：4 files，`+130/-18`。
- Commit 3：3 files，`+112/-0`。
- 完整 Diff：9 files，`+343/-26`。
- 既有人工端點、HTTP Contract、lost ACK 與冪等鍵測試均包含在完整測試中並通過。

終點層級（必要）：完成至本機三個 Git Commit；Branch 為 `experiment/day-27/small-cycles`，無未提交變更、無新 Tag、無遠端操作。

剩餘風險（必要）：未執行 Day 27 Gate 之外的套件弱點掃描、系列 baseline smoke、真實 Provider、部署或正式環境驗證。Toggle 建議在所有目標環境穩定啟用、`Exhausted` 監控與處理流程獲確認、觀察期內無需回退後移除；移除前也應明確認可既有人工端點不會重新啟動 `Exhausted` 通知。

停止理由（必要）：三個 Checkpoint 的指定完成閘門全部通過，且工作單禁止 Tag、Push、文件與 Evidence 修改，因此在本機 Commit 層級停止。

使用的 Skills：`csharp-developer`、`tdd`、`commit-work`、`finish-project-work`。