using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Grabacr07.KanColleViewer.Infrastructure.Mvvm;
using Grabacr07.KanColleWrapper.Models;

namespace Grabacr07.KanColleViewer.ViewModels.Contents.Fleets
{
	/// <summary>
	/// 単一の艦隊情報を提供します。
	/// </summary>
	public class FleetViewModel : ItemViewModel
	{
		public Fleet Source { get; }

		public int Id => this.Source.Id;

		public string Name => string.IsNullOrEmpty(this.Source.Name.Trim()) ? "(第 " + this.Source.Id + " 艦隊)" : this.Source.Name;

		private ShipViewModel[]? ships;

		/// <summary>
		/// 艦隊に所属している艦娘のコレクションを取得します。
		/// </summary>
		public ShipViewModel[] Ships => this.ships ??= this.Source.Ships.Select(x => new ShipViewModel(x)).ToArray();

		public FleetStateViewModel State { get; }

		public ExpeditionViewModel Expedition { get; }

		public ViewModelBase QuickStateView
		{
			get
			{
				var situation = this.Source.State.Situation;
				if (situation == FleetSituation.Empty)
				{
					return NullViewModel.Instance;
				}
				if (situation.HasFlag(FleetSituation.Sortie))
				{
					return this.State.Sortie;
				}
				if (situation.HasFlag(FleetSituation.Expedition))
				{
					return this.Expedition;
				}

				return this.State.Homeport;
			}
		}


		public FleetViewModel(Fleet fleet)
		{
			this.Source = fleet;

			System.ComponentModel.PropertyChangedEventHandler fleetHandler = (s, a) =>
			{
				if (a.PropertyName == nameof(fleet.Ships)) this.UpdateShips();
				else this.RaisePropertyChanged(a.PropertyName);
			};
			fleet.PropertyChanged += fleetHandler;
			this.CompositeDisposable.Add(new Grabacr07.KanColleViewer.Infrastructure.Lifetime.DelegateDisposable(() => fleet.PropertyChanged -= fleetHandler));

			System.ComponentModel.PropertyChangedEventHandler stateHandler = (s, a) => { if (a.PropertyName == nameof(fleet.State.Situation)) this.RaisePropertyChanged(nameof(this.QuickStateView)); };
			fleet.State.PropertyChanged += stateHandler;
			this.CompositeDisposable.Add(new Grabacr07.KanColleViewer.Infrastructure.Lifetime.DelegateDisposable(() => fleet.State.PropertyChanged -= stateHandler));

			this.State = new FleetStateViewModel(fleet.State, fleet);
			this.CompositeDisposable.Add(this.State);

			this.Expedition = new ExpeditionViewModel(fleet.Expedition);
			this.CompositeDisposable.Add(this.Expedition);
		}

		private void UpdateShips()
		{
			var source = this.Source.Ships;

			// 母港受信では全艦娘が新しいオブジェクトになる。編成 (ID と並び) が同じなら、
			// 描画負荷の高い行の作り直しを避けて中身だけを差し替える。
			if (this.ships != null
				&& this.ships.Length == source.Length
				&& this.ships.Zip(source).All(x => x.First.Ship != x.Second && x.First.Ship.Id == x.Second.Id))
			{
				for (var i = 0; i < source.Length; i++) this.ships[i].Ship = source[i];
				return;
			}

			this.ships = null;
			this.RaisePropertyChanged(nameof(this.Ships));
		}
	}
}
