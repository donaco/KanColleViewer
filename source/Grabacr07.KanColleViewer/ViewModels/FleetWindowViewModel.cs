using Grabacr07.KanColleViewer.Models;
using Grabacr07.KanColleViewer.Models.Settings;
using Grabacr07.KanColleViewer.ViewModels.Contents.Fleets;
using Grabacr07.KanColleWrapper;
using Kcv.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;

namespace Grabacr07.KanColleViewer.ViewModels
{
	public class FleetWindowViewModel : WindowViewModel
	{
		private FleetViewModel[] allFleets = Array.Empty<FleetViewModel>();

		#region Fleets 変更通知プロパティ

		private ItemViewModel[] _Fleets = Array.Empty<ItemViewModel>();

		public ItemViewModel[] Fleets
		{
			get { return this._Fleets; }
			set
			{
				if (this._Fleets != value)
				{
					this._Fleets = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region SelectedFleet 変更通知プロパティ

		private ItemViewModel? _SelectedFleet;

		/// <summary>
		/// 現在選択されている艦隊を取得または設定します。
		/// </summary>
		public ItemViewModel? SelectedFleet
		{
			get { return this._SelectedFleet; }
			set
			{
				if (this._SelectedFleet != value)
				{
					this._SelectedFleet?.IsSelected = false;
					value?.IsSelected = true;

					this._SelectedFleet = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		// 追加: ウィンドウ個別設定 (TopMost 等)
		public FleetWindowSettings Settings { get; }

		public FleetWindowViewModel()
		{
			this.Title = "艦隊詳細";
			this.Fleets = Array.Empty<ItemViewModel>();

			// Settings を初期化（TopMost を保持）
			this.Settings = new FleetWindowSettings();

			try
			{
				if (KanColleClient.Current?.Homeport?.Organization == null)
				{
					System.Diagnostics.Debug.WriteLine("Organization is null in FleetWindowViewModel constructor.");
					return;
				}

				KanColleClient.Current.Homeport.Organization
					.Subscribe(nameof(Organization.Fleets), this.InitializeFleets)
					.Subscribe(nameof(Organization.Combined), this.UpdateFleets)
					.Subscribe(nameof(Organization.CombinedFleet), this.UpdateFleets)
					.AddTo(this);

				this.InitializeFleets();
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"Error in FleetWindowViewModel constructor: {ex}");
			}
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


		private void InitializeFleets()
		{
			var previousFleets = this.allFleets;
			this.allFleets = KanColleClient.Current.Homeport.Organization.Fleets.Select(kvp => new FleetViewModel(kvp.Value)).ToArray();
			this.UpdateFleets();

			foreach (var fleet in previousFleets) fleet.Dispose();
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				var fleetViewModels = this.allFleets
					.Concat(this.Fleets.OfType<FleetViewModel>())
					.Distinct()
					.ToArray();
				var combinedFleetViewModels = this.Fleets.OfType<CombinedFleetViewModel>().ToArray();

				this.SelectedFleet = null;
				this.Fleets = Array.Empty<ItemViewModel>();
				this.allFleets = Array.Empty<FleetViewModel>();

				foreach (var fleet in combinedFleetViewModels) fleet.Dispose();
				foreach (var fleet in fleetViewModels) fleet.Dispose();
			}

			base.Dispose(disposing);
		}

		#region 艦隊表示の更新
		private void UpdateFleets()
		{
			// 現在の選択を一時保存（Fleet の ID が取れればそれを使う）
			int? previousSelectedFleetId = null;
			if (this.SelectedFleet is FleetViewModel fvm) previousSelectedFleetId = fvm.Id;
			else if (this.SelectedFleet is ItemViewModel ivm && ivm is FleetViewModel fv) previousSelectedFleetId = fv.Id;

			// ややこしいけど、CombinedFleetViewModel は連合艦隊が編成・解除される度に使い捨て
			// FleetViewModel は InitializeFleets() で作ったインスタンスをずっと使う

			foreach (var f in this.Fleets.OfType<CombinedFleetViewModel>()) f.Dispose();

			if (KanColleClient.Current.Homeport.Organization.Combined)
			{
				var combinedFleet = KanColleClient.Current.Homeport.Organization.CombinedFleet;
				if (combinedFleet == null) return;
				var cfvm = new CombinedFleetViewModel(combinedFleet);
				var fleets = this.allFleets.Where(x => cfvm.Source.Fleets.All(f => f != x.Source));

				this.Fleets = EnumerableEx.Return<ItemViewModel>(cfvm).Concat(fleets).ToArray();

				// 以前選択していた艦隊があれば復元（連合艦隊中の個別艦隊が選択されていた場合）
				if (previousSelectedFleetId.HasValue)
				{
					var candidate = this.Fleets.OfType<FleetViewModel>().FirstOrDefault(x => x.Id == previousSelectedFleetId.Value);
					this.SelectedFleet = (ItemViewModel)(candidate ?? (ItemViewModel)cfvm);
				}
				else
				{
					this.SelectedFleet = cfvm;
				}
			}
			else
			{
				this.Fleets = this.allFleets.OfType<ItemViewModel>().ToArray();

				// 以前選択していた艦隊を復元できれば復元、できなければ先頭を選択
				if (previousSelectedFleetId.HasValue)
				{
					this.SelectedFleet = this.Fleets.OfType<FleetViewModel>().FirstOrDefault(x => x.Id == previousSelectedFleetId.Value) ?? this.Fleets.FirstOrDefault();
				}
				else
				{
					// 既存のロジックの互換性確保
					if (this.allFleets.All(x => x != this.SelectedFleet))
					{
						this.SelectedFleet = this.Fleets.FirstOrDefault();
					}
				}
			}
		}
		#endregion
	}
}
