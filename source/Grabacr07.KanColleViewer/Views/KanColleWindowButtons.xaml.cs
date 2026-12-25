using System;
using System.Windows;
using System.Windows.Input;
using Grabacr07.KanColleViewer.Models.Settings;

namespace Grabacr07.KanColleViewer.Views
{
	partial class KanColleWindowButtons
	{
		private const int MouseWheelDelta = 120;
		private int accumulatedWheelDelta;
		private long volumeDisplayVersion;

		public event EventHandler<int>? VolumeChangeRequested;
		public event EventHandler? VolumeDisplayRequested;

		internal long VolumeDisplayVersion => this.volumeDisplayVersion;
		internal bool CanDisplayVolume => this.volumeButton.IsMouseOver && !GeneralSettings.IsMuted.Value;

		public KanColleWindowButtons()
		{
			this.InitializeComponent();
			this.volumeToolTip.PlacementTarget = this.volumeButton;
		}

		internal void ShowVolume(float volume, bool openToolTip = false)
		{
			if (this.volumeButton.IsMouseOver)
			{
				this.volumeButton.Tag = Math.Clamp((double)volume, 0d, 1d);
				if (openToolTip) this.volumeToolTip.IsOpen = true;
			}
		}

		private void HandleVolumeMouseEnter(object sender, MouseEventArgs e)
		{
			this.volumeDisplayVersion++;
			if (GeneralSettings.IsMuted.Value) return;
			this.VolumeDisplayRequested?.Invoke(this, EventArgs.Empty);
		}

		private void HandleVolumeMouseLeave(object sender, MouseEventArgs e)
		{
			this.volumeDisplayVersion++;
			this.volumeToolTip.IsOpen = false;
			this.volumeButton.Tag = null;
		}

		private void HandleVolumeClick(object sender, RoutedEventArgs e)
		{
			this.volumeDisplayVersion++;
			this.accumulatedWheelDelta = 0;
			this.volumeButton.Tag = null;

			if (GeneralSettings.IsMuted.Value)
			{
				// Click is raised before CallMethodButton invokes ToggleMute.
				this.Dispatcher.BeginInvoke(new Action(() =>
				{
					if (this.CanDisplayVolume) this.VolumeDisplayRequested?.Invoke(this, EventArgs.Empty);
				}));
			}
		}

		private void HandleVolumeMouseWheel(object sender, MouseWheelEventArgs e)
		{
			e.Handled = true;
			if (GeneralSettings.IsMuted.Value)
			{
				this.accumulatedWheelDelta = 0;
				return;
			}

			this.accumulatedWheelDelta += e.Delta;
			var steps = this.accumulatedWheelDelta / MouseWheelDelta;
			this.accumulatedWheelDelta %= MouseWheelDelta;
			if (steps != 0)
			{
				this.volumeDisplayVersion++;
				this.VolumeChangeRequested?.Invoke(this, steps);
			}
		}
	}
}
