// Impl: 聲明見 ExternalRsrcDeployer.cs。
namespace Ngan.Ime.Android;

using global::Android.Content.Res;
using System.Text;
using Ngan.Ime.Infra;

public static partial class ExternalRsrcDeployer {

	public static partial void Deploy(AssetManager Assets, IAppPaths AppPaths) {
		// 1: 目標根目錄可能還沒建立；GetExternalFilesDir 回傳的路徑不一定存在。
		var BaseDir = AppPaths.GetBaseDir();
		Directory.CreateDirectory(BaseDir);

		// 2: 先驗清單格式版本，避免把未來格式的路徑當成一般路徑胡亂搬。
		using var Reader = new StreamReader(Assets.Open(ManifestAssetName), Encoding.UTF8);
		var Version = Reader.ReadLine();
		if (Version != ManifestVersion) {
			throw new InvalidOperationException(Todo.I18n(
				$"ExternalRsrc 清單版本不符：檔案內為「{Version}」，程式預期「{ManifestVersion}」。"
			));
		}

		// 3: 清單一行一個檔案；空行忽略，其餘逐一從 assets 複製到 GetBaseDir 下。
		str? Line;
		while ((Line = Reader.ReadLine()) is not null) {
			if (str.IsNullOrWhiteSpace(Line)) {
				continue;
			}
			CopyAsset(Assets, BaseDir, Line);
		}
	}

	static partial void CopyAsset(AssetManager Assets, str BaseDir, str RelPath) {
		// 1: Windows 建置寫出的清單可能是反斜線；Android 的 asset 路徑一律用正斜線。
		//    同時拒絕絕對路徑與 .／.. 段，避免清單意外把檔案寫到 GetBaseDir 之外。
		var Rel = RelPath.Trim().Replace('\\', '/');
		if (Rel.Length == 0 || Rel[0] == '/') {
			throw new InvalidOperationException(Todo.I18n($"ExternalRsrc 清單含有不安全的相對路徑：{RelPath}"));
		}
		foreach (var Seg in Rel.Split('/', StringSplitOptions.RemoveEmptyEntries)) {
			if (Seg == "." || Seg == "..") {
				throw new InvalidOperationException(Todo.I18n($"ExternalRsrc 清單含有不安全的相對路徑：{RelPath}"));
			}
		}

		// 2: 目標的父目錄先建好，再把 asset 串流寫成檔案；每次啟動覆蓋，
		//    與桌面版「出廠資源以版控內容為準」的語義一致。
		var DestPath = Path.Combine(BaseDir, Rel);
		var ParentDir = Path.GetDirectoryName(DestPath);
		if (!str.IsNullOrEmpty(ParentDir)) {
			Directory.CreateDirectory(ParentDir);
		}
		using var Input = Assets.Open(Rel);
		using var Output = File.Create(DestPath);
		Input.CopyTo(Output);
	}
}
