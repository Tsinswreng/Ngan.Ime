namespace Ngan.Ime.Biz.Infra.Log;

using Microsoft.Extensions.Logging;
using Ngan.Ime;

[Doc($$"""
不含 Web 的層共用的日誌器製造器（本地客戶端與服務端都可用）。

*為何不放 Core*：這裡的「主控台 ＋ 檔案」需要檔案系統，Core 保持完全平臺無關，
故 Core 只保留主控台版本（見 `MkrLogger`）；本類放在 Biz 層。
""")]
public static class MkrLoggerFile {

	[Doc("序列化「主控台＋檔案」工廠的首次建立，避免兩個入口同時初始化時造出兩份。")]
	static readonly Lock InitLock = new();

	[Doc("主控台＋檔案的工廠；null 表示還沒建立。")]
	static ILoggerFactory? ConsoleEtFileFactory;

	[Doc($$"""
	取一個「主控台 ＋ 檔案」雙寫的日誌器。日誌行同時進 stdout 與用戶資料目錄下的
	`logs/<分類名>.log`。
	#Prm[{{nameof(Category)}}][分類名；同時決定檔名（`<分類名>.log`）。]
	#Rtn[可直接當 {nameof(AppLog)}.Inst 內層實現的日誌器。]
	#Note[檔名由第一次呼叫決定：一個行程只有一個入口，故不會出現兩個檔名不一致的情況。]
	""")]
	public static ILogger ConsoleEtFile(str Category) {
		// 1: 只建一次（每個行程一個工廠），並用第一次的分類名當檔名。
		lock (InitLock) {
			ConsoleEtFileFactory ??= LoggerFactory.Create(B => {
				B.AddConsole();
				B.AddProvider(new FileLoggerProvider(Category + ".log"));
			});
		}
		// 2: 分類名由工廠再分派；檔案 provider 內部共用同一個 FileLogger。
		return ConsoleEtFileFactory.CreateLogger(Category);
	}
}
