#H[模板附帶的業務功能][
	#H[用戶系統][
		一套可直接用的「註冊／登錄／退出登錄」：
		共享契約在 `proj/TswgCsTpl/Domains/User`、後端在 `proj/TswgCsTpl.Server`、前端在
		`proj/Frontend/TswgCsTpl.Ui/Client` 與 `Views/User`。

		#H[分層][
			+ 共享層：DTO、`ISvcUser`、強類型 Id、`KeysErr`、`KeysI18n`、`KeysUrl`、
			`AppJsonCtx`／`AppJson`／`WireJson`（見「JSON 序列化與源碼生成」章）
			+ 服務端：`SvcUser`（事務內註冊／登錄）、`SvcSession`（令牌簽發與撤銷）、
			`DaoUser`／`DaoSession`（CsSql 拼接器查詢）、`FullInit`（由表配置生成 DDL）
			+ 前端：`ClientUser`（`ISvcUser` 的 HTTP 實現）、`UserSession`（令牌狀態）、`ViewAccount`／`VmAccount`
		]

		#H[認證模型][
			+ 登錄成功簽發*不透明令牌*（隨機 32 位元組），庫裡只存它的 SHA-256
			+ 之後的請求帶 `Authorization: Bearer <令牌>`；中間件解出用戶身份放進 `ICurrentUser`
			+ 退出登錄＝把會話的 `RevokeAt` 寫成當前時刻；重複退出是冪等的
			+ 刻意不做 refresh token：過期即重新登錄。要加時擴 `PoSession`（加 RefreshHash／RefreshExpireAt）與一個端點
		]

		#H[端點][
			+ `POST /api/user/register`、`POST /api/user/login`（匿名）
			+ `POST /api/user/logout`、`GET /api/user/me`（需令牌）
			+ 響應一律是 `WebAns<T>`：`Data` 放數據、`Errors` 放「錯誤鍵＋參數」；
			文案由前端用同一套 I18n 翻，服務端不傳中文
		]

		#H[配置與遷移][
			+ 配置用 `Tsinswreng.CsCfg`：鍵用 CsKeyNode 聲明（`KeysAppCfg`／`KeysServerCfg`），
			值按路徑從源裡取，`Get(鍵)` 取不到時回鍵上宣告的默認值
			+ *庫只給機制*：`JsonFileCfgReader`／`JsonFileCfgAccessor` 收路徑，
			開關檔、原子寫（先寫 `*.tmp` 再搬移）、「檔案不存在即空源」都由庫負責；
			兩份檔誰只讀誰可寫、檔名叫什麼、日常檔位置由哪個鍵決定，全部寫在本倉庫的 `AppCfg` 裡。
			`ILayeredCfgAccessorExtn.SetRoRw(只讀源清單, 可寫源)` 只是把「讀源依序在前、唯一可寫源收尾」收成一個入口
			+ *服務端單源*：`ServerCfg.jsonc` 落在使用者資料目錄（`Data/`），由運維改檔案；
			不使用 ASP.NET 的 `IConfiguration`，環境變量不會自動覆蓋
			+ *客戶端雙源*：`Data/App.json`（出廠、只讀）疊在 `Data/App.Rw.json`（日常、唯一可寫）之上，
			只讀那份優先；日常檔的位置由 `KeysAppCfg.RwCfgPath` 這個引導鍵決定（它的默認值就是默認檔名），
			所以 `AppCfg.Setup` 必須先讀出廠檔——這條耦合是本應用的策略，不在庫裡；
			`TryGet` 會吐出命中的源，設定頁可據此顯示「此項由配置文件接管」
			+ 首次部署：`dotnet run --project proj/TswgCsTpl.Server -- --migrate`
		]

		#H[與 Ngan.Dict 的差異（刻意）][
			+ 譯文直接寫在 C\# 裡（不生成 JSON、運行時不讀檔、也不內嵌語言資源），
			鍵與譯文一起編譯檢查，改鍵名就編譯錯；配置則用 CsCfg
			+ 認證用「不透明令牌＋會話表」，而不是 JWT＋Redis；不需要額外服務，換來的是每次請求一次索引查詢
			+ 密碼用 PBKDF2-HMAC-SHA256（BCL 內建），而不是 Argon2id；算法與迭代次數存在密碼行裡，可逐條升級
			+ 服務接口不吃 `IUserCtx` 參數：身份由傳輸層（令牌）與 `ICurrentUser` 提供
		]

		#H[已做到的驗證][
			+ 共享層、服務端、Ui 全部、以及 Windows／Linux／Browser 三個宿主，都已用 Roslyn（csc）直接編譯通過；
			Ui 的聲明式寫法是在 Markup.Declarative 生成器參與下編譯的
			+ I18n 跑過實測：`Verify(KeysI18n.All, KeysErr.All)` 回 0 個問題；
			`zh-CN` 與 `en` 下取界面文案、取錯誤文案（含位置參數）都正確
			+ *尚未做*：`dotnet build`（本沙箱裡凡涉及專案引用圖的還原會在 `_GetAllRestoreProjectPathItems` 靜默失敗）、
			Android 宿主編譯、以及起 PostgreSQL 跑一次註冊→登錄→`/me`→退出的實測
			+ 強類型 Id 的模板（`UInt128Template.typedid`）在 csc 下沒被 `-additionalfile` 餵進去，
			故 Id 的生成體是用等價 stub 驗的；真正的模板生成要在 `dotnet build` 時確認
		]
	]

]


#H[待辦標記][
	見
	#link("TswgCsTpl/proj/TswgCsTpl/Todo.cs")。
	未I18n的UI文字、異常內容等都用此
]
