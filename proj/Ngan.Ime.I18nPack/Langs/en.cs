namespace Ngan.Ime.Core.I18nPack;

using Tsinswreng.CsCore;
using Tsinswreng.CsI18n;
using Ngan.Ime.Infra.I18n;
using I = Ngan.Ime.Infra.I18n.KeysI18n;

public partial class LangPacks{
[Doc($$"""
英文譯文。鍵與其他語言完全對應；缺一條 {{nameof(I18nSet.Verify)}} 會在構建期報出來。
""")]
public class En: ILangPack {
	public ILang Lang{get;set;} = new Lang(Code: "en");
	[Doc("本語言的全部譯文。")]
	public IList<MsgEntry> MsgEntrys {get;set;} = [
		new(I.Commit, "Commit"),
		new(I.Split, "Split"),
		new(I.Search, "Search"),
		new(I.Cancelled, "Cancelled"),
		new(I.Mirror, "Mirror"),
		new(I.HostNoCommit, "This host cannot commit text"),
		new(I.Finalizing, "Finalizing recognition result"),
		new(I.WaitingFinal, "Waiting for final recognition result"),
		new(I.Connecting, "Connecting to speech recognition service"),
		new(I.Recording, "Recording"),
		new(I.HanSimplified, "Simp"),
		new(I.NoMatchingLang, "No matching language"),
		new(I.MicPermission, "Microphone permission is required"),
		new(I.Clear, "Clear"),
		new(I.HanTraditional, "Trad"),
		new(I.NetworkRetry, "Network unreachable, please retry later"),
		new(I.Comment, "Note"),
		new(I.UnsupportedLang, "This language is not supported"),
		new(I.LangPlaceholder, "Language name or BCP 47 code"),
		new(I.ProtocolErr, "Speech service returned an invalid response"),
		new(I.AuthErr, "Speech service authentication failed, please check the key"),
		new(I.QuotaErr, "Speech service quota exceeded"),
		new(I.RecognitionFailed, "Speech recognition failed, please check microphone, network and configuration"),
		new(I.RecognitionStopped, "Speech recognition stopped"),
		new(I.CfgIncomplete, "Speech recognition configuration is incomplete, please fill in the key"),
		new(I.VoiceInputCancelled, "Voice input cancelled"),
		new(I.RecognitionDone, "Recognition finished, you can edit and commit"),
		new(I.Back, "Back"),
		new(I.MicUnavailable, "Microphone unavailable or in use"),
		new(I.ClickToStartVoice, "Tap to start voice input"),
	];
}

}
