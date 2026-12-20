namespace Ngan.Ime.Infra.I18n;

using Tsinswreng.CsCore;
using Tsinswreng.CsI18n;

public static partial class AppI18n {

	public static partial void Setup(ILangPackSrc Src, str? Want = null) {
		// step 1: 先問來源有哪些語言。沒有語言就沒有任何文案可顯示，這是部署錯，不是可恢復狀態。
		var LangObjs = Src.ListLangs();
		if (LangObjs.Count == 0) {
			throw new InvalidOperationException(
				"The language pack source provides no language. The application has no text to show."
			);
		}
		var Codes = LangObjs.Select(x => x.Code).ToList();

		// step 2: 定默認語言。想要哪一種由宿主傳進來：Core 不認識客戶端配置，
		//         這條依賴不能倒著走。沒傳或傳了不存在的語言就退回第一種並留痕，
		//         不讓一個錯字把應用卡在啟動階段。
		var Dflt = Want;
		if (str.IsNullOrWhiteSpace(Want) || !Codes.Contains(Want)) {
			Dflt = Codes[0];
			AppLog.Warn($"Language '{Want}' is not provided by the language pack source; falling back to '{Dflt}'.");
		}

		// step 3: 用來源重建集合。重複呼叫會丟掉已載入的字典與當前語言選擇，故宿主只呼叫一次。
		var NewSet = new I18nSet { DfltLang = Dflt };
		NewSet.LangLoader = Code => {
			// null 代表來源沒有這個語言。庫的載入器不允許回 null，
			// 故在此換成明確的失敗，而不是讓 null 流進字典變成 NullReferenceException。
			var Map = Src.TryLoad(Code);
			if (Map is null) {
				throw new InvalidOperationException($"Language pack is not available: {Code}");
			}
			return Map;
		};

		// step 4: 先把默認語言載入。界面第一次取文案時就該拿得出來，不該等到某次切換。
		NewSet.Use(Dflt);

		// step 5: 全部成功之後才對外生效。中途失敗時舊的 Set 與 Langs 原封不動。
		Set = NewSet;
		Langs = Codes;
		DfltLang = Dflt;
	}

	public static partial II18n Use(str Lang) {
		return Set.Use(Lang);
	}
}
