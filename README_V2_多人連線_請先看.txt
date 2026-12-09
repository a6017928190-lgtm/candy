軟軟樂園 V2.0 Alpha｜跨網路多人測試專案
======================================
基礎：V1.6 FreeBuild RealShapes。保留原本的 15 種捏捏、實體商店、砍樹、自由／自動建造、每十塊補給站、ASMR、柔和光影與單人存檔。
這是一份 Unity 6 原始專案，不是已編譯完成的 EXE。此環境不能啟動 Unity 或登入你的 Unity Cloud，尚未進行 Unity 編譯及真實跨網路測試。

一、第一次設定（房主／開發者做一次）
1. 解壓縮，Unity Hub > Add project from disk，選包含 Assets、Packages、ProjectSettings 的 Squishy_Paradise_Unity6 資料夾。
2. 使用 Unity 6000.0.85f1 或相容的 Unity 6.0 LTS。第一次需要網路下載 manifest 內的套件。已列入 Multiplayer Services 1.1.8、Netcode for GameObjects 2.7.0。
3. 登入 Unity Hub / Editor。Edit > Project Settings > Services（有些版本顯示 General），將專案連結到你自己的 Unity Cloud 專案：選 Organization，Create project ID 或 Use an existing Unity project ID。若要求啟用服務或接受條款，按 Unity Dashboard 指示操作。
4. 在 https://cloud.unity.com/ 選擇同一個專案，確認 Authentication 與 Relay 可用。此版使用匿名登入，不用輸入 Unity 密碼給遊戲，也不需要 Python、開 Port 或 QR Code。
5. Tools > Squishy Paradise > 1. 建立或開啟遊戲場景，按 Play。
官方文件：https://docs.unity.com/en-us/mps-sdk/tutorials/relay-and-ngo
連結專案：https://docs.unity.cn/6000.0/Documentation/Manual/SettingUpProjectServices.html
免費額度／計費：https://unity.com/products/gaming-services/pricing
請自行確認服務的額度和費用。房主必須保持遊戲在線；不同 Wi-Fi 可以使用 Relay 連線，但防火牆等仍可能阻止網路。

二、給朋友遊戲
房主先在自己的專案完成 Cloud 連結。停止 Play。Tools > Squishy Paradise > 2. 建立 Windows 測試版 EXE（需安裝 Windows Build Support）。
將 Builds/Windows 整個資料夾壓縮分享給朋友，不能只分享 exe。朋友解壓縮後執行 SquishyParadise.exe，不需要安裝 Unity。
也可由朋友開啟同一份 Unity 專案，但必須連結同一個 Cloud Project ID 和 environment；不要各自建立不同 Cloud 專案。

三、房間操作
主選單：創建多人房間 > 輸入暱稱 > 選擇是否允許惡作劇、訪客建造 > 建立線上房間。
成功後，左上顯示房號，Esc 暫停選單可點複製房號。房號由 Relay 生成，可能包含英文字母及數字。
朋友：輸入房號加入 > 暱稱 > 房號 > 加入房間。先用兩台不同網路的電腦測試。房間設計最多 6 人（房主＋5 位訪客），尚未實測滿員。
Esc 可離開房間，房主可即時關閉惡作劇、禁止訪客建造。房主離開則房間結束，房號失效。

四、操作
WASD 移動、Space 跳躍、Shift 衝刺、右鍵拖曳視角、滾輪縮放、左鍵點樹、E 商店、B 建造。
多人惡作劇：站在目標 8 公尺內，用滑鼠指向朋友腳下的捏捏（露出的部分），按 T。房主端確認目標附近有其他玩家，平台暫時消失 5 秒，之後恢復。每人 CD 8 秒；第一塊及每第十塊補給站相接平台受保護。不消耗、不永久刪除平台，不損失建材。
房主可以編輯大牆，訪客目前只能新增捏捏平台，不能拆牆。訪客自動建造目前逐塊送出房主確認，不會一次放三塊。

五、存檔與限制
單人存檔使用原有鍵值 SquishyParadise_Solo_v1；多人房主另有 SquishyParadise_RoomHost_v2，首次開房從新塔開始，日後由同一台電腦讀取房主塔。訪客本次房間金幣、庫存等是暫時資料，離開不會覆寫單人存檔。沒有雲端持久化、沒有房主遷移。
房主維護共享建塔資料、牆壁與樹木狀態及惡作劇 CD；訪客的角色移動、商店庫存和金幣仍為客戶端計算，適合可信好友測試，尚非公開伺服器防作弊版本。各玩家各自看自己的落地碎裂和音效，未全面同步所有動畫、星星與通關進度。
此版新增基礎天空漸層、4x MSAA、高品質陰影設定；仍使用 V1.6 程式生成模型，並非專業美術重製。尚未加入換裝商城、交易、完整房間排行榜及其他惡作劇道具。

六、建議測試清單（待在 Unity 執行）
[ ] Package Manager 無錯誤，Console 無紅字。
[ ] 單人可正常遊玩，舊存檔仍可讀取。
[ ] 房主建立房號，訪客在另一個網路加入，可互相看見移動與跳躍。
[ ] 訪客購買並放置捏捏，兩端同步；後加入者看到已建塔及補給站。
[ ] 兩人砍同一棵樹，只在砍倒時由最後一擊者領金幣，樹再生。
[ ] 房主開啟惡作劇，指向朋友腳下按 T，兩端平台消失／恢復，CD 有效。
[ ] 房主關閉惡作劇／建造權限，訪客相應操作被拒絕。
[ ] 離開房間／房主中斷，訪客回到單人主選單；重開房主塔仍保留。
