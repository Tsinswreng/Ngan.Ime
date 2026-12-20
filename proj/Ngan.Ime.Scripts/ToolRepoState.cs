using LibGit2Sharp;
using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

namespace Ngan.Ime.Scripts;

/// 產品倉在「發版」這件事上的狀態：分支、提交、是否已推送、工作區是否乾淨。
///
/// *為什麼要集中*：`StampBuildInfo` 要它填清單的 `Dirty`，`Pack` 要它決定源碼包的閘門
/// 要不要跳過。兩處各寫一份「怎樣算髒、怎樣算已推送」，遲早不一致，而這個判斷錯了
/// 只會在發版最後一步才炸（TswgLib 的閘門擋下）。所以只留一份。
internal sealed class RepoState{
	public str Branch = "";
	public str Commit = "";
	/// HEAD 是否已在 `origin/<分支>` 上。
	public bool Pushed;
	/// 工作區是否有未提交改動（已排除指定的檔案與子模組）。
	public bool Dirty;
}

internal static class ToolRepoState{

	/// 讀一次倉庫狀態。
	/// <param name="RootDir">產品目錄；往上找倉庫根。</param>
	/// <param name="Ignore">不算改動的檔案（通常是版本清單）。</param>
	public static RepoState Inspect(Pth RootDir, Pth Ignore){
		var RepoPath = Repository.Discover((str)RootDir);
		if(str.IsNullOrWhiteSpace(RepoPath)){
			throw new InvalidOperationException($"{RootDir} 不在任何 git 倉庫裡，問不到提交與分支。");
		}

		var Ans = new RepoState();
		using var Repo = new Repository(RepoPath);
		var Tip = Repo.Head.Tip
			?? throw new InvalidOperationException("這個倉庫還沒有任何提交。");

		Ans.Commit = Tip.Sha;
		// 分離頭部沒有分支名，記成 `HEAD`，顯示端會翻成「分離頭部」。
		Ans.Branch = Repo.Info.IsHeadDetached ? "HEAD" : Repo.Head.FriendlyName;
		Ans.Pushed = IsPushed(Repo, Ans.Branch, Tip);
		Ans.Dirty = HasChangesOutside(Repo, Ignore);
		return Ans;
	}

	/// HEAD 是否已經在 `origin/<分支>` 上（含「HEAD 就是遠端分支」與「HEAD 是它的祖先」）。
	/// 用合併基底判斷，不依賴本地有沒有設定 upstream。
	static bool IsPushed(Repository Repo, str Branch, Commit Tip){
		if(str.IsNullOrWhiteSpace(Branch) || str.Equals(Branch, "HEAD", StringComparison.Ordinal)){
			return false;
		}
		var Remote = Repo.Branches["origin/" + Branch];
		if(Remote?.Tip is null){
			return false;
		}
		var MergeBase = Repo.ObjectDatabase.FindMergeBase(Tip, Remote.Tip);
		return MergeBase != null && str.Equals(MergeBase.Sha, Tip.Sha, StringComparison.Ordinal);
	}

	/// 工作區除了指定檔案以外，還有沒有未提交的改動。
	/// *排除指定檔案*：版本清單每次跑命令都會變，不該讓「有沒有髒」永遠成立。
	/// *排除子模組*：子倉的內容在父倉庫眼裡只是 gitlink，它的提交另有來源記錄；
	/// 把 `TswgLib/`、`.Tsinswreng/Skills/` 底下的改動算進來的話，這個值永遠是 true。
	static bool HasChangesOutside(Repository Repo, Pth Ignore){
		var WorkDir = Repo.Info.WorkingDirectory;
		if(str.IsNullOrWhiteSpace(WorkDir)){
			return false;
		}
		var IgnoreRel = Path.GetRelativePath(WorkDir, Ignore.ToString()).Replace('\\', '/');
		// 索引裡標成 160000 的就是子模組；連它底下的一切都不算本倉庫的改動。
		var GitLinks = Repo.Index
			.Where(One => One.Mode == Mode.GitLink)
			.Select(One => One.Path.Replace('\\', '/'))
			.ToArray();

		var Status = Repo.RetrieveStatus(new StatusOptions{
			IncludeUntracked = true,
			RecurseUntrackedDirs = true,
		});
		foreach(var One in Status){
			if(One.State == FileStatus.Unaltered){
				continue;
			}
			if((One.State & FileStatus.Ignored) != 0){
				continue;
			}
			var Relative = One.FilePath.Replace('\\', '/');
			if(str.Equals(Relative, IgnoreRel, StringComparison.OrdinalIgnoreCase)){
				continue;
			}
			if(IsUnderGitLink(Relative, GitLinks)){
				continue;
			}
			return true;
		}
		return false;
	}

	/// 這個路徑是否就是某個子模組，或落在它底下。
	static bool IsUnderGitLink(str Relative, str[] GitLinks){
		foreach(var One in GitLinks){
			if(str.Equals(Relative, One, StringComparison.Ordinal)){
				return true;
			}
			if(Relative.StartsWith(One + "/", StringComparison.Ordinal)){
				return true;
			}
		}
		return false;
	}
}
