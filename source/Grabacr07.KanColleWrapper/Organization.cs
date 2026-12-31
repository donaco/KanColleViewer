using Grabacr07.KanColleWrapper.Internal;
using Grabacr07.KanColleWrapper.Models;
using Grabacr07.KanColleWrapper.Models.Raw;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reactive.Disposables;

namespace Grabacr07.KanColleWrapper
{
	/// <summary>
	/// 艦娘と艦隊の編成を表します。
	/// </summary>
	public class Organization : Notifier, IDisposable
	{
		private readonly Homeport homeport;
		private readonly CompositeDisposable disposables = new CompositeDisposable();

		private readonly object _evacuationLock = new();
		private readonly List<int> evacuatedShipsIds = [];
		private readonly List<int> towShipIds = [];

		#region Ships 変更通知プロパティ

		/// <summary>
		/// 母港に所属する艦娘のコレクションを取得します。
		/// </summary>
		public MemberTable<Ship> Ships
		{
			get => field;
			private set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region Fleets 変更通知プロパティ

		/// <summary>
		/// 編成された艦隊のコレクションを取得します。
		/// </summary>
		public MemberTable<Fleet> Fleets
		{
			get => field;
			private set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region Combined 変更通知プロパティ

		/// <summary>
		/// 第一・第二艦隊による連合艦隊が編成されているかどうかを示す値を取得または設定します。
		/// </summary>
		public bool Combined
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.Combine(value);
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region CombinedFleet 変更通知プロパティ

		private CombinedFleet? _CombinedFleet;

		public CombinedFleet? CombinedFleet
		{
			get { return this._CombinedFleet; }
			set
			{
				if (this._CombinedFleet != value)
				{
					this._CombinedFleet = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion


		public Organization(Homeport parent)
		{
			this.homeport = parent;

			this.Ships = new MemberTable<Ship>();
			this.Fleets = new MemberTable<Fleet>();
		}


		/// <summary>
		/// 指定した ID の艦娘が所属する艦隊を取得します。
		/// </summary>
		internal Fleet? GetFleet(int shipId)
		{
			return this.Fleets.Select(x => x.Value).SingleOrDefault(x => x.Ships.Any(s => s.Id == shipId));
		}

		internal void RaiseShipsChanged()
		{
			this.RaisePropertyChanged("Ships");
		}


		#region 母港 / 艦隊編成 (Update / Change)

		/// <summary>
		/// 指定した <see cref="kcsapi_ship2"/> 型の配列を使用して、<see cref="Ships"/> プロパティ値を更新します。
		/// </summary>
		internal void Update(kcsapi_ship2[] source)
		{
			if (source.Length <= 1)
			{
				foreach (var ship in source)
				{
					var target = this.Ships[ship.api_id];
					if (target == null) continue;

					target.Update(ship);
					this.GetFleet(target.Id)?.State.Calculate();
				}
			}
			else
			{
				this.Ships = new MemberTable<Ship>(source.Select(x => new Ship(this.homeport, x)));

				if (KanColleClient.Current.IsInSortie)
					{
						lock (this._evacuationLock)
						{
							foreach (var id in this.evacuatedShipsIds)
							{
								if (this.Ships.TryGetValue(id, out var ship)) ship.Situation |= ShipSituation.Evacuation;
							}
							foreach (var id in this.towShipIds)
							{
								if (this.Ships.TryGetValue(id, out var ship)) ship.Situation |= ShipSituation.Tow;
							}
						}
					}

				foreach (var fleet in this.Fleets.Values)
				{
					fleet.State.Update();
					fleet.State.Calculate();
				}
			}
		}
		/// <summary>
		/// 戦闘結果の反映などで情報が更新された際に、重要なプロパティの通知を格好します。
		/// </summary>
		internal void NotifyUpdated()
		{
			try
			{
				// 重要なプロパティ名を指定して強制的に PropertyChanged を発行
				this.RaisePropertyChanged(nameof(this.Ships));
				this.RaisePropertyChanged(nameof(this.Fleets));
				this.RaisePropertyChanged(nameof(this.Combined));
			}
			catch
			{
			}
		}


		/// <summary>
		/// 指定した <see cref="kcsapi_deck"/> 型の配列を使用して、<see cref="Fleets"/> プロパティ値を更新します。
		/// </summary>
		internal void Update(kcsapi_deck[] source)
		{
			if (this.Fleets.Count == source.Length)
			{
				foreach (var raw in source) this.Fleets[raw.api_id]?.Update(raw);
			}
			else
			{
				foreach (var fleet in this.Fleets) fleet.Value?.Dispose();
				this.Fleets = new MemberTable<Fleet>(source.Select(x => new Fleet(this.homeport, x)));
			}
		}


		internal void Update(kcsapi_deck source)
		{
			var fleet = this.Fleets[source.api_id];
			if (fleet != null)
			{
				fleet.Update(source);
				fleet.RaiseShipsUpdated();
			}
		}


		private void Combine(bool combine)
		{
			this.CombinedFleet?.Dispose();
			this.CombinedFleet = combine
				? new CombinedFleet(this.homeport, this.Fleets.OrderBy(x => x.Key).Select(x => x.Value).Take(2).ToArray())
				: null;
		}

		#endregion

		/// <summary>
		/// goback_port の応答から脱出艦・曳航艦を記録します。
		/// Ship.Situation への Evacuation/Tow フラグも即時反映します。
		/// </summary>
		internal void AddEvacuatedShips(int evacuatedShipId, int towShipId = -1)
		{
			lock (this._evacuationLock)
			{
				this.evacuatedShipsIds.Add(evacuatedShipId);
				if (towShipId >= 0) this.towShipIds.Add(towShipId);
			}

			// Ship.Situation を即時反映（FleetState.Update() での大破誤判定を防ぐ）
			var escShip = this.Ships[evacuatedShipId];
			if (escShip != null) escShip.Situation |= ShipSituation.Evacuation;

			if (towShipId >= 0)
			{
				var towShip = this.Ships[towShipId];
				if (towShip != null) towShip.Situation |= ShipSituation.Tow;
			}

			// 全艦隊の大破アラート等を再計算
			foreach (var fleet in this.Fleets.Values)
			{
				try { fleet.State.Update(); fleet.RaiseShipsUpdated(); }
				catch { }
			}
		}

		internal void Homing()
		{
			// Homing の開始ログ
#if DEBUG
			Debug.WriteLine("Organization.Homing: invoked.");
#endif

			lock (this._evacuationLock)
			{
				this.evacuatedShipsIds.Clear();
				this.towShipIds.Clear();
			}

			foreach (var ship in this.Ships.Values)
			{
				if (ship.Situation.HasFlag(ShipSituation.Evacuation)) ship.Situation &= ~ShipSituation.Evacuation;
				if (ship.Situation.HasFlag(ShipSituation.Tow)) ship.Situation &= ~ShipSituation.Tow;
			}

			foreach (var target in this.Fleets.Values)
			{
				Debug.WriteLine($"Organization.Homing: Homing fleet {target.Id} (IsInSortie before={target.IsInSortie})");
				target.Homing();
				Debug.WriteLine($"Organization.Homing: Homing fleet {target.Id} (IsInSortie after={target.IsInSortie})");
			}
		}
		/// <summary>
		/// 出撃中に艦娘情報が更新された際に、その情報を反映
		/// </summary>
		internal void Update(kcsapi_ship_deck source)
		{
			if (source == null) return;

			if (source.api_ship_data != null)
			{
				foreach (var ship in source.api_ship_data)
				{
					var target = this.Ships[ship.api_id];
					if (target == null) continue;

					target.Update(ship);

					// 出撃中マーカー等を維持
						lock (this._evacuationLock)
						{
							if (this.evacuatedShipsIds.Any(x => target.Id == x)) target.Situation |= ShipSituation.Evacuation;
							if (this.towShipIds.Any(x => target.Id == x)) target.Situation |= ShipSituation.Tow;
						}
				}
			}

			if (source.api_deck_data != null)
			{
				foreach (var deck in source.api_deck_data)
				{
					var target = this.Fleets[deck.api_id];
					if (target == null) continue;

					target.Update(deck);
				}
			}
		}

		public void Dispose()
		{
			this.disposables.Dispose();
		}
	}
}
