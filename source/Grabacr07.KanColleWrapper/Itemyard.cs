using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reactive.Disposables;
using System.Threading.Tasks;
using Grabacr07.KanColleWrapper.Models;
using Grabacr07.KanColleWrapper.Models.Raw;
using Newtonsoft.Json;

namespace Grabacr07.KanColleWrapper
{
	public class Itemyard : Notifier, IDisposable
	{
		private readonly Homeport homeport;
		private readonly CompositeDisposable disposables = new CompositeDisposable();

		/// <summary>
		/// <see cref="SlotItems"/> の装備数を取得します。
		/// ゲーム表示に合わせ、一部の消費系装備 (応急修理要員/戦闘糧食/洋上補給) は除外してカウントします。
		/// </summary>
		public int SlotItemsCount => this.SlotItems.Values.Count(si => !IsExcludedFromDisplay(si));

		#region SlotItems 変更通知プロパティ

		/// <summary>
		/// 艦隊司令部が保有しているすべての装備を取得します。
		/// <see cref="INotifyPropertyChanged.PropertyChanged"/> イベントによる変更通知をサポートします。
		/// </summary>
		public MemberTable<SlotItem> SlotItems
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaiseSlotItemsChanged();
				}
			}
		}

		#endregion

		#region UseItems 変更通知プロパティ

		/// <summary>
		/// 母港が所有するすべての消費アイテムを取得します。
		/// <see cref="INotifyPropertyChanged.PropertyChanged"/> イベントによる変更通知をサポートします。
		/// </summary>
		public MemberTable<UseItem> UseItems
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

		/// <summary>
		/// 指定した消費アイテムの所持数を取得します。一覧に存在しない場合は 0 を返します。
		/// 所持数の更新は <see cref="UseItems"/> の変更通知で確認できます。
		/// </summary>
		public int GetUseItemCount(UseItemId id) => this.UseItems[(int)id]?.Count ?? 0;

		internal Itemyard(Homeport parent)
		{
			this.homeport = parent;

			this.SlotItems = new MemberTable<SlotItem>();
			this.UseItems = new MemberTable<UseItem>();
		}

		public void Dispose()
		{
			this.disposables.Dispose();
		}


		internal void Update(kcsapi_slotitem[] source)
		{
			this.SlotItems = new MemberTable<SlotItem>(source.Select(x => new SlotItem(x)));
			foreach (var ship in this.homeport.Organization.Ships.Values) ship.UpdateSlots();
		}

		internal void Update(kcsapi_useitem[] source)
		{
			this.UseItems = new MemberTable<UseItem>(source.Select(x => new UseItem(x)));
		}

		internal void AddUseItem(int id, string? name)
		{
			if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));

			var existing = this.UseItems[id];
			var raw = existing?.RawData;
			var master = KanColleClient.Current.Master?.UseItems[id]?.RawData;
			var item = new UseItem(new kcsapi_useitem
			{
				api_id = id,
				api_member_id = raw?.api_member_id ?? 0,
				api_value = raw?.api_value ?? 0,
				api_usetype = raw?.api_usetype ?? master?.api_usetype ?? 0,
				api_category = raw?.api_category ?? master?.api_category ?? 0,
				api_name = raw?.api_name ?? master?.api_name ?? name,
				api_description = raw?.api_description ?? master?.api_description,
				api_price = raw?.api_price ?? master?.api_price ?? 0,
				api_count = checked((existing?.Count ?? 0) + 1),
			});
			this.UseItems = new MemberTable<UseItem>(this.UseItems.Values.Where(x => x.Id != id).Append(item));
		}

		internal void AddFromDock(kcsapi_kdock_getship source)
		{
			if (source.api_slotitem == null) return; // まるゆ

			foreach (var x in source.api_slotitem.Select(x => new SlotItem(x)))
			{
				this.SlotItems.Add(x);
			}
			this.RaiseSlotItemsChanged();
		}

		internal void RemoveFromShip(Ship ship)
		{
			foreach (var x in ship.EquippedItems.ToArray())
			{
				this.SlotItems.Remove(x.Item);
			}
			this.RaiseSlotItemsChanged();
		}

		internal void RemoveFromRemodel(kcsapi_remodel_slot source)
		{
			if (source.api_use_slot_id != null)
			{
				foreach (var id in source.api_use_slot_id)
				{
					this.SlotItems.Remove(id);
				}
				this.RaiseSlotItemsChanged();
			}
		}

		private void CreateItem(kcsapi_createitem source)
		{
			if (source.api_create_flag == 1 && source.api_slot_item != null)
			{
				this.SlotItems.Add(new SlotItem(source.api_slot_item));
			}
			this.RaiseSlotItemsChanged();
		}

		private void DestroyItem(SvData<kcsapi_destroyitem2> data)
		{
			if (data == null || !data.IsSuccess) return;

			try
			{
				var ids = data.Request["api_slotitem_ids"];
				if (string.IsNullOrEmpty(ids)) return;
				foreach (var x in ids.Split(',').Select(int.Parse))
				{
					this.SlotItems.Remove(x);
				}
				this.RaiseSlotItemsChanged();
			}
			catch (Exception ex)
			{
				Debug.WriteLine("装備の破棄に失敗しました: {0}", ex);
			}
		}

		private void RemodelSlotItem(kcsapi_remodel_slot source)
		{
			if (source.api_after_slot == null) return;

			this.SlotItems[source.api_after_slot.api_id]
				?.Remodel(source.api_after_slot.api_level, source.api_after_slot.api_slotitem_id);
		}


		internal void RaiseSlotItemsChanged()
		{
			this.RaisePropertyChanged(nameof(this.SlotItems));
			this.RaisePropertyChanged(nameof(this.SlotItemsCount));
		}

		// ゲーム表示に合わせてカウントから除外するタイプを判定します。
		private static bool IsExcludedFromDisplay(SlotItem si)
		{
			if (si == null) return false;
			switch (si.Info?.Type)
			{
				case SlotItemType.応急修理要員: // 23
				case SlotItemType.戦闘糧食:     // 43
				case SlotItemType.洋上補給:     // 44
					return true;
				default:
					return false;
			}
		}
	}
}
