using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Grabacr07.KanColleWrapper;
using Grabacr07.KanColleWrapper.Models;

using Grabacr07.KanColleViewer.Infrastructure.Mvvm;
namespace Grabacr07.KanColleViewer.ViewModels.Catalogs
{
	public class ShipCatalogSortWorker : ViewModelBase
	{
		#region static members

		private const int selectorNum = 4;
		public static readonly SortableColumn NoneColumn = new SortableColumn { Name = "なし", KeySelector = null };
		public static readonly SortableColumn IdColumn = new SortableColumn { Name = "ID", KeySelector = x => x.Id, };
		public static readonly SortableColumn StypeColumn = new SortableColumn { Name = "艦種", KeySelector = x => x.Info.ShipType.SortNumber, };
		public static readonly SortableColumn NameColumn = new SortableColumn { Name = "艦名", KeySelector = x => x.Info.SortId, };
		public static readonly SortableColumn LevelColumn = new SortableColumn { Name = "レベル", KeySelector = x => x.Level, DefaultIsDescending = true, };
		public static readonly SortableColumn ExpColumn = new SortableColumn { Name = "次のレベルまでの経験値", KeySelector = x => x.ExpForNextLevel, };
		public static readonly SortableColumn CondColumn = new SortableColumn { Name = "Condition 値", KeySelector = x => x.Condition, DefaultIsDescending = true, };
		public static readonly SortableColumn FirepowerColumn = new SortableColumn { Name = "火力", KeySelector = x => x.Firepower.Current, DefaultIsDescending = true, };
		public static readonly SortableColumn TorpedoColumn = new SortableColumn { Name = "雷装", KeySelector = x => x.Torpedo.Current, DefaultIsDescending = true, };
		public static readonly SortableColumn AAColumn = new SortableColumn { Name = "対空", KeySelector = x => x.AA.Current, DefaultIsDescending = true, };
		public static readonly SortableColumn ArmerColumn = new SortableColumn { Name = "装甲", KeySelector = x => x.Armer.Current, DefaultIsDescending = true, };
		public static readonly SortableColumn LuckColumn = new SortableColumn { Name = "運", KeySelector = x => x.Luck.Current, DefaultIsDescending = true, };
		public static readonly SortableColumn HPColumn = new SortableColumn { Name = "耐久", KeySelector = x => x.HP.Maximum, DefaultIsDescending = true, };
		public static readonly SortableColumn ViewRangeColumn = new SortableColumn { Name = "索敵", KeySelector = x => x.ViewRange, DefaultIsDescending = true, };
		public static readonly SortableColumn ASWColumn = new SortableColumn { Name = "対潜", KeySelector = x => x.ASW, DefaultIsDescending = true, };
		public static readonly SortableColumn TimeToRepairColumn = new SortableColumn { Name = "修復時間", KeySelector = x => x.TimeToRepair.Ticks, DefaultIsDescending = true, };

		public static SortableColumn[] Columns { get; private set; } = Array.Empty<SortableColumn>();

		static ShipCatalogSortWorker()
		{
			Columns = new[]
			{
				NoneColumn,
				IdColumn,
				StypeColumn,
				NameColumn,
				LevelColumn,
				CondColumn,
				FirepowerColumn,
				TorpedoColumn,
				AAColumn,
				ArmerColumn,
				LuckColumn,
				HPColumn,
				ViewRangeColumn,
				ASWColumn,
				TimeToRepairColumn,
			};
		}

		#endregion

		#region Selectors 変更通知プロパティ

		private SortableColumnSelector[] _Selectors = Array.Empty<SortableColumnSelector>();

		public SortableColumnSelector[] Selectors
		{
			get { return this._Selectors; }
			set
			{
				if (this._Selectors != value)
				{
					this._Selectors = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion


		public ShipCatalogSortWorker()
		{
			this.UpdateSelectors();

			this.SetFirst(LevelColumn);
		}

		public IEnumerable<Ship> Sort(IEnumerable<Ship> ships)
		{
			var selectors = this.Selectors
				.Where(x => x.Current?.KeySelector != null)
				.ToArray();

			if (selectors.Length == 0) return ships;

			var selector = selectors[0].Current!.KeySelector!;
			var orderedShips = selectors[0].IsAscending ? ships.OrderBy(selector) : ships.OrderByDescending(selector);

			for (var i = 1; i < selectors.Length; i++)
			{
				selector = selectors[i].Current!.KeySelector!;
				orderedShips = selectors[i].IsAscending ? orderedShips.ThenBy(selector) : orderedShips.ThenByDescending(selector);
			}

			return orderedShips;
		}

		public void SetFirst(SortableColumn column)
		{
			if (!this.Selectors.HasItems()) return;

			if (column == StypeColumn)
			{
				// 列ヘッダーから艦種が選択されたときは、艦種 (降順) -> 艦名 (昇順) に設定
				// (ゲーム内の艦種ソートと同じ動作)

				this.Selectors[0].SafeUpdate(StypeColumn);
				this.Selectors[0].SafeUpdate(false);
				if (this.Selectors.Length >= 2)
				{
					this.Selectors[1].SafeUpdate(NameColumn);
					this.Selectors[1].SafeUpdate(true);
				}
			}
			else
			{
				this.Selectors[0].SafeUpdate(column);
				this.Selectors[0].SafeUpdate(!column.DefaultIsDescending);
			}

			this.UpdateSelectors();
		}

		public void Clear()
		{
			this.Selectors = Array.Empty<SortableColumnSelector>();
			this.UpdateSelectors();
		}

		private void UpdateSelectors(SortableColumnSelector? target = null)
		{
			if (this.Selectors.Length == 0)
			{
				this.Selectors = Enumerable.Range(0, selectorNum)
					.Select(_ => new SortableColumnSelector { Updated = x => this.UpdateSelectors(x), })
					.ToArray();
			}

			// nonColumn 以外で選択された列
			var selectedItems = new HashSet<SortableColumn>();
			SortableColumnSelector? previous = null;

			// enabled は Selector の SelectableColumns を作り直すかどうか
			// target が指定されていなければ全部、指定されていればその target の次から作り直す
			var enabled = target == null;

			foreach (var selector in this.Selectors)
			{
				if (enabled)
				{
					var sortables = Columns.Where(x => !selectedItems.Contains(x)).ToList();
					var selectedColumn = selector.Current;

					if (previous != null && previous.Current == ShipCatalogSortWorker.LevelColumn)
					{
						// 直前のソート列がレベルだったら、この列は次のレベルまでの経験値にしてあげる
						sortables.Insert(1, ShipCatalogSortWorker.ExpColumn);
						selectedColumn = ShipCatalogSortWorker.ExpColumn;
						selector.SafeUpdate(!previous.IsAscending);
					}

					selector.SelectableColumns = sortables.ToArray();
					selector.SafeUpdate(selectedColumn != null && sortables.Contains(selectedColumn) ? selectedColumn : sortables.FirstOrDefault() ?? ShipCatalogSortWorker.NoneColumn);
				}
				else
				{
					enabled = selector == target;
				}

				if (selector.Current is { } selected && selected != ShipCatalogSortWorker.NoneColumn)
				{
					selectedItems.Add(selected);
				}

				previous = selector;
			}
		}
	}


	public class SortableColumnSelector : ViewModelBase
	{
		internal Action<SortableColumnSelector>? Updated { get; set; }

		#region Current 変更通知プロパティ

		private SortableColumn? _Current;

		public SortableColumn? Current
		{
			get { return this._Current; }
			set
			{
				if (this._Current != value)
				{
					this._Current = value;

					// value が null の場合に落ちないようにする
					if (value != null)
					{
						this.SafeUpdate(!value.DefaultIsDescending);
					}

					this.Updated?.Invoke(this);
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region SelectableColumns 変更通知プロパティ

		private SortableColumn[] _SelectableColumns = Array.Empty<SortableColumn>();

		public SortableColumn[] SelectableColumns
		{
			get { return this._SelectableColumns; }
			set
			{
				if (this._SelectableColumns != value)
				{
					this._SelectableColumns = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region IsAscending / IsDescending 変更通知プロパティ

		private bool _IsAscending = true;

		public bool IsAscending
		{
			get { return this._IsAscending; }
			set
			{
				if (this._IsAscending != value)
				{
					this._IsAscending = value;
					this.Updated?.Invoke(this);
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.IsDescending));
				}
			}
		}

		public bool IsDescending => !this.IsAscending;

		#endregion

		internal void SafeUpdate(SortableColumn? column)
		{
			this._Current = column;
			this.RaisePropertyChanged(nameof(this.Current));
		}

		internal void SafeUpdate(bool isAscending)
		{
			this._IsAscending = isAscending;
			this.RaisePropertyChanged(nameof(this.IsAscending));
			this.RaisePropertyChanged(nameof(this.IsDescending));
		}
	}

	public class SortableColumn
	{
		public string Name { get; set; } = string.Empty;
		public bool DefaultIsDescending { get; set; }
		public Func<Ship, long>? KeySelector { get; set; }
	}
}
