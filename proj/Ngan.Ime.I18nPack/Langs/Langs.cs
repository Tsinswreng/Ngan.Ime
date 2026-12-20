namespace Ngan.Ime.Core.I18nPack;

using Tsinswreng.CsCore;
using Tsinswreng.CsI18n;

[Doc($$"""
本專案的全部語言包。

*清單由反射得到，不是手寫的*：`Langs/` 下每個實作 {{nameof(ILangPack)}} 的類就是一種語言，
本類把它們撈出來。加一種語言＝多加一個類，不必回來改任何清單；
刪一種語言＝刪掉那個類。手寫清單要人跟著改，漏改不會編譯錯，
還會出現「清單說有、實際沒有」的漂移，故這種清單在這裏不存在。

*為何可以反射*：本專案只被 `Ngan.Ime.Core.LangPack`（開發期工具）引用，那個工具不參與 AOT
（見它的 csproj）。主程式不引用本專案，只看得到工具導出的 JSON。

*默認語言不在這裡*：默認語言是執行期的選擇（見 `KeysAppCfg.Lang`），
本專案只提供譯文，不替應用決定啟動時顯示哪一種。
""")]
public partial class LangPacks {

	[Doc($$"""
	全部語言包，按語言代碼排序。

	*為何排序*：反射不保證型別的順序，介面上的語言選單若每次跑出來的次序都不同，
	使用者會覺得界面在亂跳。排序是為了穩定，不是為了美觀。

	*這裡不會有重複語言代碼*：兩個類若宣告同一個 Code，那是資料錯，
	由 {{nameof(MkSet)}} 經 `Dictionary` 的既有行為曝露，不在這裡另外檢查。
	""")]
	public IList<ILangPack> All { get; } = MkAll();

	[Doc("全部語言代碼，由 " + nameof(All) + " 推導。")]
	public IList<str> Codes {
		get {
			return All.Select(x => x.Lang.Code).ToList();
		}
	}

	[Doc($$"""
	按語言代碼找語言包。
	#Prm[{{nameof(Code)}}][BCP47 語言標籤，例如 `zh-Hant`。]
	#Rtn[對應的語言包；沒有時回 null。]
	""")]
	public ILangPack? Find(str Code) {
		return All.FirstOrDefault(x => x.Lang.Code == Code);
	}

	[Doc($$"""
	把一個語言包攤成「鍵 → 模板」。

	*為何要這一步*：{{nameof(Tsinswreng.CsI18n)}} 只認「鍵 → 模板」，
	條目是應用側的宣告形狀，交出去之前要自己攤平。
	重複鍵會在 `Dictionary.Add` 這一步拋，不必另外檢查。
	#Prm[{{nameof(Pack)}}][語言包實例。]
	#Rtn[字典鍵 → 模板。]
	""")]
	public IDictionary<str, str> MapOf(ILangPack Pack) {
		var R = new Dictionary<str, str>();
		foreach (var Entry in Pack.MsgEntrys) {
			R.Add(Entry.KeyStr, Entry.Text);
		}
		return R;
	}

	[Doc($$"""
	把 {{nameof(All)}} 裝成一個 {{nameof(I18nSet)}}，供覆蓋率自檢與導出。

	*不設默認語言*：{{nameof(I18nSet)}} 只在空的時候把第一個加入的語言當默認，
	本專案不依賴這一點，默認語言由執行期配置決定。
	#Rtn[含全部語言的集合。]
	""")]
	public I18nSet MkSet() {
		var R = new I18nSet();
		foreach (var Pack in All) {
			R.AddLang(Pack.Lang.Code, MapOf(Pack));
		}
		return R;
	}

	[Doc($$"""
	掃描本程序集，把每個 {{nameof(ILangPack)}} 實作都實例化一份。
	#Rtn[按語言代碼排序的語言包清單。]
	""")]
	static IList<ILangPack> MkAll() {
		var R = new List<ILangPack>();
		foreach (var T in typeof(LangPacks).Assembly.GetTypes()) {
			// 抽象類與介面不可能是「一種語言的譯文」，跳過。
			if (T.IsAbstract || T.IsInterface) {
				continue;
			}
			if (!typeof(ILangPack).IsAssignableFrom(T)) {
				continue;
			}
			if (Activator.CreateInstance(T) is ILangPack Pack) {
				R.Add(Pack);
			}
		}
		return R.OrderBy(x => x.Lang.Code, StringComparer.Ordinal).ToList();
	}
}
