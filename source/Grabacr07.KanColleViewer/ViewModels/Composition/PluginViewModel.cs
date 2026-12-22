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
		private readonly INotifier? notifier;
		private readonly string? descriptionResourceKey;

		protected Plugin Plugin { get; }

		#region metadata

		public string Title => this.Plugin.Metadata.Title;

		public string Description => this.descriptionResourceKey != null
			? Controls.Globalization.ResourceService.Current[this.descriptionResourceKey]
			: this.Plugin.Metadata.Description;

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
				if (settings != null) yield return new SettingsText { Function = settings, Title = this.Plugin.Metadata.Title, };

				if (this.notifier != null) yield return new NotifierText { Function = this.notifier, TestMethod = this.TestNotifier, };

				var requestNotify = this.Plugin.OfType<IRequestNotify>().FirstOrDefault();
				if (requestNotify != null) yield return new RequestNotifyText { Function = requestNotify, };

				var tool = this.Plugin.OfType<ITool>().FirstOrDefault();
				if (tool != null) yield return new ToolText { Function = tool, };

				var taskbarProgress = this.Plugin.OfType<ITaskbarProgress>().FirstOrDefault();
				if (taskbarProgress != null) yield return new TaskbarProgressText { Function = taskbarProgress, };
			}
		}

		/// <summary>
		/// プラグインの設定画面を取得します。
		/// </summary>
		public object? SettingsView
		{
			get { return this.Plugin.OfType<ISettings>().Select(x => x.View).FirstOrDefault(); }
		}


		public PluginViewModel(Plugin plugin)
		{
			this.Plugin = plugin;
			this.descriptionResourceKey = plugin.Id == CounterPluginId ? "Counter_Description"
				: plugin.Id == WindowsNotifierPluginId ? "WindowsNotifier_Description"
				: null;

			if (this.descriptionResourceKey != null)
			{
				PropertyChangedEventManager.AddHandler(Controls.Globalization.ResourceService.Current, this.OnCultureChanged, "Item[]");
			}

			var notifiers = plugin.OfType<INotifier>().ToArray();
			if (notifiers.Length >= 1) this.notifier = new AggregateNotifier(notifiers);
		}

		private void OnCultureChanged(object? sender, PropertyChangedEventArgs e)
		{
			this.RaisePropertyChanged(nameof(this.Description));
		}

		public void OpenSettings()
		{

		}

		public void TestNotifier()
		{
			this.notifier?.Notify(NotifyService.Current.CreateTest(failed: ex => this.ErrorMessage = ex.Message));
		}
	}
}
