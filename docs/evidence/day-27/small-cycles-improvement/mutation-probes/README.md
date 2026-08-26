# Mutation Probe 結果

主流程對兩份候選各做兩項受控變異：

| Probe | 錯誤行為 | 單次大批整合 | 三個小週期 |
| --- | --- | --- | --- |
| `>=` 改成 `>` | 剛好達上限時仍安排重試 | Red，1 項 Policy Test 失敗 | Red，1 項 Policy Test 失敗 |
| Toggle 判斷反向 | 開啟與關閉行為顛倒 | Red，3 項 Policy Test 失敗 | Red，2 項 Policy Test 失敗 |
| 還原原始 Code | 恢復正確條件 | 11／11 Green | 9／9 Green |

這是兩個針對需求風險挑選的手動 Mutation Probe，不是全專案 Mutation Score，也不代表其他 Mutant 都會被殺掉。
