using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LibGit2Sharp;
using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

namespace Ngan.Ime.Scripts;

/// 寫出 `proj/manifest.json`：這份產品的版本清單。
///
/// *結構*：根目錄只有 `GeneratedAt` 與 `Product` 兩段。相依套件（含 `TswgLib` 底下那些庫）
/// 不進這一份，它們與 NuGet 套件的版本同一個地位。
///
/// *為何要這份清單*：AOT 發布後只剩一個 exe，執行期問不到 git；把資訊寫成檔案、
/// 跟著代碼提交、再編進 `Ngan.Ime.Core`，歸檔包解開也能編，資訊也不會丟。
///
/// *版本號*：帶 `--sem-ver 0.2.0` 就用傳進來的值；不帶就沿用清單裡現有的 `SemVer`。
/// 全產品一個號（Windows、Linux、Android 共用）。
///
/// *發布序號 `VerSeq`*：從 1 起，語義版本變了才加一。它與語義版本一一對應，
/// 但只管單調遞增；Android 的 `ApplicationVersion`（versionCode）直接取這個值，不換算。
/// 同一版重跑命令不會動它，否則重跑一次建置就像發了一個新版本。
///
/// 用法：
/// `dotnet run --project proj/Ngan.Ime.Scripts -- StampBuildInfo`
/// `dotnet run --project proj/Ngan.Ime.Scripts -- StampBuildInfo --sem-ver 0.2.0`
internal static partial class StampBuildInfo{

	/// 版本清單，進版控，並由 `Ngan.Ime.Core.csproj` 以 `EmbeddedResource` 編進組件。
	const str ManifestRelPath = "proj/manifest.json";

	/// Android 入口的專案檔：版本號也要同步到那裡（`versionCode` 與 `versionName`）。
	const str AndroidCsprojRelPath = "proj/Avalonia/Ngan.Ime.Android/Ngan.Ime.Android.csproj";

	/// 讀倉庫狀態與版本號，寫出清單。
	/// 讀倉庫狀態與版本號，寫出清單並同步 Android 的版本屬性。
	/// <param name="Ctx">子命令上下文；`RootDir` 是產品倉目錄。</param>
	/// <param name="Ct">取消令牌。</param>
	internal static async Task Main(ISCtx Ctx, CT Ct){
		var Args = Ctx.Args ?? [];

		// 參數錯了就給一句人能讀的話，不要把堆疊倒給使用者。
		bool HasSemVerArg;
		str SemVerArg;
		try{
			(HasSemVerArg, SemVerArg) = ReadSemVerArg(Args);
		}catch(ArgumentException Ex){
			Console.Error.WriteLine(Ex.Message);
			Environment.ExitCode = 2;
			return;
		}

		var ManifestPath = Ctx.RootDir/ManifestRelPath;
		// *第一次用時清單還不存在*：允許直接建立，但版本號必須由命令列給，
		// 否則既沒有舊值可沿用、也猜不出該叫幾版。
		if(!IsFile(ManifestPath) && !HasSemVerArg){
			throw new InvalidOperationException(
				$"找不到 {ManifestPath}；第一次用請帶 --sem-ver <版本號>。");
		}

		// step 1: 版本號。命令給了就用命令的；沒給就沿用清單裡既有的值。
		var Old = ReadOldManifest(ManifestPath);
		var SemVer = HasSemVerArg ? SemVerArg.Trim() : Old.SemVer;
		if(str.IsNullOrWhiteSpace(SemVer)){
			throw new InvalidOperationException(
				$"{ManifestPath} 裡沒有 Product.SemVer。第一次用請帶 --sem-ver，例如 --sem-ver 0.1.0。");
		}
		// 發布序號與語義版本一一對應：版本沒變就不動，變了才加一。
		var VerSeq = MkVerSeq(Old, SemVer);

		// step 2: 讀倉庫。用 LibGit2Sharp，不叫外部 git：輸出結構化，
		//         不隨 git 版本的文字格式或 locale 變，也不要求機器上有 git。
		var RepoPath = Repository.Discover(Ctx.RootDir.ToString());
		if(str.IsNullOrWhiteSpace(RepoPath)){
			throw new InvalidOperationException($"{Ctx.RootDir} 不在任何 git 倉庫裡，問不到提交與分支。");
		}

		var Info = new GitFacts();
		using(var Repo = new Repository(RepoPath)){
			var Tip = Repo.Head.Tip
				?? throw new InvalidOperationException("這個倉庫還沒有任何提交，沒有東西可記錄。");
			// *記完整四十位*：重建時要靠它定位；界面顯示時再截短。
			Info.Commit = Tip.Sha;
			// *提交時刻*：用 committer 時間。rebase／cherry-pick 之後 author 時間可能還是原作者的舊時間，
			// 而 committer 時間才是這份代碼落進這條線的時刻。
			Info.CommittedAt = MkIsoTime(Tip.Committer.When);
			// *分離頭部沒有分支名*：記成 `HEAD`，顯示端會翻成「分離頭部」。
			Info.Branch = Repo.Info.IsHeadDetached ? "HEAD" : Repo.Head.FriendlyName;
			Info.Url = NormalizeGitUrl(Repo.Network.Remotes["origin"]?.Url ?? "");
			Info.Tag = FindHeadTag(Repo, Tip);
		}

		// *Dirty 的兩個來源*：提交還沒推上去，或工作區有未提交改動。
		// 任一成立就代表「只靠位址、分支、提交還原不出這一份」。
		// 判斷集中在 ToolRepoState：Pack 也要用同一套，免得兩處對「髒」的定義不一致。
		var State = ToolRepoState.Inspect(Ctx.RootDir, ManifestPath);
		Info.Dirty = !State.Pushed || State.Dirty;

		// step 3: 寫清單。`GeneratedAt` 帶本地時區偏移。
		var GeneratedAt = MkIsoTime(DateTimeOffset.Now);
		await Write(ManifestPath, MkManifestJson(SemVer, VerSeq, Info, GeneratedAt), Ct);
		Echo($"已寫出 {ManifestPath}");
		Echo($"  版本 {SemVer}、序號 {VerSeq}、提交 {Info.Commit[..7]}、分支 {Info.Branch}、遠端 {Info.Url}");
		Echo($"  代碼時刻 {Info.CommittedAt}" + (Info.Tag == "" ? "" : $"、標籤 {Info.Tag}"));

		// step 4: Android 的版本屬性同步。`ApplicationVersion` 直接吃發布序號，不換算；
		//         `ApplicationDisplayVersion` 吃語義版本。兩者都來自清單，故不會各說各話。
		var AndroidCsproj = Ctx.RootDir/AndroidCsprojRelPath;
		if(IsFile(AndroidCsproj)){
			var Changed = await SyncAndroidVersion(AndroidCsproj, VerSeq, SemVer, Ct);
			Echo(Changed
				? $"  已同步 Android 版本：versionCode {VerSeq}、versionName {SemVer}"
				: $"  Android 版本已是 versionCode {VerSeq}、versionName {SemVer}");
		}else{
			Echo($"  警告：找不到 {AndroidCsproj}，Android 版本未同步。");
		}

		// step 5: 工作區還有別的改動時提醒。記錄的提交不含那些改動，
		//         但本命令不替使用者決定要不要提交，只把事實說出來。
		if(Info.Dirty){
			Echo("");
			Echo("注意：這一版還沒推上去，或工作區還有其他未提交的改動。");
			Echo("      那樣的狀態無法只靠清單還原；發版前先提交並推送，再跑一次本命令。");
		}
	}

	/// 從倉庫讀出來的事實，一次帶完，避免在 Main 裡散成一堆局部變數。
	sealed class GitFacts{
		public str Commit = "";
		public str CommittedAt = "";
		public str Branch = "";
		public str Url = "";
		public str Tag = "";
		public bool Dirty;
	}

	/// 讀 `--sem-ver <值>`；只認這一個參數，拼錯的旗標若被忽略，使用者會以為版本改了其實沒改。
	static (bool Has, str Value) ReadSemVerArg(IList<str> Args){
		if(Args.Count == 0){
			return (false, "");
		}
		if(!str.Equals(Args[0], "--sem-ver", StringComparison.Ordinal)){
			throw new ArgumentException($"StampBuildInfo 不認識的參數：{Args[0]}（只接受 --sem-ver <版本號>）。");
		}
		if(Args.Count < 2 || str.IsNullOrWhiteSpace(Args[1])){
			throw new ArgumentException("--sem-ver 後面要接版本號，例如 --sem-ver 0.2.0。");
		}
		if(Args.Count > 2){
			throw new ArgumentException($"--sem-ver 之後不能再接參數：{Args[2]}。");
		}
		return (true, Args[1]);
	}

	/// 舊清單裡本命令要沿用的東西：語義版本與發布序號。
	sealed class OldManifest{
		public str SemVer = "";
		public int VerSeq;
	}

	/// 讀舊清單；檔案壞掉或沒有這些鍵就當作沒有，由呼叫方決定要不要報錯。
	static OldManifest ReadOldManifest(Pth Path){
		var Ans = new OldManifest();
		try{
			var Node = JsonNode.Parse(File.ReadAllText(Path.ToString())) as JsonObject;
			if(Node?["Product"] is not JsonObject Product){
				return Ans;
			}
			if(Product["SemVer"] is JsonValue Ver){
				Ans.SemVer = Ver.GetValue<str>() ?? "";
			}
			// 舊清單可能還沒有序號（那時用版本號推 Android 的 versionCode）。
			// 讀不到就留 0，由 MkVerSeq 從 1 起算。
			if(Product["VerSeq"] is JsonValue Seq){
				Ans.VerSeq = Seq.GetValue<int>();
			}
		}catch(Exception Ex){
			Console.Error.WriteLine($"警告：讀不懂既有的 {Path}（{Ex.Message}），版本與序號視為未填。");
		}
		return Ans;
	}

	/// 發布序號：與語義版本一一對應，從 1 起，版本變了才加一。
	/// *與版本號的差別*：語義版本是給人看的名字，可能跳號、可能改寫法；
	/// 序號只保證單調遞增，供 Android 的 `versionCode` 這類「必須比上一版大」的場合使用。
	/// *版本沒變就不動*：同一版重跑命令要得到同一個序號，否則重跑一次建置就像發了一個新版本。
	static int MkVerSeq(OldManifest Old, str SemVer){
		// 第一次（舊清單沒有這個欄位）從 1 起。
		if(Old.VerSeq <= 0){
			return 1;
		}
		// 版本沒變就維持；變了就前進一號。
		return str.Equals(Old.SemVer, SemVer, StringComparison.Ordinal)
			? Old.VerSeq
			: Old.VerSeq + 1;
	}

	/// 組出清單 JSON。
	/// *結構*：根目錄只有 `GeneratedAt` 與 `Product` 兩段；產品只有一個，
	/// 所以不需要「名稱 → 版本物件」那層映射，也不該在版本物件裡塞它自己的名字。
	/// 值為空的欄位直接省略，`Dirty` 為假時也省略（與發版清單的習慣一致）。
	static str MkManifestJson(str SemVer, int VerSeq, GitFacts Info, str GeneratedAt){
		var Product = new JsonObject{
			["SemVer"] = SemVer,
			// 序號一定寫：它從 1 起，不會是「沒填」。
			["VerSeq"] = VerSeq,
		};
		if(Info.Url != ""){
			Product["GitUrl"] = Info.Url;
		}
		if(Info.Branch != ""){
			Product["Branch"] = Info.Branch;
		}
		if(Info.Commit != ""){
			Product["Commit"] = Info.Commit;
		}
		if(Info.CommittedAt != ""){
			Product["CommittedAt"] = Info.CommittedAt;
		}
		if(Info.Tag != ""){
			Product["Tag"] = Info.Tag;
		}
		if(Info.Dirty){
			Product["Dirty"] = true;
		}

		var Root = new JsonObject{
			["GeneratedAt"] = GeneratedAt,
			["Product"] = Product,
		};

		return Root.ToJsonString(new JsonSerializerOptions{
			WriteIndented = true,
			// *不要轉義非 ASCII 與 `+`*：時間戳裡的 `+08:00` 被寫成 `\u002B` 之後，
			// 人看檔案就得先翻譯一次。
			Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
		}) + "\n";
	}

	/// 時間統一帶時區，零時區寫 `Z`，其餘寫 `±HH:MM`（與發版清單的 `GeneratedAt` 同一種寫法）。
	static str MkIsoTime(DateTimeOffset Time){
		return Time.Offset == TimeSpan.Zero
			? Time.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture) + "Z"
			: Time.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);
	}

	/// 提交上的標籤；多個標籤指向同一提交時按名稱排序取第一個，讓輸出可重現。
	/// 沒有標籤回空字串，清單裡就不寫這個鍵。
	static str FindHeadTag(Repository Repo, Commit Tip){
		var Tag = Repo.Tags
			.Where(X => X.PeeledTarget?.Sha == Tip.Sha)
			.OrderBy(X => X.FriendlyName, StringComparer.Ordinal)
			.FirstOrDefault();
		return Tag?.FriendlyName ?? "";
	}

	/// 把 Android 專案檔裡的兩個版本屬性改成指定值。
	/// `ApplicationVersion` 吃發布序號（它的要求只是「比上一版大」），
	/// `ApplicationDisplayVersion` 吃語義版本（給人看）。
	/// *找不到那一行就報錯*：靜默略過會讓商店版本與清單悄悄分叉。
	static async Task<bool> SyncAndroidVersion(Pth Csproj, int VerSeq, str SemVer, CT Ct){
		var Text = File.ReadAllText(Csproj.ToString());
		var OldCode = Regex.Match(Text, "<ApplicationVersion>([^<]*)</ApplicationVersion>");
		var OldName = Regex.Match(Text, "<ApplicationDisplayVersion>([^<]*)</ApplicationDisplayVersion>");
		if(!OldCode.Success || !OldName.Success){
			throw new InvalidOperationException(
				$"{Csproj} 裡找不到 ApplicationVersion 或 ApplicationDisplayVersion，無法同步 Android 版本。");
		}
		if(str.Equals(OldCode.Groups[1].Value, VerSeq.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
			&& str.Equals(OldName.Groups[1].Value, SemVer, StringComparison.Ordinal)){
			return false;
		}

		Text = Regex.Replace(
			Text,
			"<ApplicationVersion>[^<]*</ApplicationVersion>",
			$"<ApplicationVersion>{VerSeq.ToString(CultureInfo.InvariantCulture)}</ApplicationVersion>");
		Text = Regex.Replace(
			Text,
			"<ApplicationDisplayVersion>[^<]*</ApplicationDisplayVersion>",
			$"<ApplicationDisplayVersion>{SemVer}</ApplicationDisplayVersion>");
		await Write(Csproj, Text, Ct);
		return true;
	}

	/// https://host/owner/repo(.git) 與 git@host:owner/repo(.git) 統一成前者，去掉結尾的 `.git`。
	static str NormalizeGitUrl(str Url){
		var S = Url.Trim();
		if(S.StartsWith("git@", StringComparison.Ordinal)){
			var Rest = S.Substring(4);
			var Idx = Rest.IndexOf(':');
			if(Idx > 0){
				S = "https://" + Rest.Substring(0, Idx) + "/" + Rest.Substring(Idx + 1);
			}
		}
		if(S.EndsWith(".git", StringComparison.OrdinalIgnoreCase)){
			S = S[..^4];
		}
		return S;
	}
}
