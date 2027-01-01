using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Grabacr07.KanColleViewer.Composition;
using Grabacr07.KanColleViewer.Models;
using Grabacr07.KanColleViewer.Views.Settings;
using Kcv.Controls;

using Grabacr07.KanColleViewer.Infrastructure.Mvvm;
namespace Grabacr07.KanColleViewer.ViewModels.Composition
{
	public class PluginViewModel : ViewModelBase
	{
		private static readonly Guid CounterPluginId = new Guid("65BE3E80-8EC1-41BD-85E0-78AEFD45A757");
		private static readonly Guid WindowsNotifierPluginId = new Guid("6EDE38C8-412D-4A73-8FE3-A9D20EB9F0D2");
		private static readonly Guid ExpeditionProgressPluginId = new Guid("C8BF00A6-9FD4-4CC4-8FC5-ECCC5675CDEB");
		private static readonly Guid HpProgressPluginId = new Guid("DA0E7091-F4A6-4467-9812-3C3E0DF946EA");
		private static readonly Guid MasterDataViewerPluginId = new Guid("45BF5FE6-7D81-4978-8B8A-84FD80BBEC10");
		private static readonly Guid EventMapHpViewerPluginId = new Guid("101436F4-9308-4892-A88A-19EFBDF2ED5F");
		private static readonly Guid MaterialChartPluginId = new Guid("56B66906-608A-4BCC-9FE2-6B3B0093F377");
		private readonly INotifier? notifier;
		private readonly ILocalizedPluginInfo? localizedInfo;
		// ILocalizedPluginInfo に未対応のプラグインは、本体の翻訳を使う
		private readonly string? titleResourceKey;
		private readonly string? descriptionResourceKey;

		protected Plugin Plugin { get; }

		#region metadata

		public string Title => this.localizedInfo?.Title
			?? (this.titleResourceKey != null
				? Controls.Globalization.ResourceService.Current[this.titleResourceKey]
				: this.Plugin.Metadata.Title);

		public string Description => this.localizedInfo?.Description
			?? (this.descriptionResourceKey != null
				? Controls.Globalization.ResourceService.Current[this.descriptionResourceKey]
				: this.Plugin.Metadata.Description);

		public string Author => this.Plugin.Metadata.Author;

		public string Version => this.Plugin.Metadata.Version;

		#endregion

		#region ErrorMessage 変更通知プロパティ

		public string ErrorMessage
		{
			get { return field ?? string.Empty; }
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		public IEnumerable<RichText> Functions
		{
			get
			{
				var settings = this.Plugin.OfType<ISettings>().FirstOrDefault();
				if (settings != null) yield return new SettingsText { Function = settings, GetTitle = () => this.Title, };

				if (this.notifier != null) yield return new NotifierText { Function = this.notifier, TestMethod = this.TestNotifier, };

				var requestNotify = this.Plugin.OfType<IRequestNotify>().FirstOrDefault();
				if (requestNotify != null) yield return new RequestNotifyText { Function = requestNotify, };

				var tool = this.Plugin.OfType<ITool>().FirstOrDefault();
				if (tool != null) yield return new ToolText { Function = tool, };

				var taskbarProgress = this.Plugin.OfType<ITaskbarProgress>().FirstOrDefault();
				if (taskbarProgress != null) yield return new TaskbarProgressText { Function = taskbarProgress, };
			}
		}

		public PluginViewModel(Plugin plugin)
		{
			this.Plugin = plugin;
			this.localizedInfo = plugin.OfType<ILocalizedPluginInfo>().FirstOrDefault();
			this.titleResourceKey = plugin.Id == ExpeditionProgressPluginId ? "TaskbarProgress_ExpeditionTitle" : null;
			this.descriptionResourceKey = plugin.Id == CounterPluginId ? "Counter_Description"
				: plugin.Id == WindowsNotifierPluginId ? "WindowsNotifier_Description"
				: plugin.Id == ExpeditionProgressPluginId ? "TaskbarProgress_ExpeditionDescription"
				: plugin.Id == HpProgressPluginId ? "TaskbarProgress_HpDescription"
				: plugin.Id == MasterDataViewerPluginId ? "MasterData_Description"
				: plugin.Id == EventMapHpViewerPluginId ? "EventMap_Description"
				: plugin.Id == MaterialChartPluginId ? "MaterialChart_Description"
				: null;

			if (this.localizedInfo != null || this.titleResourceKey != null || this.descriptionResourceKey != null)
			{
				PropertyChangedEventManager.AddHandler(Controls.Globalization.ResourceService.Current, this.OnCultureChanged, "Item[]");
			}

			var notifiers = plugin.OfType<INotifier>().ToArray();
			if (notifiers.Length >= 1) this.notifier = new AggregateNotifier(notifiers);
		}

		private void OnCultureChanged(object? sender, PropertyChangedEventArgs e)
		{
			this.RaisePropertyChanged(nameof(this.Title));
			this.RaisePropertyChanged(nameof(this.Description));
		}

		public void TestNotifier()
		{
			this.notifier?.Notify(NotifyService.Current.CreateTest(failed: ex => this.ErrorMessage = ex.Message));
		}
	}
}
