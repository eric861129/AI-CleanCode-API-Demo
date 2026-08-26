# Day 28 Reviewer Findings

## Review 結果

兩份候選都滿足事前行為契約，沒有 Required Finding 阻止合併。最終選擇依 Repository Context、修改面積與接手成本裁決。

## Finding 1：Ownership 列出的預定檔名同時成為架構提示

- 類型：流程設計。
- 證據：Ownership Query Prompt 列出尚不存在的 `OverdueNotificationStatusReader.cs` 與 `EfCoreOverdueNotificationStatusReader.cs`；Agent 隨後建立 Port／Adapter、DI 與 Boundary Test。
- 影響：檔案範圍成功阻止 Agent 跨入 Retry，但也讓 Query 從 3 個變更檔案增加到 7 個，Production Code 增加 76 行。
- 裁決：未來先分配「責任與禁止區」，只有既有架構已確立時才列出預定檔名。尚未存在的 Port／Adapter 不應只是為了 Ownership 而預先命名。

## Finding 2：零 Git Conflict 沒有區分兩組流程

- 類型：量測限制。
- 證據：兩組 Cherry-pick 都在一秒左右完成，Git Conflict 都是 0；Ownership 版仍有更多 Production Code、同步點與接手修改檔案。
- 影響：若只記錄 Git Conflict，會把額外 Review 與 Handoff 成本藏掉。
- 裁決：保留 Integration Oracle、Review 面積、第三人接手與返工紀錄，Git Conflict 只作其中一個訊號。

## Finding 3：查詢與重試各自描述 `canRetry`，存在未來漂移風險

- 類型：Optional／未來變更觸發條件。
- 證據：GET Projection 與 Retry Scheduler 都知道 `Overdue`、`Pending`、`Exhausted` 及 Lease 條件。
- 影響：未來新增狀態或租約規則時，兩個落點可能只改到一邊。
- 裁決：目前不為單一查詢提前新增共用抽象；若規則再次變更、出現第二個消費者，或測試發現 GET 與 POST 判斷漂移，再提取純決策 Policy 並由同一組測試固定。

## 為什麼接受自由修改版

目前查詢只服務一個 Controller Action，沒有排程、其他 Endpoint 或應用程式流程重用它。自由修改版同樣使用 `AsNoTracking`、DTO Projection、固定排序與完整 Contract Test，且第三位 Agent 只需修改三個落點。這個 Context 下，較少同步點比預先建立 Port／Adapter 更有價值。

## 什麼時候改選 Ownership 版

以下任一條件成立時，Reader Port／Adapter 會重新成為合理選擇：

- 相同查詢要被第二個 Use Case 或 Background Worker 使用。
- Controller 不應再直接依賴 Persistence，且這是 Repository 已確立的邊界。
- 查詢需要替換資料來源、快取或跨 Provider 測試。
- 多個 Agent 長期分別負責 Delivery 與 Persistence，需要穩定的跨層契約。

Ownership、Pair／Mob、CODEOWNERS 與專業 Reviewer 解決的問題不同。路徑 Owner 可以協助 Review 路由；共享語意、技術爭議與接手能力仍要靠測試、共同工作、Review 證據與實際交接確認。
