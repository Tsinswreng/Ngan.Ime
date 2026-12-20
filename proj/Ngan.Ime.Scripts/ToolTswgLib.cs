namespace Ngan.Ime.Scripts;

using System.Text.RegularExpressions;
using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// 定位 TswgLib 的目錄與管理腳本。
///
/// *為何不從倉庫根找*：本產品的 `TswgLib/` 不在自己倉庫裡，而在工作區根，
/// 位置由 `proj/TswgLibs.props` 的 `TswgLibsDir` 決定。那是建置用的同一份設定，
/// 發版腳本照著讀，兩邊就不會各寫一份路徑。
internal static class ToolTswgLib{

	/// 本地庫路徑屬性的定義檔；相對於產品倉根。
	const str PropsRelPath = "proj/TswgLibs.props";

	/// 管理腳本檔名；它位於 `TswgLibsDir` 底下。
	const str ScriptName = "TswgLib.cs";

	/// 由 `proj/TswgLibs.props` 解出 TswgLib 的絕對路徑。
	public static Pth Dir(Pth RootDir){
		var Props = RootDir/PropsRelPath;
		if(!IsFile(Props)){
			throw new FileNotFoundException($"找不到本地庫路徑屬性檔：{Props}", Props.ToString());
		}
		var Text = File.ReadAllText(Props.ToString());
		var Raw = ReadXmlValue(Text, "TswgLibsDir")
			?? throw new InvalidOperationException($"屬性檔裡沒有 TswgLibsDir：{Props}");

		// 屬性值通常是 `$([MSBuild]::NormalizeDirectory('$(MSBuildThisFileDirectory)../../../TswgLib'))`：
		// 先把 `$(MSBuildThisFileDirectory)` 換成屬性檔所在目錄，再取出引號裡的那一段。
		Raw = Raw.Replace("$(MSBuildThisFileDirectory)", DirName(Props).ToString()+"/");
		var Wrapped = Regex.Match(Raw, @"NormalizeDirectory\('([^']+)'\)");
		if(Wrapped.Success){
			Raw = Wrapped.Groups[1].Value;
		}
		return FullPath((Pth)Raw);
	}

	/// TswgLib 管理腳本（`TswgLib.cs`）的絕對路徑。
	public static Pth Script(Pth RootDir){
		return Dir(RootDir)/ScriptName;
	}

	/// 讀 XML 屬性檔裡的單一屬性值；找不到回傳空串。
	static str ReadXmlValue(str Text, str Key){
		var M = Regex.Match(Text, "<"+Key+">([^<]+)</"+Key+">");
		return M.Success ? M.Groups[1].Value.Trim() : "";
	}
}
