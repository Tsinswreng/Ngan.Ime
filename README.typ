= Ngan.Ime

IME Frontend for Rime with Avalonia.

本專案已按 `TswgCsTpl_App` 最新應用模板重構。舊 README 存於 `Spec/ProductReadme.typ`；
舊的 Windows／Android 配置檔存於 `Spec/LegacyConfig/`（僅供參考，程式不再讀取）。

== 目錄結構

所有專案都在 `proj/` 下，一個專案一個目錄，目錄名與專案名相同：

```text
proj/
  Directory.Build.props / Directory.Build.targets
  TswgLibs.props / TypeAlias.cs / manifest.json / UInt128Template.typedid
  ExternalRsrc.Android.targets / LangPack.targets
  Ngan.Ime.Core/               # 平台無關契約與基礎設施（按鍵、Ime、配置鍵、日誌門面、i18n）
  Ngan.Ime.Rime/               # librime 引擎適配層
  Ngan.Ime.Backend/            # 語音辨識後端（火山引擎）
  Ngan.Ime.Biz/                # 檔案日誌 sink 等不含 UI 的實作
  Ngan.Ime.Biz.LocalClient/    # AppCfg／AppPathsDirBase／DirLangPackSrc 等本地客戶端設施
  Ngan.Ime.I18nPack/           # 譯文（Core 的鍵 → zh-Hant／en）
  Ngan.Ime.LangPack/           # 構建期語言包導出工具
  Ngan.Ime.Tsf.Windows/        # TSF 原生組件（NativeAOT，手寫 COM，不含 CLR）
  Ngan.Ime.Tsf.Registration/   # TSF 註冊工具
  Ngan.Ime.Doc/                # [Doc] 文檔專案
  Ngan.Ime.Scripts/            # 開發期命令
  Avalonia/
    Directory.Build.props / Directory.Build.targets / TypeAlias.cs / GlobalUsing.cs
    Ngan.Ime.UI/               # 共用界面
    Ngan.Ime.Windows/          # Windows 正式宿主（net11.0-windows，NativeAOT）
    Ngan.Ime.Android/          # Android 輸入法宿主
    Ngan.Ime.Desktop/          # 跨平臺桌面預覽宿主
    Ngan.Ime.Browser/          # 瀏覽器宿主
    Ngan.Ime.iOS/              # iOS 宿主
  Test/Ngan.Ime.Test/          # 單元測試
  _shared/                     # 跨專案共用的 Tsf 協議／策略檔與 GlobalUsing
```

== 配置與資料

程式資源（語言包、`ExternalRsrc`）放 `IAppPaths.GetBaseDir()`；
配置、日誌等用户資料放 `IAppPaths.GetDataDir()`，默認是其下的 `Data/`。

配置是兩份 jsonr 疊起來的：只讀在前（`--cfg <路徑>`，沒給時用 `Data/App.json`），
可寫在後（位置由配置鍵 `RwCfgPath` 決定，默認 `Data/App.Rw.json`）。
`--cfg` 顯式指定的檔案不存在時啟動直接失敗；沒指定且預設檔不存在時是空源，取值走鍵上的默認值。
`Ngan.Ime.Windows` 的私有配置來源是倉庫根的 `.Private/Ngan.Ime.Windows.Rw.jsonc`，
`PubWin`／`DeployWinVm` 會把它放進產品目錄的 `Data/App.json`。

== 建置與腳本

```sh
dotnet build proj/Avalonia/Ngan.Ime.Windows/Ngan.Ime.Windows.csproj
dotnet run --project proj/Test/Ngan.Ime.Test/Ngan.Ime.Test.csproj
dotnet run --project proj/Ngan.Ime.Scripts -- RunWin
dotnet run --project proj/Ngan.Ime.Scripts -- PubWin
dotnet run --project proj/Ngan.Ime.Scripts -- DeployWinVm
dotnet run --project proj/Ngan.Ime.Scripts -- GenAppJsonCtx
dotnet run --project proj/Ngan.Ime.Scripts -- StampBuildInfo
dotnet run --project proj/Ngan.Ime.Scripts -- Pack win
dotnet run --project proj/Ngan.Ime.Scripts -- Upload --dry-run
```

Android／iOS 需要對應 workload；本機未安裝時會報 NETSDK1147。

== Android 備註

- 公開的 `ExternalRsrc/rime/librime.bin` 在 APK 打包時進入 assets，
  啟動時由 `ExternalRsrcDeployer` 放回 `GetBaseDir()`。
- 配置放 `GetDataDir()` 下的 `Data/App.json`；不再從 APK assets 複製配置。

== i18n

`Ngan.Ime.I18nPack` 是譯文，`Ngan.Ime.LangPack` 在構建期匯出 JSON 到輸出目錄的 `Languages/`。
目前 UI 的 `Todo.I18n` 仍是直通（與模板一致：i18n 門面已備好，界面文案遷移尚未全量）。
