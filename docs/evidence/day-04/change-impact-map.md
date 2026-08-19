# Day 4｜變更影響與驗證邊界勘查紀錄

## 勘查條件

- 日期：2026-08-05（Asia/Taipei）。
- Repository：`AI-CleanCode-API-Demo` Repository root。
- 版型錨點：`repository-layout-v1`／`560f7a027dde2f6fb9565ae9da9f673b79266242`。
- 行為基準：`day-05-author-baseline`／`89393f8737492c7fdf306b221dd56fab3e7f6cd2`。
- 工具角色：Codex Desktop 使用 Codebase Knowledge Graph 做唯讀勘查。
- 任務：從 `ProcessOverdue` 追查逾期升級需求可能影響的責任、資料流與副作用；不修改 Production Code。

## 第一輪原始圖譜結果

Graph Search 找到 `ProcessOverdue` 位於：

```text
sample-project/src/WorkItems.Api/WorkItemsController.cs:148-190
```

Call／Data Flow Trace 回傳兩個一跳關係：

```text
ProcessOverdue
├─ INotificationGateway.SendOverdueAsync
└─ ProcessOverdueResponse
```

Graph 同時回報方法為 43 行、Cyclomatic Complexity 3、Cognitive Complexity 5、單一迴圈；這些數字只描述目前可解析的局部結構。

Route Label Search 沒有回傳結果。此結果被保留為工具邊界，不以人工補寫內容冒充原始輸出。

## 作者逐檔核對後的修正版

```text
POST /api/work-items/process-overdue
  ↓
WorkItemsController.ProcessOverdue
  ├─ DateTimeOffset.UtcNow
  ├─ WorkItemsDbContext.WorkItems
  │    └─ Status != Completed && DueAtUtc <= now
  ├─ WorkItem.Status = Overdue
  ├─ INotificationGateway.SendOverdueAsync
  ├─ WorkItemsDbContext.SaveChangesAsync
  └─ ProcessOverdueResponse
       ├─ processedCount
       ├─ notificationAttemptCount
       └─ notificationFailureCount
```

### 第一輪圖譜未完整呈現的項目

| 項目 | 核對位置 | 影響 |
| --- | --- | --- |
| HTTP Route | `WorkItemsController` Attribute | 外部呼叫入口與相容性邊界。 |
| UTC 時間 | `DateTimeOffset.UtcNow` | 到期判斷與邊界測試。 |
| EF Core Query | `database.WorkItems.Where(...)` | 查詢資格與 Provider 翻譯。 |
| Entity 狀態修改 | `item.Status = "Overdue"` | 狀態轉換語意。 |
| 資料儲存 | `database.SaveChangesAsync(...)` | 通知之後才儲存的故障窗口。 |

## Day 9 測試清單雛形

1. 已到期且未完成的項目轉為 `Overdue`。
2. 未到期項目不修改、不通知。
3. `Completed` 項目不修改、不通知。
4. 已是 `Overdue` 的項目不增加 `processedCount`，但目前仍再次通知。
5. 通知失敗會增加 `notificationFailureCount`。
6. HTTP Status 與回應 JSON 三個欄位不變。
7. 恰好到期的時間邊界可重現。
8. Save 失敗時保留通知可能已發生的既有故障特徵。

## 限制

- Graph 只是一種勘查訊號，未建立的關係不代表程式沒有該依賴。
- 本次沒有執行 Runtime Trace，也沒有新增 Test。
- 方法複雜度數字不能判斷業務規則、交易一致性或外部 Contract 是否正確。
- 本紀錄只服務 Day 4 的變更影響地圖，不構成最終架構設計。
