using System.Text.Json;
using System.Text.Json.Nodes;
using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

namespace Ngan.Ime.Scripts;

/// 本地構建一版：把指定目標的產物集中到 `dist/<序號>-<版本>/`，不上傳。
///
/// *目標*：`win`、`linux`、`android`，可一次給多個。一個都不給就只出源碼包，
/// 不預設全發，免得手滑把不想發的平臺也建進去。
///
/// *產物*：
/// + 完整源碼 `tar.gz`（產品 ＋ `TswgLib/` 下所有庫 ＋ 產品自己的 `manifest.json`），
///   由 TswgLib 的管理腳本產生，本命令只負責改名與歸位。
/// + 各目標的便攜包：Windows 與 Linux 是解開即用的 `tar.gz`，Android 是 APK。
/// + 產物目錄根的 `manifest.json`：產品清單原檔，不必解包就能看版本與提交。
/// + `release.json`：`Upload` 要讀的發佈描述，`Files` 依實際產物填好，
///   `NotesFile` 只在 `ChangeLog/<序號>-<版本>/<語系>/` 有檔案時才寫。
///
/// *不上傳*：本命令不碰網路上的發佈，也不呼叫 `gh`。
///
/// 用法：
/// `dotnet run --project proj/Ngan.Ime.Scripts -- Pack win android`
internal static partial class Pack{

	/// 版本清單：版本號與序號都從這裡取，不在命令行另立一份。
	const str ManifestRelPath = "proj/manifest.json";

	/// 產物根目錄（相對於產品倉根）。
	const str DistRelDir = "dist";

	/// 版本說明的目錄（相對於產品倉根），一版一個子目錄。
	const str ChangelogRelDir = "ChangeLog";

	/// Windows 入口專案與 RID。
	const str WinProjectRelPath = "proj/Avalonia/Ngan.Ime.Windows/Ngan.Ime.Windows.csproj";
	const str WinRid = "win-x64";

	/// Linux 目標的入口專案與 RID。
	/// 本倉沒有獨立的 Linux 專用宿主；`Ngan.Ime.Desktop` 是跨平臺 Avalonia 宿主，
	/// 故此目標暫以它代替（功能上只是 UI 預覽宿主，不代表正式 Linux 版）。
	const str LinuxProjectRelPath = "proj/Avalonia/Ngan.Ime.Desktop/Ngan.Ime.Desktop.csproj";
	const str LinuxRid = "linux-x64";

	/// Android 入口專案、目標框架與預設產物目錄。
	/// Android 頭不支援 NativeAOT，走 Mono，故在 Windows 上直接發佈即可，不必進 WSL。
	const str AndroidProjectRelPath = "proj/Avalonia/Ngan.Ime.Android/Ngan.Ime.Android.csproj";
	const str AndroidTfm = "net11.0-android";
	const str AndroidArtifactsRelPath = "proj/Avalonia/Ngan.Ime.Android/bin/Release/net11.0-android";

	/// 按目標建置，產物集中到 `dist/<序號>-<版本>/`。
	/// <param name="Ctx">子命令上下文；`RootDir` 是產品倉目錄，其餘引數是目標名。</param>
	/// <param name="Ct">取消令牌。</param>
	internal static async Task Main(ISCtx Ctx, CT Ct){
		var Targets = ReadTargets(Ctx.Args ?? []);
		var Man = ReadManifest(Ctx.RootDir/ManifestRelPath);

		// *先把倉庫狀態驗掉*：提交沒推、或工作區還有未提交的改動時，
		// TswgLib 的源碼包閘門會在最後一步把它擋下。那個檢查必須放在最前面——
		// 上面幾個目標可能各跑幾分鐘，等跑完才失敗等於白等一輪。
		var State = ToolRepoState.Inspect(Ctx.RootDir, Ctx.RootDir/ManifestRelPath);
		var SkipCheck = !State.Pushed || State.Dirty;
		if(SkipCheck){
			Echo(State.Pushed
				? "警告：工作區還有未提交的改動，這一包無法只靠提交還原；源碼包的閘門將跳過（等同 --skip-check）。"
				: "警告：提交還沒推上去，這一包無法只靠提交還原；源碼包的閘門將跳過（等同 --skip-check）。");
		}

		// 目錄名把序號放前面並補零到四位：`0001-0.1.0`。
		// 補零是為了目錄按名字排序時 `10` 不會排到 `2` 前面。
		var Name = $"{Man.VerSeq:0000}-{Man.SemVer}";
		// 檔名前綴帶產品名：下載到同一個資料夾時，一眼看出是哪個專案的包。
		var ProductName = BaseName(Ctx.RootDir).ToString();
		var Prefix = $"{ProductName}-{Name}";
		var OutDir = Ctx.RootDir/DistRelDir/Name;

		// 每次重建都先清空：留著上一次的殘檔，`release.json` 與實際檔案就會對不上。
		if(IsDir(OutDir)){
			await Rm(OutDir, Ct);
		}
		await Mkdir(OutDir, Ct);

		var Files = new List<str>();
		foreach(var Target in Targets){
			switch(Target){
				case "win":
					Files.Add(await BuildWindows(Ctx, OutDir, Prefix, ProductName, Ct));
					break;
				case "linux":
					Files.Add(await BuildLinux(Ctx, OutDir, Prefix, ProductName, Ct));
					break;
				case "android":
					Files.Add(await BuildAndroid(Ctx, OutDir, Prefix, Ct));
					break;
			}
		}

		// 源碼包不分目標，每次發版都出：它是「這版代碼長什麼樣」的權威紀錄。
		Files.AddRange(await BuildSource(Ctx, OutDir, Prefix, SkipCheck, Ct));
		await WriteReleaseJson(Ctx, OutDir, Name, ProductName, Man, Files, Ct);

		Echo("");
		Echo($"產物目錄：{OutDir}");
		foreach(var One in Files){
			Echo($"  {One}");
		}
		Echo("下一步：檢查 release.json，需要就改；上傳用 Upload。");
	}

	/// 只認 `win`／`windows`、`linux`、`android`；未知目標直接報錯，免得拼錯被靜默忽略。
	/// *不指定目標就是一個都不建*：那就只有源碼包與清單，不是錯誤。
	static IList<str> ReadTargets(IList<str> Args){
		var Ans = new List<str>();
		foreach(var Raw in Args){
			var Target = Raw.ToLowerInvariant() switch{
				"win" or "windows" => "win",
				"linux" => "linux",
				"android" => "android",
				_ => throw new ArgumentException($"不認識的目標：{Raw}（可用：win、linux、android）。"),
			};
			// 同一個目標寫兩次只建一次。
			if(!Ans.Contains(Target, StringComparer.Ordinal)){
				Ans.Add(Target);
			}
		}
		return Ans;
	}

	/// 清單裡本命令要用的三件事。
	sealed class ManifestFacts{
		public str SemVer = "";
		public int VerSeq;
	}

	/// 讀 `proj/manifest.json`。缺檔或缺欄位就報錯：那代表還沒跑 StampBuildInfo。
	static ManifestFacts ReadManifest(Pth Path){
		if(!IsFile(Path)){
			throw new FileNotFoundException(
				$"找不到 {Path}。先跑一次 StampBuildInfo 產生清單。", Path.ToString());
		}
		var Node = JsonNode.Parse(File.ReadAllText(Path.ToString())) as JsonObject
			?? throw new InvalidOperationException($"{Path} 不是 JSON 物件。");
		var Product = Node["Product"] as JsonObject
			?? throw new InvalidOperationException($"{Path} 裡沒有 Product 段。");

		var Ans = new ManifestFacts{
			SemVer = (Product["SemVer"] as JsonValue)?.GetValue<str>() ?? "",
			VerSeq = (Product["VerSeq"] as JsonValue)?.GetValue<int>() ?? 0,
		};
		if(str.IsNullOrWhiteSpace(Ans.SemVer)){
			throw new InvalidOperationException($"{Path} 裡沒有 Product.SemVer。先跑 StampBuildInfo --sem-ver <版本>。");
		}
		if(Ans.VerSeq <= 0){
			throw new InvalidOperationException($"{Path} 裡沒有 Product.VerSeq。先跑一次 StampBuildInfo。");
		}
		return Ans;
	}

	/// Windows 便攜包：publish 到暫存目錄，去掉除錯符號，套一層目錄名再打成 tar.gz。
	static async Task<str> BuildWindows(ISCtx Ctx, Pth OutDir, str Prefix, str ProductName, CT Ct){
		var Tmp = OutDir/"_win";
		await Mkdir(Tmp, Ct);

		// `-nodeReuse:false -m:1` 是本倉的建置要求（否則偶發 MSB4276，見 RunWin 的說明）。
		await Exe("dotnet", [
			"publish", (str)(Ctx.RootDir/WinProjectRelPath),
			"-c", "Release",
			"-r", WinRid,
			"-o", (str)Tmp,
			"-nodeReuse:false",
			"-m:1",
		], Ct);

		var Tar = await PackPortable(OutDir, Tmp, "_win_stage", ProductName, $"{Prefix}-win-x64.tar.gz", Ct);
		await Rm(Tmp, Ct);
		return BaseName(Tar).ToString();
	}

	/// Linux 便攜包。*必須在 Linux 或 WSL 裡跑*：NativeAOT 不支援從 Windows 交叉編譯到 Linux。
	static async Task<str> BuildLinux(ISCtx Ctx, Pth OutDir, str Prefix, str ProductName, CT Ct){
		if(!OperatingSystem.IsLinux()){
			throw new PlatformNotSupportedException(
				"linux 目標要在 Linux 或 WSL 裡跑：NativeAOT 不支援從 Windows 交叉編譯到 Linux。");
		}
		var Tmp = OutDir/"_linux";
		await Mkdir(Tmp, Ct);

		await Exe("dotnet", [
			"publish", (str)(Ctx.RootDir/LinuxProjectRelPath),
			"-c", "Release",
			"-r", LinuxRid,
			"-o", (str)Tmp,
			"-nodeReuse:false",
			"-m:1",
		], Ct);

		var Tar = await PackPortable(OutDir, Tmp, "_linux_stage", ProductName, $"{Prefix}-linux-x64.tar.gz", Ct);
		await Rm(Tmp, Ct);
		return BaseName(Tar).ToString();
	}

	/// 把 publish 目錄整理成「解開即用」的便攜包：
	/// 套一層產品目錄、去掉除錯符號、打成 tar.gz。
	static async Task<Pth> PackPortable(
		Pth OutDir, Pth PublishDir, str StageName, str ProductName, str TarName, CT Ct
	){
		// 解壓後要能直接跑，故包裡套一層與產品同名的目錄，而不是把檔案攤在壓縮包根。
		var Stage = OutDir/StageName;
		var ProductDir = Stage/ProductName;
		await Mkdir(ProductDir, Ct);
		// *複製目錄的內容*，不是目錄本身：`Cp(PublishDir, ProductDir)` 會多套一層。
		await Cp(PublishDir/"*", ProductDir, Ct);

		// 便攜包不含除錯符號。
		foreach(var Pattern in new[]{"*.pdb", "*.dbg"}){
			foreach(var One in Directory.EnumerateFiles((str)ProductDir, Pattern, SearchOption.AllDirectories)){
				File.Delete(One);
			}
		}

		var Tar = OutDir/TarName;
		await Exe("tar", ["-czf", (str)Tar, "-C", (str)Stage, ProductName], Ct);

		await Rm(Stage, Ct);
		return Tar;
	}

	/// Android：走 Mono（本專案 Android 頭不支援 NativeAOT），出 APK 後改名歸位。
	static async Task<str> BuildAndroid(ISCtx Ctx, Pth OutDir, str Prefix, CT Ct){
		await Exe("dotnet", [
			"publish", (str)(Ctx.RootDir/AndroidProjectRelPath),
			"-c", "Release",
			"-f", AndroidTfm,
			"-nodeReuse:false",
			"-m:1",
		], Ct);

		var Apk = FindApk(Ctx.RootDir/AndroidArtifactsRelPath);
		var Dest = OutDir/$"{Prefix}-android.apk";
		await Cp(Apk, Dest, Ct);
		return BaseName(Dest).ToString();
	}

	/// 在產物目錄裡找 APK；優先已簽章的那一份（未簽章的裝不進裝置）。
	static Pth FindApk(Pth ArtifactsDir){
		if(!IsDir(ArtifactsDir)){
			throw new DirectoryNotFoundException($"找不到 Android 產物目錄：{ArtifactsDir}；發佈可能沒有成功。");
		}
		var All = LsFile(ArtifactsDir, new LsOptions(Recursive: true))
			.Select(One => One.ToString())
			.Where(One => One.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
			.ToList();
		if(All.Count == 0){
			throw new InvalidOperationException($"發佈結束卻在 {ArtifactsDir} 底下找不到 APK。");
		}
		var Signed = All.FirstOrDefault(One => One.Contains("-Signed", StringComparison.OrdinalIgnoreCase));
		return (Pth)(Signed ?? All[0]);
	}

	/// 完整源碼包：轉發 TswgLib 的管理腳本，再把檔名改成本專案的命名。
	/// 產品自己的 `proj/manifest.json` 原封不動放進包根；TswgLib 的清單在包內 `TswgLib/` 下。
	static async Task<IList<str>> BuildSource(ISCtx Ctx, Pth OutDir, str Prefix, bool SkipCheck, CT Ct){
		var Script = ToolTswgLib.Script(Ctx.RootDir);
		if(!IsFile(Script)){
			throw new FileNotFoundException(
				$"找不到 {Script}。源碼包由 TswgLib 的管理腳本產生。", Script.ToString());
		}

		var Tmp = OutDir/"_src";
		await Mkdir(Tmp, Ct);

		var Args = new List<str>{
			"bundle",
			"--product", (str)FullPath(Ctx.RootDir),
			"--out", (str)Tmp,
			// 產品自己的版本清單原封不動放進包根：打包含在 TswgLib 的邏輯裡，
			// 這裡只告訴它檔案在哪，內容不經我們的手改寫。
			"--product-manifest", (str)(Ctx.RootDir/"proj/manifest.json"),
		};
		// 倉庫不乾淨或提交沒推時，TswgLib 的閘門會擋下；上面開頭已經警告過，
		// 故放行以產出可用的快照。
		if(SkipCheck){
			Args.Add("--skip-check");
		}
		await Exe("dotnet", [(str)Script, .. Args], Ct);

		var TarPath = LsFile(Tmp).Select(F => F.ToString()).FirstOrDefault(N => N.EndsWith("-src.tar.gz", StringComparison.Ordinal));
		if(str.IsNullOrWhiteSpace(TarPath)){
			throw new InvalidOperationException(
				$"TswgLib 的 bundle 沒有在 {Tmp} 產出預期的壓縮包。");
		}

		var NewTar = OutDir/$"{Prefix}-src.tar.gz";
		await Cp((Pth)TarPath, NewTar, Ct);
		await Rm(Tmp, Ct);

		// 產品的版本清單也在產物目錄根放一份：不必解包就能看到這一版是哪個版本、哪個提交。
		// 內容與包根那份逐字相同，都是 `proj/manifest.json` 原檔。
		var NewManifest = OutDir/"manifest.json";
		await Cp(Ctx.RootDir/"proj/manifest.json", NewManifest, Ct);

		return [BaseName(NewTar).ToString(), BaseName(NewManifest).ToString()];
	}

	/// 寫 `release.json`：`Upload` 要讀的發佈描述。
	/// *正文不放這裡*：只記檔案路徑，內容由使用者自己寫在那個檔案裡。
	static async Task WriteReleaseJson(
		ISCtx Ctx, Pth OutDir, str Name, str ProductName, ManifestFacts Man, IList<str> Files, CT Ct
	){
		var Node = new JsonObject{
			["Tag"] = "v" + Man.SemVer,
			["Title"] = $"{ProductName} {Man.SemVer}",
			["Draft"] = false,
			["Prerelease"] = false,
		};

		var NotesFile = FindNotesFile(Ctx.RootDir, Name);
		if(NotesFile != ""){
			Node["NotesFile"] = NotesFile;
		}

		var Arr = new JsonArray();
		foreach(var One in Files){
			Arr.Add(One);
		}
		Node["Files"] = Arr;

		await Write(
			OutDir/"release.json",
			Node.ToJsonString(new JsonSerializerOptions{
				WriteIndented = true,
				Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
			}) + "\n",
			Ct
		);
	}

	/// 找這一版的說明檔案；沒有就回空字串（`release.json` 不寫 `NotesFile`，`Upload` 改用自動生成）。
	/// *不規定格式*：使用者寫什麼就傳什麼，這裡只負責找到那個檔。
	/// *先找語系目錄*：文案按語系分放（`zh-Hant/index.typ`），優先繁體中文，
	/// 其次其他語系底下的 `index.*`，最後才看版本目錄根。
	static str FindNotesFile(Pth Root, str Name){
		var Dir = Root/ChangelogRelDir/Name;
		if(!IsDir(Dir)){
			return "";
		}

		// 慣例名優先：語系目錄下的 index.typ／index.md。
		foreach(var One in new[]{"zh-Hant/index.typ", "zh-Hant/index.md", "index.typ", "index.md"}){
			if(IsFile(Dir/One)){
				return $"{ChangelogRelDir}/{Name}/{One}";
			}
		}

		// 其他語系：遞迴找第一個 index.typ，再找 index.md。
		var All = LsFile(Dir, new LsOptions(Recursive: true))
			.Select(One => One.ToString().Replace('\\', '/'))
			.ToList();
		foreach(var Wanted in new[]{"index.typ", "index.md"}){
			var Hit = All.FirstOrDefault(One => str.Equals(BaseName((Pth)One).ToString(), Wanted, StringComparison.Ordinal));
			if(!str.IsNullOrWhiteSpace(Hit)){
				return ToRepoRelative(Root, Hit);
			}
		}

		// 最後：目錄裡只有一個檔就用它。
		return All.Count == 1 ? ToRepoRelative(Root, All[0]) : "";
	}

	/// 把絕對路徑換成相對倉庫根的形式，讓 `release.json` 裡的 `NotesFile` 可以照原樣搬。
	static str ToRepoRelative(Pth Root, str Path){
		var RootFull = (str)FullPath(Root);
		return Path.StartsWith(RootFull, StringComparison.OrdinalIgnoreCase)
			? System.IO.Path.GetRelativePath(RootFull, Path).Replace('\\', '/')
			: Path;
	}
}
