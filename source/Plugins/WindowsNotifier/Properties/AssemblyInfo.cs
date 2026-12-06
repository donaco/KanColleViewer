using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

// 本プラグインは Windows 専用 (Windows 通知 API を使用)
[assembly: SupportedOSPlatform("windows")]

[assembly: AssemblyTitle("提督業も忙しい！ Windows 通知プラグイン")]
[assembly: AssemblyDescription("提督業も忙しい！ Windows 通知プラグイン")]
[assembly: AssemblyCompany("grabacr.net")]
[assembly: AssemblyProduct("KanColleViewer")]
[assembly: AssemblyCopyright("Copyright © 2013 Grabacr07")]

[assembly: ComVisible(false)]
[assembly: Guid("16253877-0DA9-4BB1-97A0-2115110DD8E8")]

[assembly: AssemblyVersion(Grabacr07.KanColleViewer.Plugins.PluginVersion.Value)]
[assembly: AssemblyFileVersion(Grabacr07.KanColleViewer.Plugins.PluginVersion.Value)]

namespace Grabacr07.KanColleViewer.Plugins
{
	internal static class PluginVersion
	{
		public const string Value = "2.5.0";
	}
}
