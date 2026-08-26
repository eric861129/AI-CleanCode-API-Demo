# Day 33 作者裁決

裁決日期：2026-08-26

## 本次接受的方向

1. 接受以三條 Review Lane 分配人工注意力，但把它標成作者依本系列證據提出、仍需後續驗證的工程判斷。
2. 所有 Lane 都必須先檢查全部 Changed Files 與完整 Diff。Lane 1 省略的是對已證明低風險 Implementation 的逐行語意審查，不是省略任何 Diff Hunk。
3. Lane 1 只能處理不改變可觀察行為、公開契約、持久化資料、權限、交易、並行、外部副作用、依賴方向、Build 與部署結果的修改。
4. Lane 2 限於既有公開契約與持久化模型內的內部行為或設計調整，不得新增或修改公開 Contract、資料狀態、Migration、權限、交易、並行、外部副作用或部署。
5. Lane 3 涵蓋公開契約、持久化資料、Migration、Authentication／Authorization、交易、並行、外部副作用、架構邊界、部署、環境設定、Secret、CI/CD、Feature Flag、資料回填與不可逆決策。
6. Day 32 的重新排定到期時間 API 由 Lane 2 提升為 Lane 3，原因是它新增公開 Route、修改 `DueAtUtc` 與狀態，並更新 `ConcurrencyToken`。
7. 任何事前指定 Gate 失敗、未執行、結果不確定或無法重現，都必須升級或停止。Repository Context 不足、Skill 不適用、Oracle 可疑，以及 Spec／Production Code／Tests 互相矛盾時也適用。
8. CLEAN Definition of Done 採用可稽核紀錄格式，每一項都要留下 Evidence、Pass Criteria、Owner、Reviewer、結果、例外與重新驗證條件，不能只勾選「已確認」。
9. Skill 的相關能力改稱「變更授權證據檢查」。Skill 只能檢查授權聲明是否存在，不能確認授權者身分、擴張修改範圍、接受風險或決定合併。
10. 「低風險可以減少逐行閱讀」目前屬待驗證的工程判斷。Day 32 證明固定需求不一定需要 Skill，沒有比較不同 Review 強度的缺陷逸出率。

## 三條 Lane 的最終定義

| Lane | 適用範圍 | 最低人工責任 | 升級或停止條件 |
| --- | --- | --- | --- |
| Lane 1：低風險聚焦 Review | 不改變任何可觀察行為或交付結果，修改機械化、局部且可逆。 | 檢查全部 Changed Files 與完整 Diff，確認風險分類成立，再抽查相關符號、呼叫端與 Gate。 | 找不到動態使用證據、Diff 越界、Oracle 異動、任一 Gate 異常或出現第二種合理設計時升級。 |
| Lane 2：中風險契約與完整 Diff Review | 維持公開契約、持久化模型與外部效果，只調整內部行為、責任位置或設計。 | 審查完整 Diff、既有契約矩陣、獨立 Oracle、主要執行路徑與所有適用 Gate。 | 碰到公開契約、資料、權限、交易、並行、副作用、部署或不可逆架構決策時升級 Lane 3。 |
| Lane 3：高風險逐行與跨邊界 Review | 公開契約、持久化資料、權限、交易、並行、外部副作用、架構、部署及不可逆決策。 | 逐行審查所有修改，追蹤 Caller 到資料與外部效果，驗證失敗、取消、重送、並行、回復與營運風險。 | 證據不足、Context 不足、Oracle 可疑或 Gate 異常時直接停止交付，補齊後重新審查。 |

## CLEAN Definition of Done 最低紀錄

- 風險 Lane、分級理由、Decision Owner 與 Independent Reviewer。
- 起始 Commit、預期 Diff、實際 Changed Files 與完整 Diff。
- C：Repository Facts、來源、Assumptions、Unknowns 與停止結果。
- L：允許／禁止範圍、越界檢查、Checkpoint 與回退方式。
- E：成功、失敗、取消、重送、並行、資料與副作用契約。
- A：Prompt、模型、推理強度、原始工具輸出、失敗紀錄、人工裁決與限制。
- N：事前 Oracle、適用 Gate、實際結果、行為漂移與未涵蓋風險。
- 最終決定：接受、修改後再審或拒絕；並留下例外、期限與重新驗證條件。

## 保留的未知

- 三條 Lane 的分界與 Evidence Sampling 比例尚未經缺陷植入盲測驗證。
- 降低逐行閱讀後的缺陷逸出率沒有正式環境與長期維護資料。
- Skill `v0.1.0` 只有 Work Item API、單一技術棧與指定模型的實驗結果。
- SQLite 與可控制 Provider 的結果不能外推到多節點、Production Database 或真實外部服務。
- 安全、隱私、效能、正式部署與組織責任仍需另外進行技術練習與治理驗證。

因此，本篇只能提出一套可採用、可被反駁，也必須持續校準的 Review 方法，不能宣稱已證明所有低風險 AI Code 都能安全降低審查強度。
