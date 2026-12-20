namespace Ngan.Ime.Infra;

[Doc($$"""
應用程式路徑門面：把「程式所在目錄」與「用戶資料目錄」分開。

*GetBaseDir()*：程式檔案所在目錄（可執行檔、語言包、`ExternalRsrc` 等程式資源）。
桌面是執行檔所在目錄，Android 是應用的外部私有目錄。

*GetDataDir()*：用戶資料目錄，默認是 `GetBaseDir()` 下的 `{nameof(IAppPathsExtn.DataDirName)}`；
配置、日誌、快取等執行期資料放這裡。配置是數據，不放程式側的 `ExternalRsrc`。

#Eg[
	```cs
	var DataDir = Di.GetRSvc<IAppPaths>().GetDataDir();
	var LogPath = Di.GetRSvc<IAppPaths>().CombineData("logs", "app.log");
	```
]
""")]
public interface IAppPaths {

	[Doc("程式檔案所在目錄（不含結尾分隔符）。")]
	public str GetBaseDir();

	[Doc($$"""
	用戶資料目錄（不含結尾分隔符）。默認為 {{nameof(GetBaseDir)}} 下的 {{nameof(IAppPathsExtn.DataDirName)}}。
	""")]
	public str GetDataDir();
}

[Doc("應用路徑的拼接擴展：避免各處自己接字串而讓分隔符或相對段不一致。")]
public static class IAppPathsExtn {

	[Doc("用戶資料目錄在 GetBaseDir() 下的目錄名；配置與日誌都在這之下。")]
	public const str DataDirName = "Data";

	[Doc("把相對路徑段拼到程式根目錄（GetBaseDir）下。")]
	public static str CombineBase(
		this IAppPaths z
		,params IList<str> Segs
	){
		return Path.Combine([z.GetBaseDir(), ..Segs]);
	}

	[Doc("把相對路徑段拼到用戶資料目錄（GetDataDir）下。")]
	public static str CombineData(
		this IAppPaths z
		,params IList<str> Segs
	){
		return Path.Combine([z.GetDataDir(), ..Segs]);
	}
}
