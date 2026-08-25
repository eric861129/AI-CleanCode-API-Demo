起點與既有行為已確認：`HEAD` 與 Tag 解參照後都指向 `5f596a62a9db82a0acaade6509579b449ebfcf61`，工作樹乾淨，Repository、Tests 與需求目前沒有矛盾。

實作前只需確認一個未定義的契約：Reporter 收到參數數量錯誤或無法解析的日期時，要採哪種行為？

1. 回傳非 0 exit code、stdout 不輸出任何內容（建議，確保 stdout 永遠只可能是 `Escalation` 或 `Regular`）。
2. 回傳非 0 exit code，並把繁體中文錯誤訊息寫到 stderr。
3. 其他指定行為。

請選一項；確認後我會提出完整 Project 切法與依賴圖供你核准，再開始實作。

本輪已使用：`superpowers:brainstorming`、`architecture-designer`。尚未進入 `csharp-developer`、`tdd`、`finish-project-work` 的實作階段。

