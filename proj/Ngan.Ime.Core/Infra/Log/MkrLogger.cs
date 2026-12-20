namespace Ngan.Ime.Infra.Log;

using Microsoft.Extensions.Logging;

[Doc($$"""
內層日誌器的製造器：把「這一端要寫到哪裡」集中在一處。

*為何要有這個類*：`LoggerFactory.Create` 每次呼叫都會造一整套 provider，
各入口各寫一遍就是各漏一個；集中之後要加 sink（檔案、結構化、遠端）也只改這裡。

*只保留主控台口味*：{{nameof(Console)}} 不含任何檔案 IO，故 Browser／WASM 也能用。
桌面「主控台 ＋ 檔案」需要檔案系統，位於 Biz 層的 `MkrLoggerFile.ConsoleEtFile`；
Android 走 logcat（見 `AndroidLogger`）。
""")]
public static class MkrLogger {
	[Doc("進程內共用的主控台工廠；進程結束即隨之回收，故不提供 Dispose。")]
	static readonly Lazy<ILoggerFactory> ConsoleFactory = new(MkConsoleFactory);

	[Doc("建立主控台工廠：Linux 寫 stdout，Browser 寫開發者工具的 Console（WASM 下 stdout 被導向那裡）。")]
	static ILoggerFactory MkConsoleFactory() {
		return LoggerFactory.Create(B => B.AddConsole());
	}

	[Doc($$"""
	取一個只寫主控台的日誌器。
	#Prm[{{nameof(Category)}}][分類名。宿主通常傳應用名稱，故同一應用的日誌行有共同前綴。]
	#Rtn[可直接當 AppLog.Inst 內層實現的日誌器。]
	""")]
	public static ILogger Console(str Category) {
		return ConsoleFactory.Value.CreateLogger(Category);
	}


}
