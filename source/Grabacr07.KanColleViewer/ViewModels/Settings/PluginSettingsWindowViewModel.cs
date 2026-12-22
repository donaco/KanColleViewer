using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Grabacr07.KanColleViewer.Composition;
using Grabacr07.KanColleViewer.Controls.Globalization;
using Kcv.Mvvm;

namespace Grabacr07.KanColleViewer.ViewModels.Settings
{
	public class PluginSettingsWindowViewModel : WindowViewModel
	{
		private readonly ISettings settings;
		private readonly Func<string> getTitle;

		public object Content => this.settings.View;

		public PluginSettingsWindowViewModel(ISettings settings, Func<string> getTitle)
		{
			this.settings = settings;
			this.getTitle = getTitle;
			this.UpdateTitle();
			PropertyChangedEventManager.AddHandler(ResourceService.Current, this.OnCultureChanged, "Item[]");
		}

		private void OnCultureChanged(object? sender, PropertyChangedEventArgs e)
		{
			this.UpdateTitle();
		}

		private void UpdateTitle()
		{
			this.Title = string.Format(ResourceService.Current["PluginSettings_TitleFormat"], this.getTitle());
		}
	}
}
