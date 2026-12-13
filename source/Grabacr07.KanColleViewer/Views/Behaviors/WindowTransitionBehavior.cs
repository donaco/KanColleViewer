using System;
using System.Windows;
using Kcv.Mvvm;
using Microsoft.Xaml.Behaviors;

namespace Grabacr07.KanColleViewer.Views.Behaviors
{
	/// <summary>
	/// <see cref="WindowViewModel.TransitionRequested"/> イベントを受け取り、新しいウィンドウを開くビヘイビアーです。
	/// </summary>
	public class WindowTransitionBehavior : Behavior<Window>
	{
		#region ViewModel 依存関係プロパティ

		public WindowViewModel ViewModel
		{
			get { return (WindowViewModel)this.GetValue(ViewModelProperty); }
			set { this.SetValue(ViewModelProperty, value); }
		}
		public static readonly DependencyProperty ViewModelProperty =
			DependencyProperty.Register(nameof(ViewModel), typeof(WindowViewModel), typeof(WindowTransitionBehavior), new UIPropertyMetadata(null, OnViewModelChanged));

		private static void OnViewModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			var b = (WindowTransitionBehavior)d;
			if (e.OldValue is WindowViewModel old) old.TransitionRequested -= b.OnTransitionRequested;
			if (e.NewValue is WindowViewModel vm) vm.TransitionRequested += b.OnTransitionRequested;
		}

		#endregion

		protected override void OnDetaching()
		{
			if (this.ViewModel != null) this.ViewModel.TransitionRequested -= this.OnTransitionRequested;
			base.OnDetaching();
		}

		private void OnTransitionRequested(object? sender, TransitionRequestedEventArgs e)
		{
			if (Activator.CreateInstance(e.WindowType) is not Window window) return;
			window.DataContext = e.ViewModel;

			if (e.IsOwned) window.Owner = this.AssociatedObject;

			// ViewModel のイベントで閉じる
			if (e.ViewModel is WindowViewModel wvm)
			{
				EventHandler closeHandler = (s, ev) => window.Close();
				EventHandler activateHandler = (s, ev) => window.Activate();
				wvm.CloseRequested += closeHandler;
				wvm.ActivateRequested += activateHandler;
				window.Closed += (s, ev) =>
				{
					wvm.CloseRequested -= closeHandler;
					wvm.ActivateRequested -= activateHandler;
				};
			}

			window.Show();
		}
	}
}
