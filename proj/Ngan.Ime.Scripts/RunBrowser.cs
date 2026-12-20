namespace Ngan.Ime.Scripts;

using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// 啟動瀏覽器端（WebAssembly）的 UI。
///
/// `dotnet run` 會先建置、再由 WebAssembly 的開發伺服器把 wwwroot 與 bundle 供應到本機 URL；
/// 命令會阻塞到伺服器關閉為止。只求界面起得來，後端 API 是否可達不在本命令的保證內。
///
/// 用法：
/// ```sh
/// dotnet run --project proj/Ngan.Ime.Scripts -- RunBrowser
/// ```
[Doc($$"""
啟動 `proj/Avalonia/Ngan.Ime.Browser` 的 Web UI。

其餘引數原樣轉給 `dotnet run`（例如 `--urls http://localhost:5235`）。
""")]
internal static partial class RunBrowser{
	internal static async Task Main(ISCtx Ctx, CT Ct){
		Cd(Ctx.RootDir/"proj/Avalonia/Ngan.Ime.Browser/");
		var Args = new List<str> { "run" };
		Args.AddRange(Ctx.Args);
		await Exe("dotnet", Args, Ct);
	}
}
