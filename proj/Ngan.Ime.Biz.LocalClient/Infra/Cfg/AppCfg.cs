namespace Ngan.Ime.Biz.LocalClient.Infra.Cfg;

using Ngan.Ime.Infra;
using Ngan.Ime.Infra.Cfg;
using Tsinswreng.CsKeyNode;

using Tsinswreng.CsCore;
using Tsinswreng.CsCfg;
using Tsinswreng.CsCfg.Json;
using Tsinswreng.CsCfg.Jsonr;

[Doc($$"""
本應用的客戶端配置門面。

*雙源*: 兩份配置檔疊在一起, 只讀那份在前——

1. 出廠那份: 由啟動參數 `--cfg <路徑>` 指定; 沒給時用用戶資料目錄下的 `App.json`。
   開發者手寫, 只讀。內容是 jsonr，副檔名仍是 `.json`。可以不存在, 不存在就是空源。
2. 日常那份: GUI 保存的那份, 唯一可寫源。位置由出廠配置的引導鍵決定。

*配置是數據*：兩份檔都在用戶資料目錄（`IAppPaths.GetDataDir()`，默認 `Data/`）之下，
不是程式側的 `ExternalRsrc`，也不是 exe 同層。

*同一個鍵兩邊都有時*: 出廠那份贏。代價是 GUI 上改了卻看不出為什麼沒生效——
所以 `TryGet` 會吐出命中的源，設定頁可以據此顯示「此項由配置文件接管」。

#Eg[
	```cs
	// 宿主在建立容器之前接好; 之後任何地方都能用
	AppCfg.Inst.Setup(AppPathsDirBase.Inst);

	var FontSize = AppCfg.Inst.Get(KeysAppCfg.Keyboard.Font.BaseFontSize);
	```
]
""")]
public partial class AppCfg : LayeredCfgAccessor {

	[Doc("全局唯一實例。宿主的 `DiXxx` 在建容器之前呼叫 Setup，之後人人取這一個。")]
	public static AppCfg Inst { get; } = new();

	[Doc("開發者手寫的出廠配置檔名，位於用戶資料目錄下。可以不存在。內容是 jsonr，副檔名仍是 `.json`。")]
	public const str RoCfgFileName = "App.json";

	[Doc("出廠那份源的技術標識; 設定頁據此顯示「這一項由誰提供」。")]
	public const str RoSrcName = "file";

	[Doc("日常那份源的技術標識。")]
	public const str RwSrcName = "gui";

	[Doc(@$"
	出廠那份的讀者。{nameof(Setup)} 之後才有值; 檔案不存在時它是一個空源(取值全走鍵上宣告的默認值)。

	對外只給 {nameof(ICfgReader)}: 這一層不該有人以為它寫得進去。
	")]
	public ICfgReader? RoCfg { get; private set; }

	[Doc(@$"
	日常那份的訪問器。{nameof(Setup)} 之後才有值。

	對外只給 {nameof(ICfgAccessor)}: 呼叫方要寫配置就走這裡, 不要自己去開檔。
	")]
	public ICfgAccessor? RwCfg { get; private set; }

	[Doc(@$"出廠配置檔的實際路徑(絕對)。{nameof(Setup)} 之後才有值, 供日誌與診斷顯示。")]
	public str RoCfgPath { get; private set; } = "";

	[Doc(@$"日常配置檔的實際路徑(絕對)。{nameof(Setup)} 之後才有值, 供日誌與診斷顯示。")]
	public str RwCfgPath { get; private set; } = "";

	[Doc($$"""
	接上用戶資料目錄裡的兩個源並疊起來。宿主各呼叫一次，必須早於任何取配置的地方。

	日常配置檔的位置由引導鍵 {{nameof(KeysAppCfg.RwCfgPath)}} 決定, 它的默認值就是默認檔名;
	出廠檔裡寫了這個鍵就以出廠檔為準。

	*重跑 `Setup`* 會重建兩個源, 已訂閱舊源事件的訂閱者要自己重新訂閱。

	#Prm[{{nameof(AppPaths)}}][應用路徑門面；配置檔放在其用戶資料目錄下。]
	#Prm[{{nameof(RoCfgPath)}}][`--cfg` 指定的出廠配置路徑；null 表示用資料目錄下的默認檔名。]
	#Throw[{{nameof(FileNotFoundException)}}][顯式給了路徑但檔案不存在時。]
	#Throw[{{nameof(IOException)}}][檔案開不起來時；那屬於部署錯誤，不靜默降級。]
	""")]
	public partial void Setup(IAppPaths AppPaths, str? RoCfgPath = null);

	[Doc($$"""
	把一個字符串鍵補成宿主認定的默認值——**只在它目前為空／null 時**才寫。
	#Prm[{{nameof(Key)}}][要補的鍵。]
	#Prm[{{nameof(Value)}}][默認值；空串時什麼都不做。]
	#Rtn[確實寫入了新值時 true。]
	""")]
	public partial bool SetDefaultIfBlank(KeyNode<str> Key, str Value);

	[Doc($$"""
	從命令列參數取出 `--cfg <路徑>`；`--cfg a.json` 與 `--cfg=a.json` 都認。
	沒給就回 null，由 {{nameof(Setup)}} 退回用戶資料目錄下的默認檔名。
	#Prm[{{nameof(Args)}}][命令列參數。]
	#Throw[{{nameof(ArgumentException)}}][`--cfg` 後面沒有值時。]
	""")]
	public static partial str? ParseRoCfgPath(IList<str> Args);

	[Doc("開一份只讀源，並把 jsonr 的語法錯誤換成含檔名與行列的訊息。")]
	private static partial JsonrFileCfgReader OpenReader(str Path);

	[Doc("開一份可寫源；錯誤處置同 OpenReader。")]
	private static partial JsonrFileCfgAccessor OpenAccessor(str Path);
}
