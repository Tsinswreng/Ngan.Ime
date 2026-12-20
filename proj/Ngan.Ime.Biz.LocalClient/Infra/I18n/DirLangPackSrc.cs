namespace Ngan.Ime.Biz.LocalClient.Infra.I18n;

using Ngan.Ime.Infra;
using Ngan.Ime.Infra.I18n;

using Tsinswreng.CsCore;
using Tsinswreng.CsI18n;

[Doc($$"""
從「程式根目錄下的一個目錄」讀語言包。

*目錄長什麼樣*：`<程式根目錄>/Languages/<語言代碼>.json`，每種語言一個檔，
檔名去副檔名就是語言代碼。檔案的內容是扁平的「鍵 → 模板」或嵌套 JSON 都行，
由 {{nameof(I18nJson.LoadFile)}} 負責攤平。

*語言包是程式資源，不放用戶資料目錄*：子目錄名與副檔名都是屬性，宿主可以改。
桌面是 exe 旁邊的 `Languages`，Android 是外部私有目錄下的 `Languages`，
兩者共用本實現，差別只在傳進來的 {{nameof(IAppPaths)}}；路徑走
{{nameof(IAppPathsExtn.CombineBase)}}，不是用戶資料目錄。

*檔案系統的邊界只有這一層*：業務層的 {{nameof(AppI18n)}} 只認識 {{nameof(ILangPackSrc)}}，
所以 Browser 這種沒有檔案系統的宿主換一個實現即可，不必改業務代碼。
""")]
public class DirLangPackSrc : ILangPackSrc {
	[Doc("取程式根目錄；目錄版的來源靠它拼出語言包位置。")]
	public IAppPaths AppPaths { get; set; }

	[Doc("語言包子目錄名，相對程式根目錄。")]
	public str SubDir { get; set; } = "Languages";

	[Doc("語言包副檔名；檔名去掉它就是語言代碼。")]
	public str Ext { get; set; } = ".json";

	[Doc($$"""
	#Prm[{{nameof(AppPaths)}}][程式根目錄的門面。]
	""")]
	public DirLangPackSrc(IAppPaths AppPaths) {
		this.AppPaths = AppPaths;
	}

	[Doc("語言包目錄的絕對路徑；供日誌與診斷顯示。")]
	public str Dir {
		get {
			return AppPaths.CombineBase(SubDir);
		}
	}

	[Doc($$"""
	列舉目錄裏的語言包檔案。

	*目錄不存在時回空表而不拋*：語言包還沒放進去是部署階段的常態，
	由呼叫方（{{nameof(AppI18n.Setup)}}）決定這算不算致命錯誤。
	#Rtn[語言代碼；按檔名排序，故選單順序穩定。]
	""")]
	public IList<ILang> ListLangs() {
		var R = new List<ILang>();
		if (!Directory.Exists(Dir)) {
			return R;
		}
		foreach (var File in Directory.GetFiles(Dir, "*" + Ext).OrderBy(x => x, StringComparer.Ordinal)) {
			var Name = Path.GetFileName(File);
			var Code = Name[..^Ext.Length];
			R.Add(new Lang(Code: Code, Type: "Bcp47"));
		}
		return R;
	}

	[Doc($$"""
	讀一個語言的語言包。
	#Prm[{{nameof(Lang)}}][語言代碼。]
	#Rtn[鍵 → 模板；檔案不存在時回 null。]
	""")]
	public IDictionary<str, str>? TryLoad(str Lang) {
		var Path = System.IO.Path.Combine(Dir, Lang + Ext);
		if (!File.Exists(Path)) {
			return null;
		}
		return I18nJson.LoadFile(Path);
	}
}
