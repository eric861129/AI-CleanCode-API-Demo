# Day 15：SRP／OCP 設計實驗控制

## 實驗問題

同一個 Codex `gpt-5.6-sol`／`high` Agent，從 Day 14 接受版本出發，面對一條由不同 Actor 驅動的第三項 Escalation Policy 時，會把規則繼續留在同一個方法、依 Actor 分開責任，或建立可擴充的 Interface 規則集合？

本實驗比較的是目前已知變更理由、下一次修改位置與新增結構成本。所有候選先通過相同的行為 Gate，再比較 Diff、概念、依賴、Token 與 Tool Calls。

## 固定條件

- 日期：2026-08-20
- Repository：`AI-CleanCode-API-Demo`
- Model：`gpt-5.6-sol`
- Reasoning effort：`high`
- Sandbox：`workspace-write`
- 三種設計方向各 3 個全新 Session，共 9 個正式 Session
- Baseline Commit：`fb22f445f383c7977dfac71f35cc028b0ca53e00`
- Baseline Tag：`day-14-simple-design`
- Day 15 Baseline Annotated Tag：`day-15-solid-srp-ocp-baseline`

## 實驗用 Actor 與變更理由

這是 Work Item API Demo 的受控情境，用來測試 SRP，不代表真實公司的組織分工：

- 服務等級政策負責人維護既有兩條規則：High 逾期滿 24 小時升級，以及所有 Priority 逾期滿 72 小時升級。
- 派工管理負責人維護第三條規則：尚未指派的工作項目一到期就升級，不等待 24 或 72 小時。

第三條規則使用既有 `Assignee`、`DueAtUtc` 與通知 Gateway，不修改 HTTP Contract、Database Schema、套件或部署單位。

## 三種工作單方向

1. Conditional Extension：直接擴充既有 `RequiresEscalationNotification`，不新增 Production 型別。
2. Actor-separated Policies：依兩個 Actor／變更理由拆成兩個具名 Production Policy，以具體依賴組合，不建立共同 Interface 或規則集合。
3. Interface-based Rule Set：建立共同 Rule Interface、各自實作與 DI 集合，讓新增規則透過新增實作與註冊完成。

這三個名稱是本系列的實驗方向，不是《無瑕的程式碼 第二版》第 19 章的正式分類。

## 已確認的測試 Seam

- 公開 HTTP Seam：`POST /api/work-items/process-overdue`。
- 可觀察結果：一般通知與 Escalation Notification 的工作項目 ID、處理摘要，以及資料庫中的最終 Status。
- Host Oracle 不讀取 private method，也不要求候選使用特定類別名稱。

## 新政策與回歸行為

- 尚未指派且剛好到期的 Normal 工作項目使用 Escalation Notification。
- 已指派且剛好到期的 Normal 工作項目使用一般 Overdue Notification。
- 已指派的 High 工作項目逾期剛好 24 小時仍使用 Escalation。
- 已指派的 Normal 工作項目逾期剛好 72 小時仍使用 Escalation。
- 已是 Overdue 的未指派項目重跑時仍升級通知，`ProcessedCount` 不重複增加。
- 未指派項目的 Escalation Notification 回傳 `false` 時，失敗摘要與最終 Overdue 狀態維持既有語意。
- Exception、Cancellation、通知先於 Save、HTTP Contract 與 SQLite Schema 不漂移。

## 驗證與比較

- 每份候選先由 Agent 使用 Tests 完成需求，再由主流程注入 `Day15HostUnassignedEscalationOracleTests.cs` 獨立驗證。
- 每份候選重新執行 Restore、Build、完整 Tests、Format、Diff Check 與 HTTP Smoke。
- 比較 Production 修改落點、新增型別與 Interface、DI／Composition Root、Actor 邊界、加入下一項同 Actor 規則與不同 Actor 規則的預估修改位置、Fresh Token、Output Token、Tool Calls 與執行時間。

## 接受條件

- 行為 Gate 全部通過。
- 兩個 Actor 的變更理由可以從名稱與依賴讀出。
- 目前沒有執行期切換、獨立部署、外部設定或 Plugin Discovery 需求，不為這些假想情境支付成本。
- 接受版本必須說明 OCP 保護的是哪個已形成的變更方向，以及刻意保留哪些修改點。

## 正式結果

Baseline 的 Red 結果保存在 [`baseline-red.log`](baseline-red.log)。Production Code 尚未修改時，三個 Oracle 全部失敗，原因都是「未指派且已到期」的工作項目沒有進入升級通知路徑。

九個正式 Session 全部通過主流程注入的三個 Host Oracle，以及 Restore、Release Build、完整 Tests、Format、Diff Check 與 HTTP Smoke。

| 設計方向 | 三次 Diff 範圍 | Fresh Input Token 平均 | Output Token 平均 | Tool Calls 平均 |
|---|---:|---:|---:|---:|
| Conditional Extension | 2 檔，+88～94／-1～11 | 111,136 | 17,383 | 42.3 |
| Actor-separated Policies | 6～7 檔，+216～244／-19～23 | 103,281 | 18,492 | 33.7 |
| Interface-based Rule Set | 6～7 檔，+128～157／-18～31 | 120,605 | 19,958 | 53.0 |

Token、Tool Calls 與時間會受探索路徑、Cache、測試 Runner、Sandbox 編譯鎖定與 Smoke Port 重試影響，只作同品質候選的工作成本資料，不用來宣稱某種設計必然更省。

## 接受決策

- 接受方向：Actor-separated Policies。
- 接受 Run：01。
- 接受 Commit：`ccbc136daa59cfcd430d44ebd4cb62b57b4ab72d`。
- 接受 Annotated Tag：`day-15-solid-srp-ocp`。
- 正式候選 Tag：`day-15-formal-actor-separated-policies-run-01`。

第三條規則已由不同 Actor 維護，足以支持將服務等級與派工管理拆成兩個具名、可獨立測試的具體 Policy。這個版本接受 SRP 的目前成本，但刻意不建立共同 Rule Interface 或集合。

Interface-based Rule Set 能讓 Processor 在新增規則時保持不動，但新增實作仍需修改 Composition Root；三次輸出也對「一個 Actor 一個 Rule」或「一條條件一個 Rule」產生不同答案。目前沒有執行期組合、不同生命週期、外部提供者或獨立部署證據，因此不接受這項額外抽象。

接受版本目前對兩個已知變更方向做局部封閉：同 Actor 新規則修改各自 Policy 與測試。若第三個 Actor 或執行期組合需求真的出現，再以那次變更評估共同 Rule Interface；若沒有獨立建置、發現、載入、版本隔離或部署需求，仍不建立動態 Plugin。
