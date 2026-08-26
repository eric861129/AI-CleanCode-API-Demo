# Day 31：Clean Code Policy 到 Skill Package 的設計證據

這份 Evidence 記錄 Day 31 如何從系列已公開的 Repository Policy，判斷哪些內容適合跨 Repository 重用，哪些資訊必須留在 `AGENTS.md`、單次 Prompt、測試與人工決策中。

本日只做 Policy 盤點、邊界分類與 Skill Package 設計，沒有修改 Work Item API 的 Production Code，也沒有建立或發布可安裝的 Skill。實際 Skill、驗證器與三組比較實驗留到下一篇執行。

## 盤點結果

掃描 Day 5～Day 29 正文中標題以 `Policy` 結尾的 Markdown Code Block，得到：

- 22 份 Policy Code Block。
- 390 行 Code Block 內容。
- 262 條以 `-` 開頭的條列規則。

這些數字只描述正文裡的 Policy 區塊，不包含前後解說、Prompt、測試輸出與 Evidence 文件，也不等於 262 條互不重複的規則。

## 文件分工

- [Policy Inventory](./policy-inventory.md)：保存 22 份 Policy 的來源、模組歸屬、搬移判斷、重複與風險。
- [Skill Package Design](./skill-package-design.md)：保存 Skill、`AGENTS.md`、Prompt、測試與人工決策的責任邊界，以及預定的目錄、入口與 Day 32 驗證方式。

## 來源與限制

- 輸入只採用系列正文中實際出現過的 Policy，不補寫尚未發布的理想規則。
- 《無瑕的程式碼 第二版》提供〈可重複的證明〉與〈持續改進〉等軟體工藝觀念；Codex Skill 的目錄、觸發與載入方式是本系列的工程設計。
- CLEAN 是本系列由作者提出的 AI Agent Coding 協作原則，不是原書內容。
- 本次沒有模型比較、Token 實驗或執行效率資料，因此不宣稱 Skill 能節省 Token 或提升成功率。
- 任何 Policy 都不會整份原文直接搬進 Skill；跨 Repository 規則必須先去除 Repository 專屬事實，改寫成需要 Context 才能作答的決策流程。
