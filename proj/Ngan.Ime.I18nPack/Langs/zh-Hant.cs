namespace Ngan.Ime.Core.I18nPack;

using Tsinswreng.CsCore;
using Tsinswreng.CsI18n;
using Ngan.Ime.Infra.I18n;
using I = Ngan.Ime.Infra.I18n.KeysI18n;

public partial class LangPacks{
[Doc($$"""
繁體中文譯文。鍵與其他語言完全對應；缺一條 {{nameof(I18nSet.Verify)}} 會在構建期報出來。
""")]
public class ZhHant: ILangPack {
	public ILang Lang{get;set;} = new Lang(Code: "zh-Hant");
	[Doc("本語言的全部譯文。")]
	public IList<MsgEntry> MsgEntrys {get;set;} = [
		new(I.Commit, "上屏"),
		new(I.Split, "分"),
		new(I.Search, "搜尋"),
		new(I.Cancelled, "操作已取消"),
		new(I.Mirror, "映"),
		new(I.HostNoCommit, "本宿主暫不支援上屏"),
		new(I.Finalizing, "正在整理最終識別結果"),
		new(I.WaitingFinal, "正在等待最終識別結果"),
		new(I.Connecting, "正在連接語音識別服務"),
		new(I.Recording, "正在錄音"),
		new(I.HanSimplified, "汉"),
		new(I.NoMatchingLang, "沒有匹配的語言"),
		new(I.MicPermission, "沒有麥克風權限，請在系統設定中授予"),
		new(I.Clear, "清空"),
		new(I.HanTraditional, "漢"),
		new(I.NetworkRetry, "網絡不通，請稍後重試"),
		new(I.Comment, "註"),
		new(I.UnsupportedLang, "該語言不受支援"),
		new(I.LangPlaceholder, "語言名稱或 BCP 47 代碼"),
		new(I.ProtocolErr, "語音服務回應異常，請稍後重試"),
		new(I.AuthErr, "語音服務鑒權失敗，請檢查金鑰"),
		new(I.QuotaErr, "語音服務額度不足"),
		new(I.RecognitionFailed, "語音識別失敗，請檢查麥克風、網絡和配置"),
		new(I.RecognitionStopped, "語音識別已停止"),
		new(I.CfgIncomplete, "語音識別配置不完整，請先在配置檔填入金鑰"),
		new(I.VoiceInputCancelled, "語音輸入已取消"),
		new(I.RecognitionDone, "識別完成，可修改後上屏"),
		new(I.Back, "返回"),
		new(I.MicUnavailable, "麥克風不可用或被其他程式佔用"),
		new(I.ClickToStartVoice, "點擊開始語音輸入"),
	];
}

}
