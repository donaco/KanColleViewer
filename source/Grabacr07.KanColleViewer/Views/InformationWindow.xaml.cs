using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace Grabacr07.KanColleViewer.Views
{
	partial class InformationWindow
	{
		private readonly Window? mainWindow;

		public InformationWindow()
		{
			this.InitializeComponent();

			this.mainWindow = Application.Instance?.MainWindow;
			if (this.mainWindow != null)
			{
				this.mainWindow.Closed += this.HandleMainWindowClosed;
			}
		}

		private void HandleMainWindowClosed(object? sender, EventArgs e)
		{
			this.Close();
		}

		protected override void OnClosed(EventArgs e)
		{
			if (this.mainWindow != null)
			{
				this.mainWindow.Closed -= this.HandleMainWindowClosed;
			}

			base.OnClosed(e);
		}
	}
}
