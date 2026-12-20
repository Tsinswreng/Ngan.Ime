namespace Ngan.Ime.Core.LangPack;

using Tsinswreng.CsCore;
using Tsinswreng.CsI18n;
using Ngan.Ime.Core.I18nPack;

[Doc($$"""
導出工具：把 C\# 裏的譯文導出成「每種語言一個 JSON」。

*為何要有這一步*：譯文寫在 C\# 裡，鍵與譯文一起受編譯檢查，寫起來也方便（多行不必轉義）；
但主程式不該把用不到的語言也編進組件、也不該在啟動時建好所有語言。
故：
+ 譯文留在 {{nameof(LangPacks)}} 那個專案（只有本工具引用它，主程式不引用）；
+ 本工具導出 `Languages/<語言>.json`；
+ 主程式執行時只讀當前語言的 JSON（見 `AppI18n`）。

*順便當翻譯檢查*：導出前先跑 {{nameof(I18nSet.Verify)}}，漏翻、翻成空白都會在第一步被擋住，
而不是等到用戶看見鍵名。自檢不收鍵清單，必檢鍵就是各語言已提供鍵的聯集。
""")]
public static class Program {
	[Doc($$"""
	#Sum[導出全部語言包。]
	#Descr[
	用法：`dotnet run --project proj/Ngan.Ime.Core.LangPack -- <輸出目錄>`
	輸出目錄必須明寫，不從當前工作目錄猜。
	先前那版默認寫到相對路徑 `Languages`，於是在工具目錄裏直接跑就多出一份產物，
	和真正的輸出目錄各存一份、互不相干。這種「跟著 cwd 跑」的默認值一律不要。
	#Prm[
		[輸出目錄；省略時印用法並失敗。]
	]
	#Rtn[0 表示成功；1 表示翻譯有問題或寫檔失敗（呼叫方看退出碼）。]
	]
	""")]
	public static i32 Main(str[] Args) {
		if (Args is not { Length: > 0 } || str.IsNullOrWhiteSpace(Args[0])) {
			Console.Error.WriteLine("Usage: dotnet run --project proj/Ngan.Ime.Core.LangPack -- <outputDir>");
			return 1;
		}
		var OutDir = Args[0];
		try {
			return Mk(OutDir);
		}
		catch (Exception e) {
			Console.Error.WriteLine("Language pack export failed: " + e.Message);
			Console.Error.WriteLine(e);
			return 1;
		}
	}

	[Doc($$"""
	導出的主體：自檢 → 逐語言寫檔。
	#Prm[{{nameof(OutDir)}}][輸出目錄。]
	#Rtn[進程退出碼。]
	""")]
	static i32 Mk(str OutDir) {
		// 1: 語言清單由反射得到，沒有任何人手註冊的清單要維護。
		var Packs = new LangPacks();

		// 2: 先把全部語言裝進集合（此時才需要譯文，主程式不會做這件事）。
		var Set = Packs.MkSet();

		// 3: 覆蓋率自檢。不收鍵清單，一次全部列出。
		var Problems = Set.Verify();
		if (Problems.Count > 0) {
			Console.Error.WriteLine($"Found {Problems.Count} translation problem(s):");
			foreach (var Problem in Problems) {
				Console.Error.WriteLine("  " + Problem);
			}
			return 1;
		}

		// 4: 每種語言一個檔案；鍵→模板平鋪寫出。
		foreach (var Pack in Packs.All) {
			var Code = Pack.Lang.Code;
			var Path = System.IO.Path.Combine(OutDir, Code + ".json");
			I18nJson.SaveFile(Path, Set.Dicts[Code].Map);
			Console.WriteLine($"Wrote {Path} ({Set.Dicts[Code].Map.Count} entries)");
		}
		return 0;
	}
}
