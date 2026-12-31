using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Disposables;
using Grabacr07.KanColleWrapper.Models;
using Grabacr07.KanColleWrapper.Models.Raw;

namespace Grabacr07.KanColleWrapper
{
	/// <summary>
	/// 複数の入渠ドックを持つ工廠を表します。
	/// </summary>
	public class Repairyard : Notifier, IDisposable
	{
		private readonly Homeport homeport;
		private readonly CompositeDisposable disposables = new CompositeDisposable();

		#region Docks 変更通知プロパティ

		public MemberTable<RepairingDock> Docks
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion


		internal Repairyard(Homeport parent)
		{
			this.homeport = parent;
			this.Docks = new MemberTable<RepairingDock>();
		}

		public void Dispose()
		{
			this.disposables.Dispose();
		}

		internal void Update(kcsapi_ndock[] source)
		{
			if (this.Docks.Count == source.Length)
			{
				foreach (var raw in source) this.Docks[raw.api_id]?.Update(raw);
			}
			else
			{
				foreach (var dock in this.Docks) dock.Value?.Dispose();
				this.Docks = new MemberTable<RepairingDock>(source.Select(x => new RepairingDock(this.homeport, x)));
			}
		}

		/// <summary>
		/// 指定した艦 ID が現在入渠中かどうかを返します。
		/// </summary>
		internal bool CheckRepairing(int id)
		{
			try
			{
				// Docks が null になり得るケースに備え安全に扱う
				if (this.Docks == null) return false;

				// Repairing 状態のドックに対象の艦がいるか
				return this.Docks.Values.Any(d => d != null && d.ShipId == id && d.State == RepairingDockState.Repairing);
			}
			catch
			{
				// エラーがあっても false を返して処理を継続させる
				return false;
			}
		}
	}
}
