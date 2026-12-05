using Grabacr07.KanColleViewer.Models;
using Grabacr07.KanColleViewer.Models.Settings;
using Grabacr07.KanColleViewer.ViewModels.Contents.AirBases;
using Grabacr07.KanColleViewer.Infrastructure.Lifetime;
using Grabacr07.KanColleViewer.Infrastructure.Mvvm;
using Kcv.Mvvm;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;

namespace Grabacr07.KanColleViewer.ViewModels
{
	public class AirBaseWindowViewModel : WindowViewModel
	{
		private readonly AirBasesViewModel source;

		#region AirBases 変更通知プロパティ

		private ObservableCollection<AirBaseViewModel> _AirBases = new();

		public ObservableCollection<AirBaseViewModel> AirBases
		{
			get { return this._AirBases; }
			set
			{
				if (this._AirBases != value)
				{
					this._AirBases = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region SelectedAirBase 変更通知プロパティ

		private AirBaseViewModel? _SelectedAirBase;

		public AirBaseViewModel? SelectedAirBase
		{
			get { return this._SelectedAirBase; }
			set
			{
				if (this._SelectedAirBase != value)
				{
					this._SelectedAirBase = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region IsEmpty 変更通知プロパティ

		private bool _IsEmpty;

		public bool IsEmpty
		{
			get { return this._IsEmpty; }
			set
			{
				if (this._IsEmpty != value)
				{
					this._IsEmpty = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		// ウィンドウ個別設定 (TopMost 等)
		public AirBaseWindowSettings Settings { get; }

		// 基地詳細ボタンコマンド
		public ICommand ShowAirBaseWindowCommand { get; }

		public AirBaseWindowViewModel(AirBasesViewModel airBasesVM)
		{
			this.Title = "基地詳細";
			this.source = airBasesVM ?? throw new ArgumentNullException(nameof(airBasesVM));

			// Settings を初期化（TopMost を保持）
			this.Settings = new AirBaseWindowSettings();

			// AirBases と SelectedAirBase をバインド（配列をObservableCollectionに変換）
			// 期間限定海域（areaId >= 60）を最初に表示するようソート
			var sortedAirBases = (airBasesVM.AirBases ?? Enumerable.Empty<AirBaseViewModel>())
				.OrderBy(x => GetAreaSortOrder(x.AreaId))
				.ThenBy(x => x.AreaId)
				.ToList();
			this.AirBases = new ObservableCollection<AirBaseViewModel>(sortedAirBases);
			this.IsEmpty = this.AirBases.Count == 0;

			// 初期選択: ウィンドウを開いた時点の選択状態をコピー（以後は連動しない）
			this.SelectedAirBase = airBasesVM.SelectedAirBase;

			// 基地詳細ボタンコマンド
			this.ShowAirBaseWindowCommand = new RelayCommand(() =>
			{
				if (this.SelectedAirBase != null)
				{
					this.source.ShowAirBaseWindow();
				}
			});

			// SourceのプロパティChangedをサブスクライブ
			// AirBases の更新のみ監視し、SelectedAirBase は連動させない
			PropertyChangedEventHandler handler = (sender, e) =>
			{
				if (e.PropertyName == nameof(AirBasesViewModel.AirBases))
				{
					// 現在の選択を保持
					var currentSelectedAreaId = this.SelectedAirBase?.AreaId;

					var sorted = (airBasesVM.AirBases ?? Enumerable.Empty<AirBaseViewModel>())
						.OrderBy(x => GetAreaSortOrder(x.AreaId))
						.ThenBy(x => x.AreaId)
						.ToList();

					this.AirBases = new ObservableCollection<AirBaseViewModel>(sorted);
					this.IsEmpty = this.AirBases.Count == 0;

					// AirBases が更新された場合、同じ AreaId の項目を再選択（なければ先頭）
					if (currentSelectedAreaId.HasValue)
					{
						this.SelectedAirBase = this.AirBases.FirstOrDefault(x => x.AreaId == currentSelectedAreaId.Value)
											?? this.AirBases.FirstOrDefault();
					}
					else
					{
						this.SelectedAirBase = this.AirBases.FirstOrDefault();
					}
				}
				// SelectedAirBase の変更は監視しない（連動させない）
			};
			this.source.PropertyChanged += handler;
			this.CompositeDisposable.Add(new DelegateDisposable(() => this.source.PropertyChanged -= handler));
		}

		/// <summary>
		/// ウィンドウ全体のスクリーンショットを撮影します。
		/// 保存先は通常のスクリーンショットと同じフォルダーです。
		/// </summary>
		public void TakeScreenshot()
		{
			var format = ScreenshotSettings.Format.Value;
			var path = Helper.CreateScreenshotFilePath(format);
			this.RaiseScreenshotRequested(path, format);
		}

		/// <summary>
		/// 海域IDから表示順序の優先度を取得（小さいほど先に表示）
		/// </summary>
		private static int GetAreaSortOrder(int areaId)
		{
			// 期間限定海域（areaId >= 60）を最初に表示
			if (areaId >= 60)
			{
				return 0;
			}

			// その他の海域は AreaId の順序で表示
			return 1;
		}
	}
}
