using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Grabacr07.KanColleViewer.Views.Contents
{
	/// <summary>
	/// Fleets.xaml の相互作用ロジック
	/// </summary>
	public partial class Fleets : UserControl
	{
		public Fleets()
		{
			InitializeComponent();
		}

		private void Button_Click(object sender, RoutedEventArgs e)
		{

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
			if (this.DataContext is ViewModels.Contents.Fleets.FleetsViewModel viewModel)
			{
				viewModel.IsAirBaseSelected = selector == this.AirBaseSelector;
			}
		}

		/// <summary>
		/// 航空隊情報内の ScrollViewer がホイール操作を止めるため、外側へ転送します。
		/// </summary>
		private void AirBaseContent_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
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
	}
}
