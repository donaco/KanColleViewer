using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;

[assembly: AssemblyTitle("提督業も忙しい！ タスク バー インジケーター プラグイン")]
[assembly: AssemblyDescription("提督業も忙しい！ タスク バー インジケーター プラグイン")]
[assembly: AssemblyCompany("grabacr.net")]
[assembly: AssemblyProduct("KanColleViewer")]
[assembly: AssemblyCopyright("Copyright © 2016 Grabacr07")]
[assembly: SupportedOSPlatform("windows")]

[assembly: ComVisible(false)]
[assembly: Guid("F6C12535-C1AA-49B1-B924-4098D838CBE6")]

[assembly: ThemeInfo(
	ResourceDictionaryLocation.None,
	ResourceDictionaryLocation.SourceAssembly)]

[assembly: AssemblyVersion(Grabacr07.KanColleViewer.Plugins.PluginVersion.Value)]
[assembly: AssemblyFileVersion(Grabacr07.KanColleViewer.Plugins.PluginVersion.Value)]

namespace Grabacr07.KanColleViewer.Plugins
{
	internal static class PluginVersion
	{
		public const string Value = "2.5.2";
	}
}
