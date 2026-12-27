using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Grabacr07.KanColleWrapper.Models;
using Grabacr07.KanColleViewer.Models;
using Grabacr07.KanColleViewer.Infrastructure.Lifetime;
using Grabacr07.KanColleViewer.Infrastructure.Mvvm;
namespace Grabacr07.KanColleViewer.ViewModels.Contents.AirBases
{
	/// <summary>
	/// 個別の航空隊（海域ごと）の ViewModel
	/// </summary>
	public class AirBaseViewModel : ViewModelBase
	{
		private readonly AirBase source;

		#region AreaId 変更通知プロパティ

		private int _AreaId;

		public int AreaId
		{
			get { return this._AreaId; }
			set
			{
				if (this._AreaId != value)
				{
					this._AreaId = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region AreaName 変更通知プロパティ

		private string _AreaName = string.Empty;

		public string AreaName
		{
			get { return this._AreaName; }
			set
			{
				if (this._AreaName != value)
				{
					this._AreaName = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region MaintenanceLevel 変更通知プロパティ

		private int _MaintenanceLevel;

		public int MaintenanceLevel
		{
			get { return this._MaintenanceLevel; }
			set
			{
				if (this._MaintenanceLevel != value)
				{
					this._MaintenanceLevel = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region BaseCount 変更通知プロパティ

		private int _BaseCount;

		public int BaseCount
		{
			get { return this._BaseCount; }
			set
			{
				if (this._BaseCount != value)
				{
					this._BaseCount = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region AirBaseNames 航空隊名リスト

		private string[] _AirBaseNames = Array.Empty<string>();

		public string[] AirBaseNames
		{
			get { return this._AirBaseNames; }
			set
			{
				if (this._AirBaseNames != value)
				{
					this._AirBaseNames = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region AirBaseInfos 基地情報ViewModel配列

		private AirBaseInfoViewModel[] _AirBaseInfos = Array.Empty<AirBaseInfoViewModel>();

		public AirBaseInfoViewModel[] AirBaseInfos
		{
			get { return this._AirBaseInfos; }
			set
			{
				if (this._AirBaseInfos != value)
				{
					this._AirBaseInfos = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(HasTransferringPlanes));
					this.RaisePropertyChanged(nameof(NeedsSupply));
					this.RaisePropertyChanged(nameof(HasFatiguedPlanes));
				}
			}
		}

		public bool? HasTransferringPlanes => this.GetPlaneStatus(slot => slot.State switch
		{
			1 => false,
			2 => true,
			_ => null,
		});

		public bool? NeedsSupply => this.GetPlaneStatus(slot =>
			slot.MaxCount > 0 && slot.Count >= 0 ? slot.Count < slot.MaxCount : null, excludeTransferring: true);

		public bool? HasFatiguedPlanes => this.GetPlaneStatus(slot => slot.Cond switch
		{
			0 or 1 => false,
			2 or 3 => true,
			_ => null,
		}, excludeTransferring: true);

		private bool? GetPlaneStatus(Func<EquipmentSlotViewModel, bool?> selector, bool excludeTransferring = false)
		{
			var statuses = this.AirBaseInfos.SelectMany(baseInfo => baseInfo.EquipmentSlots)
				.Where(slot => slot.SlotId > 0 && (!excludeTransferring || !slot.IsTransferring))
				.Select(selector)
				.ToArray();

			if (statuses.Any(status => status == true)) return true;
			if (statuses.Length == 0 || statuses.Any(status => !status.HasValue)) return null;
			return false;
		}

		#endregion

		#region ActionKind 航空隊 状態

		private int _ActionKind;

		public int ActionKind
		{
			get { return this._ActionKind; }
			set
			{
				if (this._ActionKind != value)
				{
					this._ActionKind = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region ActionKindText 航空隊 状態名

		private string _ActionKindText = string.Empty;

		public string ActionKindText
		{
			get { return this._ActionKindText; }
			set
			{
				if (this._ActionKindText != value)
				{
					this._ActionKindText = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region 表示用集計プロパティ

		private int _MaxDistance;

		/// <summary>
		/// その海域の最大行動半径
		/// </summary>
		public int MaxDistance
		{
			get { return this._MaxDistance; }
			private set
			{
				if (this._MaxDistance != value)
				{
					this._MaxDistance = value;
					this.RaisePropertyChanged();
				}
			}
		}

		private int _TotalAirPower;

		/// <summary>
		/// その海域の制空値合計（各基地の制空値を合算）
		/// </summary>
		public int TotalAirPower
		{
			get { return this._TotalAirPower; }
			private set
			{
				if (this._TotalAirPower != value)
				{
					this._TotalAirPower = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion


		public AirBaseViewModel(AirBase airBase)
		{
			this.source = airBase;

			this.UpdateProperties();

			System.ComponentModel.PropertyChangedEventHandler handler = (s, e) => this.UpdateProperties();
			airBase.PropertyChanged += handler;
			this.CompositeDisposable.Add(new DelegateDisposable(() => airBase.PropertyChanged -= handler));

			System.ComponentModel.PropertyChangedEventHandler cultureChangedHandler = (s, e) =>
			{
				if (e.PropertyName == nameof(ResourceService.Resources)) this.UpdateProperties();
			};
			ResourceService.Current.PropertyChanged += cultureChangedHandler;
			this.CompositeDisposable.Add(new DelegateDisposable(() => ResourceService.Current.PropertyChanged -= cultureChangedHandler));
		}

		private void UpdateProperties()
		{
			this.AreaId = this.source.AreaId;
			this.AreaName = this.source.AreaName;
			this.MaintenanceLevel = this.source.MaintenanceLevel;
			this.BaseCount = this.source.BaseCount;
			this.AirBaseNames = this.source.AirBaseNames;
			this.ActionKind = this.source.ActionKind;
			this.ActionKindText = AirBaseInfoViewModel.GetActionKindText(this.source.ActionKind);

			// 各基地情報を ViewModel に変換
			this.AirBaseInfos = this.source.AirBaseInfos?.Select(x => new AirBaseInfoViewModel(
				name: x.Name,
				actionKind: x.ActionKind,
				distance: x.Distance,
				equipmentSlotIds: x.EquipmentSlotIds,
				equipmentStates: x.EquipmentStates,
				equipmentSlotItemIds: x.EquipmentSlotItemIds,
				equipmentIconTypes: x.EquipmentIconTypes,
				equipmentTypes: x.EquipmentTypes,
				equipmentNames: x.EquipmentNames,
				equipmentLevels: x.EquipmentLevels,
				equipmentAlvs: x.EquipmentAlvs,
				equipmentAntiAirs: x.EquipmentAntiAirs,
				equipmentIntercepts: x.EquipmentIntercepts,
				equipmentAntibombs: x.EquipmentAntibombs,
				equipmentCounts: x.EquipmentCounts,
				equipmentConds: x.EquipmentConds,
				equipmentMaxCounts: x.EquipmentMaxCounts
			)).ToArray() ?? new AirBaseInfoViewModel[0];

			// 追加: 集計値を更新
			this.MaxDistance = this.AirBaseInfos.Length > 0 ? this.AirBaseInfos.Max(x => x.Distance) : 0;
			this.TotalAirPower = this.AirBaseInfos.Length > 0 ? this.AirBaseInfos.Sum(x => x.AirPower) : 0;
		}

		public override string ToString()
		{
			return $"{this.AreaName}（{this.BaseCount} 基地）";
		}
	}
}
