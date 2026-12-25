using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Grabacr07.KanColleViewer.Models;
using Grabacr07.KanColleViewer.Models.Settings;
using Kcv.Controls;
using Kcv.Lifetime;

namespace Grabacr07.KanColleViewer.Views
{
	partial class KanColleWindow : IDisposableHolder
	{
		private static readonly Size informationDefaultSize = new Size(566, 358);
		private readonly KanColleWindowSettings settings;
		private readonly CompositeDisposable compositeDisposable = new CompositeDisposable();
		private Size? previousBrowserSize;
		private Dock? previousDock;
		private Controls.WebView2KanColleHost? browserHost;
		private bool volumeDisplayLoading;
		private bool volumeDisplayPending;


		public KanColleWindow()
		{
			this.InitializeComponent();

			this.settings = SettingsHost.Instance<KanColleWindowSettings>();
			this.settings.IsSplit.Subscribe(_ => this.ChangeSizeByDock()).AddTo(this);
			this.settings.Dock.Subscribe(_ => this.ChangeSizeByDock()).AddTo(this);
		}

		private void HandleBrowserHostLoaded(object sender, RoutedEventArgs e)
		{
			if (sender is not Controls.WebView2KanColleHost host) return;

			this.browserHost = host;
			host.OwnerSizeChangeRequested -= this.HandleKanColleHostSizeChangeRequested;
			host.OwnerSizeChangeRequested += this.HandleKanColleHostSizeChangeRequested;
			host.ApplySize();
		}

		private void HandleBrowserHostUnloaded(object sender, RoutedEventArgs e)
		{
			if (sender is Controls.WebView2KanColleHost host)
			{
				host.OwnerSizeChangeRequested -= this.HandleKanColleHostSizeChangeRequested;
				if (this.browserHost == host) this.browserHost = null;
			}
		}

		private void HandleVolumeChangeRequested(object? sender, int steps)
		{
			if (this.browserHost is null)
			{
				StatusService.Current.Notify("ブラウザーが利用できないため音量を変更できません。");
				return;
			}
			if (this.browserHost.AdjustVolume(steps) is float volume && sender is KanColleWindowButtons buttons)
				buttons.ShowVolume(volume, openToolTip: true);
		}

		private async void HandleVolumeDisplayRequested(object? sender, EventArgs e)
		{
			if (sender is not KanColleWindowButtons buttons) return;
			this.volumeDisplayPending = true;
			if (this.volumeDisplayLoading) return;

			this.volumeDisplayLoading = true;
			try
			{
				while (this.volumeDisplayPending)
				{
					this.volumeDisplayPending = false;
					if (!buttons.CanDisplayVolume) continue;
					var host = this.browserHost;
					if (host is null)
					{
						StatusService.Current.Notify("ブラウザーが利用できないため音量を表示できません。");
						continue;
					}

					var version = buttons.VolumeDisplayVersion;
					var volume = await host.GetVolumeAsync();
					if (volume is float value && this.browserHost == host &&
						buttons.CanDisplayVolume && buttons.VolumeDisplayVersion == version)
						buttons.ShowVolume(value);
				}
			}
			finally
			{
				this.volumeDisplayLoading = false;
			}
		}

		private void HandleKanColleHostSizeChangeRequested(object? sender, Size size)
		{
			this.ChangeSizeByBrowser(size);
		}

		private void ChangeSizeByBrowser(Size browserSize)
		{
			if (!this.settings.AutomaticallyResize) return;

			// サイズ計算のためにいったんリミット外す
			this.MinWidth = .0;
			this.MinHeight = .0;

			if (this.previousBrowserSize != null)
			{
				if (this.previousDock == Dock.Top || this.previousDock == Dock.Bottom)
				{
					var diffW = this.previousBrowserSize.Value.Width - browserSize.Width;
					if (Math.Abs(diffW) > 0.00001 && this.Width - diffW > 0) this.Width -= diffW;
				}
				else if (this.previousDock == Dock.Left || this.previousDock == Dock.Right)
				{
					var diffH = this.previousBrowserSize.Value.Height - browserSize.Height;
					if (Math.Abs(diffH) > 0.00001 && this.Height - diffH > 0) this.Height -= diffH;
				}
			}
			else
			{
				if (this.previousBrowserSize != browserSize)
				{
					this.previousBrowserSize = browserSize;

					if (this.previousDock == Dock.Top || this.previousDock == Dock.Bottom)
					{
						this.Height += browserSize.Height;
					}
					else if (this.previousDock == Dock.Left || this.previousDock == Dock.Right)
					{
						this.Width += browserSize.Width;
					}
				}
			}

			this.MinWidth = browserSize.Width + this.BorderThickness.Left + this.BorderThickness.Right;
			this.MinHeight = browserSize.Height + this.toolbarArea.ActualHeight + this.captionBar.ActualHeight + this.statusBar.ActualHeight;
		}

		private void ChangeSizeByDock()
		{
			this.ChangeSizeByDock(this.settings.IsSplit ? (Dock?)null : this.settings.Dock.Value.Reverse());
		}

		private void ChangeSizeByDock(Dock? dock)
		{
			if (!this.settings.AutomaticallyResize) return;

			var browserSize = this.previousBrowserSize ?? new Size();

			var width = browserSize.Width;
			var height = browserSize.Height + this.toolbarArea.ActualHeight + this.captionBar.ActualHeight + this.statusBar.ActualHeight;

			if (dock == Dock.Top || dock == Dock.Bottom)
			{
				height += Math.Max(this.informationArea.ActualHeight, informationDefaultSize.Height);
			}
			else if (dock == Dock.Left || dock == Dock.Right)
			{
				width += Math.Max(this.informationArea.ActualWidth, informationDefaultSize.Width);
			}

			this.Width = width;
			this.Height = height;

			this.previousDock = dock;
		}

		ICollection<IDisposable> IDisposableHolder.CompositeDisposable => this.compositeDisposable;

		void IDisposable.Dispose()
		{
			this.compositeDisposable.Dispose();
		}

		protected override void OnClosed(EventArgs e)
		{
			base.OnClosed(e);
			((IDisposable)this).Dispose();

			Application.Instance?.Shutdown();
		}
	}
}
