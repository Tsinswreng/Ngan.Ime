namespace Ngan.Ime.Infra.I18n;

using Tsinswreng.CsCore;
using Tsinswreng.CsI18n;

[Doc($$"""
本應用的 i18n 門面。

*只管應用自己的決定*：啟動用哪種語言、當前是哪種、可選的有哪些。
字典查詢、切換語言、覆蓋率自檢都在 {{nameof(I18nSet)}} 裏，本類不重複造。

*語言包從哪來，本類不知道*：{{nameof(Setup)}} 收一個 {{nameof(ILangPackSrc)}}，
是目錄、是 APK 資源、還是同源 HTTP，全由宿主決定。
因此本類不碰檔案系統、不碰 IAppPaths，也不拼任何路徑——
先前那版把「應用儲存區下的 Languages 目錄」寫進本類，等於把一個實現細節升成契約，
Browser 沒有檔案系統就當場讀不到。宿主各給一個來源，這個問題就不再存在。

*語言清單不手寫*：可選語言來自 {{nameof(ILangPackSrc.ListLangs)}}，
{{nameof(Langs)}} 只是 Setup 當下取的一次快照，不是第二份事實源。
""")]
public static partial class AppI18n {
	[Doc($$"""
	可選的語言代碼，依 {{nameof(ILangPackSrc.ListLangs)}} 的順序。

	*為何是快照*：界面要列語言選單時不該每次都去列目錄；
	{{nameof(Setup)}} 取一次就定下來。語言包在執行期增減屬於另一個需求，
	真要支援時再讓 Setup 重跑，而不是把 IO 塞進每次讀取。

	*未呼叫 Setup 之前是空清單*：那時應用還沒有任何語言可用，取文案會失敗，
	這是啟動順序寫錯，不是可恢復狀態。
	""")]
	public static IList<str> Langs { get; set; } = [];

	[Doc($$"""
	啟動時顯示的語言。

	*由 {{nameof(Setup)}} 填入*：值來自客戶端配置的 `Lang` 鍵，
	配置沒寫或寫成空串時退回鍵上宣告的默認值。
	填入前會先對照 {{nameof(Langs)}} 校正：配置裏寫了一個不存在的語言時，
	退回 {{nameof(Langs)}} 的第一種並記一條警告，以免一個錯字讓應用起不來。
	""")]
	public static str DfltLang { get; set; } = "";

	[Doc($$"""
	本應用的多語言集合。

	*載入器掛在哪*：{{nameof(I18nSet.LangLoader)}} 指向傳進來的 {{nameof(ILangPackSrc.TryLoad)}}，
	故切到尚未載入的語言時才真的去讀；讀不到時由本類決定是記警告還是拋，
	不讓 null 流進 {{nameof(I18nSet)}}。
	""")]
	public static I18nSet Set { get; set; } = new();

	[Doc("當前語言的門面；業務代碼取文案一律走它。首次取用時才載入默認語言的語言包。")]
	public static II18n Inst {
		get {
			return Set.Cur;
		}
	}

	[Doc($$"""
	接上語言包來源，並定下默認語言與可選語言。

	*必須早於任何取文案的地方*：界面首次組裝就會取文案，故宿主要在建立視圖之前呼叫，
	且只呼叫一次；重複呼叫會重建 {{nameof(Set)}}，已經載入的字典與當前語言選擇都會丟失。

	*為何收接口而不收路徑*：見本類說明。宿主各自提供實現，
	桌面是目錄、Android 是外部私有目錄或資源流、Browser 是嵌入資源或 HTTP。
	#Prm[{{nameof(Src)}}][語言包來源；必須在呼叫前把資料備好，本方法不等待任何異步操作。]
	""")]
	public static partial void Setup(ILangPackSrc Src, str? Want = null);

	[Doc($$"""
	切換當前語言；該語言還沒載入時才去讀它的語言包。

	*已渲染的界面需自行重繪*：本類不改界面，界面要在切換之後重新取一次文案。
	#Prm[{{nameof(Lang)}}][語言代碼，必須是 {{nameof(Langs)}} 裏的一種。]
	#Rtn[該語言的字典。]
	""")]
	public static partial II18n Use(str Lang);
}
