using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading.Tasks;
using System.IO;
using Grabacr07.KanColleWrapper.Internal;
using Grabacr07.KanColleWrapper.Models;
using Grabacr07.KanColleWrapper.Models.Raw;

namespace Grabacr07.KanColleWrapper
{
	/// <summary>
	/// 複数の建造ドックを持つ工廠を表します。
	/// </summary>
	public class Dockyard : Notifier, IDisposable
	{
		private readonly CompositeDisposable disposables = new CompositeDisposable();
		#region Dock 変更通知プロパティ

		public MemberTable<BuildingDock> Docks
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

		#region CreatedSlotItem 変更通知プロパティ

		private CreatedSlotItem? _CreatedSlotItem;

		/// <summary>
		/// 最後に開発された装備アイテムの情報を取得します。
		/// </summary>
		public CreatedSlotItem? CreatedSlotItem
		{
			get { return this._CreatedSlotItem; }
			internal set
			{
				if (this._CreatedSlotItem != value)
				{
					this._CreatedSlotItem = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion


		internal Dockyard()
		{
			this.Docks = new MemberTable<BuildingDock>();
		}

		public void Dispose()
		{
			this.disposables.Dispose();
		}

		internal void Update(kcsapi_kdock[]? source)
		{
			if (source == null) return;

			if (this.Docks.Count == source.Length)
			{
				foreach (var raw in source) this.Docks[raw.api_id]?.Update(raw);
			}
			else
			{
				foreach (var dock in this.Docks) dock.Value?.Dispose();
				this.Docks = new MemberTable<BuildingDock>(source.Select(x => new BuildingDock(x)));
			}
		}
	}
}
