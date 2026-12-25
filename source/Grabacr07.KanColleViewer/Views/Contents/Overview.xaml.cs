using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Grabacr07.KanColleViewer.Models.Settings;

namespace Grabacr07.KanColleViewer.Views.Contents
{
	/// <summary>
	/// Overview.xaml の相互作用ロジック
	/// </summary>
	public partial class Overview
	{
		public Overview()
		{
			InitializeComponent();
		}

		private void Selector_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
		{
			if (sender is ItemsControl selector && e.OriginalSource is DependencyObject source &&
				ItemsControl.ContainerFromElement(selector, source) != null)
			{
				this.SelectSection(selector);
			}
		}

		private void Selector_PreviewKeyDown(object sender, KeyEventArgs e)
		{
			if (sender is ItemsControl selector && selector.Items.Count > 0 &&
				(e.Key == Key.Left || e.Key == Key.Right || e.Key == Key.Up || e.Key == Key.Down ||
				 e.Key == Key.Home || e.Key == Key.End || e.Key == Key.Space || e.Key == Key.Enter))
			{
				this.SelectSection(selector);
			}
		}

		private void SelectSection(ItemsControl selector)
		{
			if (this.DataContext is ViewModels.Contents.OverviewViewModel viewModel)
			{
				viewModel.IsAirBaseSelected = selector == this.AirBaseSelector;
			}
		}

		private void Content_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
		{
			if (sender is FrameworkElement { Parent: UIElement parent })
			{
				e.Handled = true;
				parent.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
				{
					RoutedEvent = UIElement.MouseWheelEvent,
				});
			}
		}

		/// <summary>
		/// ウィンドウランチャーを開いたとき、項目の表示可否を更新します。
		/// </summary>
		private void LauncherMenu_Checked(object sender, RoutedEventArgs e)
		{
			if (!LauncherSettings.ShowWindowLauncher.Value)
			{
				this.LauncherMenu.IsChecked = false;
				return;
			}

			(this.DataContext as ViewModels.Contents.OverviewViewModel)?.Launcher.RefreshAvailability();
		}
	}
}
