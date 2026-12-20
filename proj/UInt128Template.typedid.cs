#if false //僅用于結合LSP編輯, 編輯完成後應複製到無.cs後綴的版本 並去掉 if false 與 endif
// StronglyTypedId 的模板檔：源生成器把 PLACEHOLDERID 換成 `[StronglyTypedId]` 標註的結構名。
// 兩條硬約束（踩過就知道）：
// - 本檔不能寫 using 語句，否則源生成產物會編譯失敗；故一律用全限定名。
// - 不能改寫成 record struct，只能是 struct。
//
// 這個模板的選擇：以 UInt128 為底（用 ULID 填充、天然有序）、對外字符串走 Low64Base
//（22 字元、URL 安全），數據庫裡以 bytea(16 位元組) 存儲（見 IIdU128.MkTypeMapFn）。
//
// 對外 JSON 形態：Id 自己不實作任何序列化接口。線上式是序列化層的一條規則——
// `proj/../../../Tsinswreng.CsEntity/proj/Tsinswreng.CsEntity/JsonConvtrU128Id.cs` 的 `JsonConvtrU128Id<T>`（約束 `IIdU128`）
// 按 `ToString()` / `U128Id.Low64BaseToUInt128` 寫讀裸 Low64Base 字串（不是 {"Value":…}）。
// 源碼生成器（proj/Ngan.Ime.Core.Scripts 的 GenAppJsonCtx）掃 `IIdU128` 的實作者，
// 逐個產 `new JsonConvtrU128Id<IdXxx>()` 掛進 AppJsonCtx 的轉換器清單。

partial struct PLACEHOLDERID
	: global::Ngan.Ime.Core.Infra.Entity.IAppIdU128
	, global::System.IEquatable<PLACEHOLDERID>
{
	/// 無參構造器即「新生成一個 Id」：用 ULID 填充 UInt128。
	public PLACEHOLDERID():this(0){
		Value = global::Tsinswreng.CsU128Id.U128Id.ByteArrToUInt128(
			global::System.Ulid.NewUlid().ToByteArray()
		);
	}

	/// Id 本體。它不會以 `{ "Value": … }` 的形式出現在 JSON：
	/// 整個 struct 由 JsonConvtrU128Id 寫成 Low64Base 字串（見檔頭說明）。
	public global::System.UInt128 Value { get; set; }

	public PLACEHOLDERID(global::System.UInt128 Value) => this.Value = Value;

	public static implicit operator global::System.UInt128(PLACEHOLDERID Id) => Id.Value;
	public static implicit operator PLACEHOLDERID(global::System.UInt128 Value) => new(Value);

	public override string ToString(){
		return global::Tsinswreng.CsU128Id.U128Id.ToLow64Base(Value);
	}

	public static bool operator ==(PLACEHOLDERID Left, PLACEHOLDERID Right){
		return Left.Value == Right.Value;
	}

	public static bool operator !=(PLACEHOLDERID Left, PLACEHOLDERID Right){
		return !(Left == Right);
	}

	public override bool Equals(object? Obj){
		return Obj is PLACEHOLDERID Other && Equals(Other);
	}

	public override int GetHashCode(){
		return Value.GetHashCode();
	}

	public bool Equals(PLACEHOLDERID Other){
		return Value.Equals(Other.Value);
	}
}
#endif
