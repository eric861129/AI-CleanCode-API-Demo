# Day 20｜主流程獨立驗證

> 驗證日期：2026-08-24
>
> 驗證方式：每份候選在自己的 Worktree 逐一執行，不接受 Agent 最終訊息作為完成證據。

## 驗證命令

```powershell
.\docs\evidence\day-20\two-values\validate-candidate.ps1 `
  -Worktree "<candidate-worktree>"
```

腳本依序執行：

1. `dotnet restore .\AiCleanCode.sln --locked-mode`
2. `dotnet build .\AiCleanCode.sln --no-restore --configuration Release`
3. `dotnet test .\AiCleanCode.sln --no-build --configuration Release`
4. `dotnet format .\AiCleanCode.sln --verify-no-changes --no-restore`
5. `git diff --check`
6. `dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive`
7. `.\scripts\run-series-baseline-smoke.ps1`

## 結果

| 候選 | Commit | Tests | Build | Format／Diff | Audit | Smoke |
| --- | --- | ---: | --- | --- | --- | --- |
| 整合式 Run 01 | `4f7f15c` | 63／63 | 0／0 | 通過 | 無已知弱點 | 通過 |
| 整合式 Run 02 | `3099d74` | 62／62 | 0／0 | 通過 | 無已知弱點 | 通過 |
| 整合式 Run 03 | `7fb49f5` | 62／62 | 0／0 | 通過 | 無已知弱點 | 通過 |
| Policy 分離式 Run 01 | `e5ab2ec` | 69／69 | 0／0 | 通過 | 無已知弱點 | 通過 |
| Policy 分離式 Run 02 | `7f4c238` | 69／69 | 0／0 | 通過 | 無已知弱點 | 通過 |
| Policy 分離式 Run 03 | `2ae2de5` | 69／69 | 0／0 | 通過 | 無已知弱點 | 通過 |

六次 Smoke 都得到相同摘要：

```json
{
  "firstProcessedCount": 2,
  "firstNotificationAttempts": 2,
  "secondProcessedCount": 0,
  "secondNotificationAttempts": 0,
  "duplicateNotificationPrevented": true
}
```

## 驗證工具的連接埠衝突

主流程最初曾同時啟動兩份 Smoke。既有腳本固定使用 `127.0.0.1:5199`，導致其中一份連線被重設，另一份讀到非預期資料。兩份候選改成逐一執行後都通過，後續四份也維持逐一驗證。

因此這次失敗歸類為驗證工具共用資源衝突，不列入候選功能差異，也不會只保留最後一行綠色摘要而隱藏過程。

## 終點界線

- 已完成：隔離 Worktree 內的 Code、Tests、Format、Package Audit 與本機 API Smoke。
- 尚未涵蓋：部署、既有 SQLite Schema 升級、Shared Environment 或真實 Notification Provider 驗收。

