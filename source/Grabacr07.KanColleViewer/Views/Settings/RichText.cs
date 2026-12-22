using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Grabacr07.KanColleViewer.Composition;
using Grabacr07.KanColleViewer.ViewModels.Settings;
using Kcv.Controls;

namespace Grabacr07.KanColleViewer.Views.Settings
{
	public abstract class FunctionLink<T> : Link
	{
		public T Function { get; set; } = default!;
	}

	public class SettingsText : FunctionLink<ISettings>
	{
		public Func<string>? GetTitle { get; set; }

		public override void Click()
		{
			if (this.Function is null || this.GetTitle is null) return;
			var vm = new PluginSettingsWindowViewModel(this.Function, this.GetTitle);
			WindowService.Current.MainWindow.Transition(vm, typeof(PluginSettingsWindow));
		}
	}

	public class NotifierText : FunctionLink<INotifier>
	{
		public Action TestMethod { get; set; } = () => { };

		public override void Click()
		{
			this.TestMethod();
		}
	}

	public class RequestNotifyText : FunctionLink<IRequestNotify>
	{
		public override void Click()
		{
		}
	}

	public class ToolText : FunctionLink<ITool>
	{
		public override void Click()
		{
		}
	}

	public class TaskbarProgressText : FunctionLink<ITaskbarProgress>
	{
		public override void Click()
		{
		}
	}
}
