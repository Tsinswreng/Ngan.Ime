namespace Ngan.Ime.Infra.I18n;

using Tsinswreng.CsCore;
using Tsinswreng.CsI18n;
using K = Tsinswreng.CsI18n.I18nKey;

[Doc("""
界面文案鍵：平鋪一層。鍵名與 zh-Hant 原文對應；`__` 表示位置參數佔位（本檔目前無）。
""")]
public static class KeysI18n {
	[Doc("造一個鍵；目前全部是單段，父節點傳 null。")]
	static K Mk1(str Name) {
		return K.Mk(null, [Name]);
	}

	[Doc("上屏")]
	public static K Commit = Mk1(nameof(Commit));

	[Doc("分")]
	public static K Split = Mk1(nameof(Split));

	[Doc("搜尋")]
	public static K Search = Mk1(nameof(Search));

	[Doc("操作已取消")]
	public static K Cancelled = Mk1(nameof(Cancelled));

	[Doc("映")]
	public static K Mirror = Mk1(nameof(Mirror));

	[Doc("本宿主暫不支援上屏")]
	public static K HostNoCommit = Mk1(nameof(HostNoCommit));

	[Doc("正在整理最終識別結果")]
	public static K Finalizing = Mk1(nameof(Finalizing));

	[Doc("正在等待最終識別結果")]
	public static K WaitingFinal = Mk1(nameof(WaitingFinal));

	[Doc("正在連接語音識別服務")]
	public static K Connecting = Mk1(nameof(Connecting));

	[Doc("正在錄音")]
	public static K Recording = Mk1(nameof(Recording));

	[Doc("汉")]
	public static K HanSimplified = Mk1(nameof(HanSimplified));

	[Doc("沒有匹配的語言")]
	public static K NoMatchingLang = Mk1(nameof(NoMatchingLang));

	[Doc("沒有麥克風權限，請在系統設定中授予")]
	public static K MicPermission = Mk1(nameof(MicPermission));

	[Doc("清空")]
	public static K Clear = Mk1(nameof(Clear));

	[Doc("漢")]
	public static K HanTraditional = Mk1(nameof(HanTraditional));

	[Doc("網絡不通，請稍後重試")]
	public static K NetworkRetry = Mk1(nameof(NetworkRetry));

	[Doc("註")]
	public static K Comment = Mk1(nameof(Comment));

	[Doc("該語言不受支援")]
	public static K UnsupportedLang = Mk1(nameof(UnsupportedLang));

	[Doc("語言名稱或 BCP 47 代碼")]
	public static K LangPlaceholder = Mk1(nameof(LangPlaceholder));

	[Doc("語音服務回應異常，請稍後重試")]
	public static K ProtocolErr = Mk1(nameof(ProtocolErr));

	[Doc("語音服務鑒權失敗，請檢查金鑰")]
	public static K AuthErr = Mk1(nameof(AuthErr));

	[Doc("語音服務額度不足")]
	public static K QuotaErr = Mk1(nameof(QuotaErr));

	[Doc("語音識別失敗，請檢查麥克風、網絡和配置")]
	public static K RecognitionFailed = Mk1(nameof(RecognitionFailed));

	[Doc("語音識別已停止")]
	public static K RecognitionStopped = Mk1(nameof(RecognitionStopped));

	[Doc("語音識別配置不完整，請先在配置檔填入金鑰")]
	public static K CfgIncomplete = Mk1(nameof(CfgIncomplete));

	[Doc("語音輸入已取消")]
	public static K VoiceInputCancelled = Mk1(nameof(VoiceInputCancelled));

	[Doc("識別完成，可修改後上屏")]
	public static K RecognitionDone = Mk1(nameof(RecognitionDone));

	[Doc("返回")]
	public static K Back = Mk1(nameof(Back));

	[Doc("麥克風不可用或被其他程式佔用")]
	public static K MicUnavailable = Mk1(nameof(MicUnavailable));

	[Doc("點擊開始語音輸入")]
	public static K ClickToStartVoice = Mk1(nameof(ClickToStartVoice));
}
