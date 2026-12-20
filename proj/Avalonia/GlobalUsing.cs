// 前端全域 using。與 Core 的 _shared/GlobalUsing.cs 同調，
// 另加前端才會用到的 Biz 命名空間與 Avalonia 別名（批註式 UI 只出現在 UI 本專案，
// 故 Avalonia 控件別名留在 Ngan.Ime.UI/GlobalUsing.cs）。

global using Tsinswreng.CsCore;
global using Tsinswreng.CsCfg;
global using Tsinswreng.CsErr;
global using Tsinswreng.CsKeyNode;

global using Ngan.Ime;
global using Ngan.Ime.Infra;
global using Ngan.Ime.Infra.Cfg;
global using Ngan.Ime.Infra.Json;
global using Ngan.Ime.Infra.Log;

global using Ngan.Ime.Biz.Infra.Log;
global using Ngan.Ime.Biz.LocalClient.Infra;
global using Ngan.Ime.Biz.LocalClient.Infra.Cfg;
