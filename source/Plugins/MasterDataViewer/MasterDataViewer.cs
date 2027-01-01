using System.ComponentModel.Composition;
using Grabacr07.KanColleViewer.Composition;
using Grabacr07.KanColleViewer.Plugins.Globalization;
using Grabacr07.KanColleViewer.Plugins.ViewModels;
using Grabacr07.KanColleViewer.Plugins.Views;

namespace Grabacr07.KanColleViewer.Plugins
{
	[Export(typeof(IPlugin))]
	[Export(typeof(ITool))]
	[Export(typeof(ILocalizedPluginInfo))]
	[ExportMetadata("Guid", "45BF5FE6-7D81-4978-8B8A-84FD80BBEC10")]
	[ExportMetadata("Title", "MasterData")]
	[ExportMetadata("Description", "start2 で取得される、艦これのマスター データを閲覧するためのビュー機能を提供します。")]
	[ExportMetadata("Version", PluginVersion.Value)]
	[ExportMetadata("Author", "@Grabacr07")]
	public class MasterDataViewer : IPlugin, ITool, ILocalizedPluginInfo
	{
		private readonly PortalViewModel portalViewModel = new PortalViewModel();

		string ILocalizedPluginInfo.Title => "MasterData";

		string ILocalizedPluginInfo.Description => ResourceService.Current["MasterData_Description"];

		public void Initialize()
		{
		}

		string ITool.Name => "MasterView";

		object ITool.View => new Portal { DataContext = this.portalViewModel };

	}
}
