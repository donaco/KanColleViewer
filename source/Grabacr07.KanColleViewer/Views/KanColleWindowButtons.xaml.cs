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

		public event EventHandler<int>? VolumeChangeRequested;
		public event EventHandler? VolumeDisplayRequested;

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
			if (GeneralSettings.IsMuted.Value) return;
			this.VolumeDisplayRequested?.Invoke(this, EventArgs.Empty);
		}

		private void HandleVolumeMouseLeave(object sender, MouseEventArgs e)
		{
			this.volumeToolTip.IsOpen = false;
			this.volumeButton.Tag = null;
		}

		private void HandleVolumeClick(object sender, RoutedEventArgs e) => this.accumulatedWheelDelta = 0;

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
			if (steps != 0) this.VolumeChangeRequested?.Invoke(this, steps);
		}
	}
}
