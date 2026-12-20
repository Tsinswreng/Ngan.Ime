namespace Ngan.Ime.Android;

using global::Android.Content.Res;
using Ngan.Ime.Infra;

[Doc($$"""
把建置時打進 APK 的公開 ExternalRsrc，複製到 {{nameof(IAppPaths.GetBaseDir)}} 指定的目錄。

*為何需要它*：Android 的 APK 在執行時是唯讀的，APK 的 `assets/` 不能直接以檔案路徑讀寫；
但配置、i18n 等程式還是透過 {{nameof(IAppPaths)}} 以檔案路徑存取資源。
建置時各 csproj 的公開 ExternalRsrc 已合併進 APK assets，本類在啟動早期把它們放回
程式的根目錄，讓執行期看到的樹與桌面版一致。

*為何不直接讀 assets*：資源的使用者不只本類，還有既有的檔案路徑式配置讀取器、
語言包來源等；要改這些使用者等於把 assets 抽象洩漏到業務層。統一先落回檔案系統，
其他元件就完全不必知道 Android 的 assets 存在。

*清單從哪來*：建置時產生的 `TswgExternalRsrc.manifest`（見 {{nameof(ManifestAssetName)}}）。第一行是格式版本，其餘每行是一個
相對路徑；該路徑同時是 APK asset 路徑與 `GetBaseDir` 下的相對路徑。
用清單而不用 `AssetManager.List` 遞迴遞送，是因為空檔案與目錄在 List 的回傳值上
無法可靠區分，且清單可避免複製到不是 ExternalRsrc 的其他 assets。
""")]
public static partial class ExternalRsrcDeployer {

	[Doc("APK assets 內的清單檔名；建置期由 proj/ExternalRsrc.Android.targets 產生。")]
	public const str ManifestAssetName = "TswgExternalRsrc.manifest";

	[Doc("清單目前的格式版本；與建置期 target 的版本號必須一致。")]
	public const str ManifestVersion = "1";

	[Doc($$"""
	把 APK assets 清單裡的所有檔案，覆蓋複製到 {{nameof(IAppPaths.GetBaseDir)}} 下的對應路徑。
	#Prm[{{nameof(Assets)}}][APK 的 asset 存取器。]
	#Prm[{{nameof(AppPaths)}}][應用路徑門面；以此取得 GetBaseDir。]
	#Throw[{{nameof(InvalidOperationException)}}][清單格式版本不符，或清單含有不安全的相對路徑時拋出。]
	#Throw[{{nameof(IOException)}}][清單或某個 asset 讀不到、或寫檔失敗時拋出。]
	""")]
	public static partial void Deploy(AssetManager Assets, IAppPaths AppPaths);

	[Doc($$"""
	複製清單上的一個 asset 到 {{nameof(BaseDir)}} 下的同一個相對路徑。
	#Prm[{{nameof(Assets)}}][APK 的 asset 存取器。]
	#Prm[{{nameof(BaseDir)}}][目標根目錄。]
	#Prm[{{nameof(RelPath)}}][清單上的相對路徑，分隔符可能是 Windows 的反斜線。]
	""")]
	static partial void CopyAsset(AssetManager Assets, str BaseDir, str RelPath);
}
