using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Grabacr07.KanColleViewer.Views.Contents
{
	/// <summary>
	/// AirBases.xaml の相互作用ロジック
	/// </summary>
	public partial class AirBases : UserControl
	{
		public static readonly DependencyProperty ShowAreaSelectorProperty =
			DependencyProperty.Register(nameof(ShowAreaSelector), typeof(bool), typeof(AirBases), new PropertyMetadata(true));

		public static readonly DependencyProperty ShowDetailsButtonProperty =
			DependencyProperty.Register(nameof(ShowDetailsButton), typeof(bool), typeof(AirBases), new PropertyMetadata(true));

		public static readonly DependencyProperty ShowMaintenanceLevelProperty =
			DependencyProperty.Register(nameof(ShowMaintenanceLevel), typeof(bool), typeof(AirBases), new PropertyMetadata(true));

		/// <summary>
		/// 整備レベルを表示するかどうか。
		/// </summary>
		public bool ShowMaintenanceLevel
		{
			get { return (bool)this.GetValue(ShowMaintenanceLevelProperty); }
			set { this.SetValue(ShowMaintenanceLevelProperty, value); }
		}

		/// <summary>
		/// 海域タブを表示するかどうか。
		/// </summary>
		public bool ShowAreaSelector
		{
			get { return (bool)this.GetValue(ShowAreaSelectorProperty); }
			set { this.SetValue(ShowAreaSelectorProperty, value); }
		}

		/// <summary>
		/// 基地詳細ボタンを表示するかどうか。
		/// </summary>
		public bool ShowDetailsButton
		{
			get { return (bool)this.GetValue(ShowDetailsButtonProperty); }
			set { this.SetValue(ShowDetailsButtonProperty, value); }
		}

		public AirBases()
		{
			InitializeComponent();
		}
	}
}
