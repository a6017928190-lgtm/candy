V2.2.1 Cloud 連線設定修正
本版保留 V2.2 的遊戲內容，未變更原本的 Relay 協定、存檔及套件版本。
問題：V2.2 ZIP 未含已授權的 Cloud 專案連結。Application.cloudProjectId 為空時不能使用 Relay。

開啟方式：
1. Unity Hub 開啟解壓縮後的專案。
2. Tools > Squishy Paradise > 3. 檢查多人連線設定。
3. 在 Services 選 Use an existing cloud project，選原組織與之前建立的 Squishy_Paradise_Unity6，按 Link。
4. 出現 Project was linked successfully 後，停止並重新進入 Play。若仍顯示未連結，關閉 Unity 後重新開啟同一專案。
5. 成功取得房號後，再從 Tools > Squishy Paradise > 2. 建立 Windows 測試版 EXE 打包。把 Builds/Windows 整個資料夾傳給朋友。

若不想重新下載專案，直接在現有 V2.2 執行步驟 3、4 即可處理相同的未連結問題。
本版沒有內嵌私人帳號、密碼或 Project ID，需自行完成 Unity 官方帳號授權。
已新增未連結時的設定入口及自訂打包選單的預先檢查；未在 Unity 編譯或連線實測。
