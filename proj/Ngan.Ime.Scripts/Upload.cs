using System.Text.Json.Nodes;
using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

namespace Ngan.Ime.Scripts;

/// 把 `Pack` 產出的目錄上傳到 GitHub Release。
///
/// *資訊全部來自檔案*：命令只收一個目錄，其餘（標籤、標題、草稿、說明、要上傳哪些檔）
/// 都讀那個目錄裡的 `release.json`。要改什麼就改檔案，不必記一堆旗標。
///
/// *說明是路徑不是正文*：`release.json` 的 `NotesFile` 指向一個檔案（相對於產品倉根），
/// 本命令把那個路徑直接交給 `gh --notes-file`，內容原樣上傳，不轉換格式。
/// 沒有 `NotesFile` 時改用 `--generate-notes`，讓 GitHub 依提交自動生成。
///
/// 用法：
/// `dotnet run --project proj/Ngan.Ime.Scripts -- Upload dist/0001-0.1.0`
/// `dotnet run --project proj/Ngan.Ime.Scripts -- Upload --dry-run`
internal static partial class Upload{

	/// 產物根目錄（相對於產品倉根），與 `Pack` 一致。
	const str DistRelDir = "dist";

	/// 描述檔名；`Pack` 寫、本命令讀。
	const str ReleaseJsonName = "release.json";

	/// 讀目錄裡的描述並上傳。
	/// 讀目錄裡的 `release.json` 並上傳；`--dry-run` 只印命令。
	/// <param name="Ctx">子命令上下文；`RootDir` 是產品倉目錄，`Args` 可給目錄與 `--dry-run`。</param>
	/// <param name="Ct">取消令牌。</param>
	internal static async Task Main(ISCtx Ctx, CT Ct){
		var Args = Ctx.Args ?? [];
		var DryRun = false;
		str? DirArg = null;
		foreach(var One in Args){
			if(str.Equals(One, "--dry-run", StringComparison.Ordinal)){
				DryRun = true;
				continue;
			}
			if(One.StartsWith("--", StringComparison.Ordinal)){
				throw new ArgumentException($"Upload 不認識的參數：{One}（只接受目錄與 --dry-run）。");
			}
			if(DirArg is not null){
				throw new ArgumentException($"Upload 只收一個目錄：多給了 {One}。");
			}
			DirArg = One;
		}

		var Dir = ResolveDir(Ctx.RootDir, DirArg);
		var Info = ReadReleaseJson(Dir);
		Echo($"發佈目錄：{Dir}");
		Echo($"  標籤 {Info.Tag}、標題 {Info.Title}" + (Info.Draft ? "、草稿" : ""));

		// step 1: 檔案都要在，缺一個就停：`gh` 那種「半份上傳」的失敗最難收拾。
		var Files = new List<Pth>();
		foreach(var One in Info.Files){
			var Full = Dir/One;
			if(!IsFile(Full)){
				throw new FileNotFoundException(
					$"{ReleaseJsonName} 列的檔案不存在：{Full}", Full.ToString());
			}
			Files.Add(Full);
		}

		// step 2: 說明檔（可選）。*路徑相對於產品倉根*，與 release.json 裡寫法一致。
		Pth? NotesPath = null;
		if(!str.IsNullOrWhiteSpace(Info.NotesFile)){
			var Full = Ctx.RootDir/Info.NotesFile;
			if(!IsFile(Full)){
				throw new FileNotFoundException(
					$"{ReleaseJsonName} 的 NotesFile 不存在：{Full}", Full.ToString());
			}
			NotesPath = Full;
		}

		// step 3: 組 `gh` 參數。正文一律走檔案或自動生成，不從命令行塞長文字。
		var GhArgs = new List<str>{"release", "create", Info.Tag};
		foreach(var One in Files){
			GhArgs.Add((str)One);
		}
		GhArgs.Add("--title");
		GhArgs.Add(Info.Title);
		if(NotesPath is not null){
			GhArgs.Add("--notes-file");
			GhArgs.Add((str)NotesPath);
		}else{
			// 沒有說明檔就讓 GitHub 依提交自動生成，不留空白正文。
			GhArgs.Add("--generate-notes");
		}
		if(Info.Draft){
			GhArgs.Add("--draft");
		}
		if(Info.Prerelease){
			GhArgs.Add("--prerelease");
		}

		if(DryRun){
			Echo("");
			Echo("dry-run：");
			Echo("gh " + string.Join(' ', GhArgs.Select(QuoteIfNeeded)));
			return;
		}

		// step 4: 真的上傳。失敗時 `gh` 自己會說明原因（未登入、標籤已存在等）。
		await Exe("gh", GhArgs, Ct);
		Echo("");
		Echo($"已發佈 {Info.Tag}（{Files.Count} 個檔案）。");
	}

	/// 決定要讀哪個目錄：給了就用給的（相對產品倉根），沒給就取 `dist/` 下名字最大的那一個。
	/// *按名字排序*：目錄名是補零的序號加版本，字母序即發布序。
	static Pth ResolveDir(Pth RootDir, str? DirArg){
		if(DirArg is not null){
			return Path.IsPathRooted(DirArg) ? (Pth)DirArg : RootDir/DirArg;
		}

		var DistDir = RootDir/DistRelDir;
		if(!IsDir(DistDir)){
			throw new DirectoryNotFoundException($"找不到 {DistDir}；先跑一次 Pack 建出產物。");
		}
		var Latest = LsDir(DistDir)
			.Select(X => X.ToString())
			.OrderByDescending(N => N, StringComparer.Ordinal)
			.FirstOrDefault();
		if(str.IsNullOrWhiteSpace(Latest)){
			throw new DirectoryNotFoundException($"{DistDir} 底下沒有版本目錄；先跑一次 Pack。");
		}
		return Latest;
	}

	/// `release.json` 的內容。欄位少，用一個小型別帶過，不必為了它進 Core。
	sealed class ReleaseInfo{
		public str Tag = "";
		public str Title = "";
		public bool Draft;
		public bool Prerelease;
		public str NotesFile = "";
		public IList<str> Files = [];
	}

	/// 讀並驗證描述檔。必填欄位缺了就直接報錯，不猜。
	static ReleaseInfo ReadReleaseJson(Pth Dir){
		var Path = Dir/ReleaseJsonName;
		if(!IsFile(Path)){
			throw new FileNotFoundException(
				$"找不到 {Path}；它由 Pack 產生。", Path.ToString());
		}

		var Node = JsonNode.Parse(File.ReadAllText(Path.ToString())) as JsonObject
			?? throw new InvalidOperationException($"{Path} 不是 JSON 物件。");

		var Ans = new ReleaseInfo{
			Tag = (Node["Tag"] as JsonValue)?.GetValue<str>() ?? "",
			Title = (Node["Title"] as JsonValue)?.GetValue<str>() ?? "",
			Draft = (Node["Draft"] as JsonValue)?.GetValue<bool>() ?? false,
			Prerelease = (Node["Prerelease"] as JsonValue)?.GetValue<bool>() ?? false,
			NotesFile = (Node["NotesFile"] as JsonValue)?.GetValue<str>() ?? "",
		};

		if(str.IsNullOrWhiteSpace(Ans.Tag)){
			throw new InvalidOperationException($"{Path} 沒有 Tag。");
		}
		if(str.IsNullOrWhiteSpace(Ans.Title)){
			// 標題不是必要資訊，缺了就退回標籤，免得為了一個顯示名卡住發佈。
			Ans.Title = Ans.Tag;
		}
		if(Node["Files"] is not JsonArray Arr || Arr.Count == 0){
			throw new InvalidOperationException($"{Path} 的 Files 是空的。");
		}
		foreach(var One in Arr){
			var Name = (One as JsonValue)?.GetValue<str>() ?? "";
			if(str.IsNullOrWhiteSpace(Name)){
				throw new InvalidOperationException($"{Path} 的 Files 裡有空值。");
			}
			Ans.Files.Add(Name);
		}
		return Ans;
	}

	/// 參數含空白時才加引號，方便把要執行的命令原樣貼出去重跑。
	static str QuoteIfNeeded(str Value){
		return Value.Contains(' ') ? "\"" + Value + "\"" : Value;
	}
}
