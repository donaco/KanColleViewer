using System;
using System.ComponentModel.Composition;
using Grabacr07.KanColleViewer.Composition;
using Grabacr07.KanColleViewer.Plugins.Globalization;

namespace Grabacr07.KanColleViewer.Plugins
{
	[Export(typeof(IPlugin))]
	[Export(typeof(ILocalizedPluginInfo))]
	[ExportMetadata("Guid", "6EDE38C8-412D-4A73-8FE3-A9D20EB9F0D2")]
	[ExportMetadata("Title", "WindowsNotifier")]
	[ExportMetadata("Description", "Windows OS の機能 (トースト通知・バルーン通知) を使用して通知します。")]
	[ExportMetadata("Version", PluginVersion.Value)]
	[ExportMetadata("Author", "@Grabacr07")]
	public class WindowsNotifier : IPlugin, ILocalizedPluginInfo
	{
		string ILocalizedPluginInfo.Title => "WindowsNotifier";

		string ILocalizedPluginInfo.Description => ResourceService.Current["WindowsNotifier_Description"];

		public void Initialize() { }
	}
}
