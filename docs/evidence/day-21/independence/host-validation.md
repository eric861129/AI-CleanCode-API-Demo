# Day 21｜主流程獨立驗證

> 驗證日期：2026-08-24
>
> 驗證方式：每份候選在自己的 Git Worktree 執行；不以 Agent 最終摘要作為完成證據。

## 驗證命令

每份候選依序執行：

1. `dotnet restore .\AiCleanCode.sln --locked-mode`
2. `dotnet build .\AiCleanCode.sln --no-restore --configuration Release`
3. `dotnet test .\AiCleanCode.sln --no-build --configuration Release`
4. `dotnet format .\AiCleanCode.sln --no-restore --verify-no-changes`
5. `git diff --check`
6. `dotnet list .\src\WorkItems.Api\WorkItems.Api.csproj package --vulnerable --include-transitive`
7. `dotnet publish .\src\WorkItems.Api\WorkItems.Api.csproj --no-restore --configuration Release --output <isolated-path>`
8. `.\scripts\run-series-baseline-smoke.ps1`

## 結果

| 候選 | Commit | Tests | Build | Format／Diff | Audit | Publish（檔案／DLL／EXE） | Smoke |
| --- | --- | ---: | --- | --- | --- | ---: | --- |
| 原始碼 Run 01 | `7f7b245` | 70／70 | 0 warnings／0 errors | 通過 | 無已知弱點 | 21／13／1 | 通過 |
| 原始碼 Run 02 | `bffb1a3` | 70／70 | 0 warnings／0 errors | 通過 | 無已知弱點 | 21／13／1 | 通過 |
| 原始碼 Run 03 | `3123958` | 70／70 | 0 warnings／0 errors | 通過 | 無已知弱點 | 21／13／1 | 通過 |
| Assembly Run 01 | `cffd41d` | 70／70 | 0 warnings／0 errors | 通過 | 無已知弱點 | 27／16／1 | 通過 |
| Assembly Run 02 | `1f2dd49` | 70／70 | 0 warnings／0 errors | 通過 | 無已知弱點 | 27／16／1 | 通過 |
| Assembly Run 03 | `443a410` | 72／72 | 0 warnings／0 errors | 通過 | 無已知弱點 | 25／15／1 | 通過 |

六次 Publish 的唯一 Executable 都是：

```text
WorkItems.Api.exe
```

Assembly 候選增加的 `WorkItems.WorkItemLifecycle.dll`、`WorkItems.NotificationDelivery.dll` 與共享 Domain／Model DLL 都在同一份 API Publish Artifact 內，沒有形成第二個部署單位。

六次 Smoke 都得到相同行為摘要：

```json
{
  "firstProcessedCount": 2,
  "firstNotificationAttempts": 2,
  "secondProcessedCount": 0,
  "secondNotificationAttempts": 0,
  "duplicateNotificationPrevented": true
}
```

## 終點界線

- 已完成：隔離 Worktree 內的 Code、Tests、Format、Package Audit、Publish Artifact 檢查與 API Smoke。
- 已建立：六個本機候選 Commit，以及接受版本 Annotated Tag `day-21-independence`。
- 尚未完成：Push、合併、外部部署與真實 Notification Provider 驗收。

