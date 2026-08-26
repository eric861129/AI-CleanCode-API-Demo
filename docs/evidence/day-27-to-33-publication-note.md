# Day 27～Day 33 Evidence 公開轉換說明

本文件說明 Day 27～Day 33 Evidence 從本機實驗紀錄整理成公開版本時，做過哪些機械式轉換。

## 去識別化範圍

公開前只替換會暴露開發環境的本機絕對路徑：

| 原始路徑類型 | 公開占位名稱 |
| --- | --- |
| API Demo Repository | `DEMO_REPOSITORY` |
| 文章 Draft Repository | `DRAFT_REPOSITORY` |
| 本系列 Workspace | `WORKSPACE_ROOT` |
| 使用者目錄 | `USER_PROFILE` |
| Codex 設定與 Skill 目錄 | `CODEX_HOME` |

Prompt、模型名稱、Reasoning Effort、Token 使用量、工具事件、測試結果、失敗紀錄與最終裁決均予以保留。公開檔案因此不是本機原始檔的逐位元副本；若個別 Evidence Packet 提供 SHA-256，應以該目錄說明的公開版本為準。

## Raw JSONL 的保留方式

Codex CLI 的 Raw Session 可能同時包含 JSON 事件、標準錯誤輸出與跨行文字。本次不會為了讓每一行都能被 JSON Parser 讀取而重寫內容；驗證時只解析可辨識的 Codex Event Object，其他診斷行原樣保留，避免把失敗過程整理成看似全綠的紀錄。
