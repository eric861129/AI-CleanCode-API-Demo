# Coverage 結果

使用 Microsoft `dotnet-coverage` 18.10.0，對兩份候選執行完整 Release Tests 並輸出 Cobertura。

| 候選 | 完整 Line Coverage | 完整 Branch Coverage | 新增核心行為檔案 |
| --- | ---: | ---: | --- |
| 單次大批整合 | 83.98% | 38.34% | Options、Policy、Dispatcher 均為 100%／100% |
| 三個小週期 | 83.95% | 38.18% | Options、Policy、Dispatcher 均為 100%／100% |

完整數字包含測試組件、CLI 與既有程式，不適合拿來比較兩份候選優劣。這裡只用它確認新決策與新 Persistence 路徑是否有未執行缺口。

Coverage 不能證明 Assert 正確，也不能證明邊界值、狀態語意與副作用順序都正確，因此後面仍需 Mutation Probe 與 Semantic Stability。
