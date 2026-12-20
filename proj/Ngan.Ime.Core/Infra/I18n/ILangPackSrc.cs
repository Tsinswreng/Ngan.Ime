namespace Ngan.Ime.Infra.I18n;

using Tsinswreng.CsCore;
using Tsinswreng.CsI18n;

[Doc($$"""
語言包的來源。

*為何要有這條抽象*：業務層只該知道「有哪幾種語言」與「某語言的鍵→模板表」，
不該知道語言包是目錄裏的 JSON、APK 裏的資源，還是同源取回的資料。
把「從哪讀」擋在這個接口後面，各宿主自己實現，業務層換實現時不動。

*事實源是來源本身*：有哪幾種語言由 {{nameof(ListLangs)}} 回答，
不另立任何清單。手寫的語言清單就是第二份事實源，加一種語言要改兩處、漏改不報錯，
所以這種清單在本專案裏一律不出現。

*兩個成員都是同步的*：需要異步的來源（例如 HTTP）在交進來之前先備好資料，
本接口只回答已就緒的結果。理由是 {{nameof(Tsinswreng.CsI18n.I18nSet)}} 的
{{nameof(Tsinswreng.CsI18n.I18nSet.LangLoader)}} 是同步委託，
把異步一路傳進去會逼庫改形狀，而那是為了遷就一個宿主實現。

*沒有套用 IDisposable*：語言包是唯讀資料，取完即用，沒有需要釋放的資源。
實現若真的持有資源（例如檔案句柄），應在 {{nameof(TryLoad)}} 內部自行開關，不把生命週期外泄。
""")]
public interface ILangPackSrc {
	[Doc($$"""
	列舉這個來源實際有哪些語言。

	*為何是方法而不是屬性*：列舉要真的去讀，列目錄、掃資源、查索引都會產生 IO 且可能失敗。
	屬性在語義上表示「取值、無副作用、不會失敗」，把 IO 塞進 getter 是錯的。
	同一個倉庫的 IAppPaths.GetBaseDir 之所以也是方法，理由相同。

	*每次呼叫都重新列舉*：來源的內容可能在執行期變動（例如使用者放進新的語言包），
	需要穩定快照的呼叫方自己存一份，不要指望本方法帶快取。
	#Rtn[語言代碼；順序即界面上語言選單的順序。]
	""")]
	public IList<ILang> ListLangs();

	[Doc($$"""
	取某個語言的「鍵→模板」表。

	*回 null 而不拋*：語言包缺失有多種處理方式（退回默認語言、只記日誌、向上報錯），
	那是呼叫方的策略。來源只回答「有沒有」，不替呼叫方決定要不要終止。
	#Prm[{{nameof(Lang)}}][BCP47 語言代碼，例如 `zh-Hant`、`en`。]
	#Rtn[鍵→模板；字典鍵已用 `I18nDict.KeySep` 規範化；沒有這個語言時回 null。]
	""")]
	public IDictionary<str, str>? TryLoad(str Lang);
}
