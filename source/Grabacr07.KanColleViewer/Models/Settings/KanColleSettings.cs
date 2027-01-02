using System;
using System.Reactive.Disposables;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Grabacr07.KanColleWrapper;
using Grabacr07.KanColleWrapper.Models;
using Kcv.Settings;

namespace Grabacr07.KanColleViewer.Models.Settings
{
	/// <summary>
	/// 艦これの動作に関連する設定を表す静的プロパティを公開します。
	/// </summary>
	public class KanColleSettings : IKanColleClientSettings, IDisposable
	{

		private readonly CompositeDisposable _subscriptions = new CompositeDisposable();
		/// <summary>
		/// 建造中の艦の名前を表示するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> CanDisplayBuildingShipName { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, true);

		/// <summary>
		/// 索敵計算に使用するロジックを識別する文字列の設定値を取得します。
		/// </summary>
		public static SerializableProperty<string> ViewRangeCalcType { get; }
			= new SerializableProperty<string>(GetKey(), Providers.Roaming, new ViewRangeType4().Id);

		/// <summary>
		/// 索敵計算に第1艦隊を含めるかどうかの設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> IsViewRangeCalcIncludeFirstFleet { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, true);

		/// <summary>
		/// 索敵計算に第2艦隊を含めるかどうかの設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> IsViewRangeCalcIncludeSecondFleet { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, true);

		/// <summary>
		/// 出撃中の大破判定時に通知するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> NotifyHeavilyDamaged { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, true);

		/// <summary>
		/// 建造完了時に通知するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> NotifyBuildingCompleted { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, false);

		/// <summary>
		/// 遠征帰投時に通知するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> NotifyExpeditionReturned { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, false);

		/// <summary>
		/// 入渠完了時に通知するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> NotifyRepairingCompleted { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, false);

		/// <summary>
		/// 入渠完了と遠征帰還の通知における、通知短縮時間 (秒) を表す設定値を取得します。
		/// </summary>
		public static SerializableProperty<int> NotificationShorteningTime { get; }
			= new SerializableProperty<int>(GetKey(), Providers.Roaming, 40);

		/// <summary>
		/// 艦隊のコンディション値が出撃可能となったときに通知するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> NotifyFleetRejuvenated { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, false);

		/// <summary>
		/// 母港給糧艦システム動作時 (野崎タイマー) に通知するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> NotifyNosakiTimer { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, false);

		/// <summary>
		/// 野崎共有タイマーの次回通知時刻 (UnixTimeMilliseconds) を保持します。
		/// 0 の場合は未設定。
		/// </summary>
		public static SerializableProperty<long> NosakiSharedNextNotifyAtUnixTimeMs { get; }
			= new SerializableProperty<long>(GetKey(), Providers.Local, 0L) { AutoSave = true };

		/// <summary>
		/// 艦隊が再出撃可能と判断する基準となるコンディション値を表す設定値を取得します。
		/// </summary>
		public static SerializableProperty<int> ReSortieCondition { get; }
			= new SerializableProperty<int>(GetKey(), Providers.Roaming, 49);

		/// <summary>
		/// 画面に表示する資材 (1 つめ) を表す設定値を取得します。
		/// </summary>
		public static SerializableProperty<string> DisplayMaterial1 { get; }
			= new SerializableProperty<string>(GetKey(), Providers.Roaming, nameof(Materials.InstantRepairMaterials));

		/// <summary>
		/// 画面に表示する資材 (2 つめ) を表す設定値を取得します。
		/// </summary>
		public static SerializableProperty<string> DisplayMaterial2 { get; }
			= new SerializableProperty<string>(GetKey(), Providers.Roaming, nameof(Materials.InstantBuildMaterials));

		/// <summary>
		/// 艦隊ステータスにおいて、旗艦が工作艦でないことを確認するかどうかを表す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> CheckFlagshipIsNotRepairShip { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, true);

		/// <summary>
		/// 艦隊の編成が変更されたときに、その艦隊を自動的に選択状態にするかどうかを表す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> AutoFleetSelectWhenShipsChanged { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, false); 

		/// <summary>
		/// 艦隊が出撃・帰投したときに、その艦隊を自動的に選択状態にするかどうかを表す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> AutoFleetSelectWhenSortie { get; } 
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, false);

		/// <summary>
		/// 大破時に母港情報とボタン部分の背景を強調するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> EmphasizeHeavilyDamagedAlert { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, true);

		/// <summary>
		/// 出撃中のマップ位置表示を表示するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> ShowSortieInfo { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, true);

		/// <summary>
		/// マップ位置の表示を、戦闘開始時ではなくセル到達時（start/next）に更新するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> ShowCellOnArrival { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, true);

		/// <summary>
		/// 航空戦マスのみ制空権の情報を表示するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> ShowAirSuperiority { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, false);

		/// <summary>
		/// 総合タブの艦隊情報に装備アイコン、燃料・弾薬ゲージを表示するかどうかを示す設定値を取得します。
		/// </summary>
		public static SerializableProperty<bool> ShowFleetEquipmentIcons { get; }
			= new SerializableProperty<bool>(GetKey(), Providers.Roaming, true);

		#region instance members

		public event PropertyChangedEventHandler? PropertyChanged;

		public KanColleSettings()
		{
			_subscriptions.Add(NotificationShorteningTime.Subscribe(_ => this.RaisePropertyChanged(nameof(NotificationShorteningTime))));
			_subscriptions.Add(ReSortieCondition.Subscribe(_ => this.RaisePropertyChanged(nameof(ReSortieCondition))));
			_subscriptions.Add(ViewRangeCalcType.Subscribe(_ => this.RaisePropertyChanged(nameof(ViewRangeCalcType))));
			_subscriptions.Add(IsViewRangeCalcIncludeFirstFleet.Subscribe(_ => this.RaisePropertyChanged(nameof(IsViewRangeCalcIncludeFirstFleet))));
			_subscriptions.Add(IsViewRangeCalcIncludeSecondFleet.Subscribe(_ => this.RaisePropertyChanged(nameof(IsViewRangeCalcIncludeSecondFleet))));
		}

		public void Dispose()
		{
			_subscriptions.Dispose();
		}

		protected void RaisePropertyChanged([CallerMemberName] string? propertyName = null)
		{
			this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		}

		#endregion

		#region IKanColleClientSettings members

		int IKanColleClientSettings.NotificationShorteningTime => NotificationShorteningTime.Value;

		int IKanColleClientSettings.ReSortieCondition => ReSortieCondition.Value;

		string IKanColleClientSettings.ViewRangeCalcType => ViewRangeCalcType.Value;

		bool IKanColleClientSettings.IsViewRangeCalcIncludeFirstFleet => IsViewRangeCalcIncludeFirstFleet.Value;

		bool IKanColleClientSettings.IsViewRangeCalcIncludeSecondFleet => IsViewRangeCalcIncludeSecondFleet.Value;

		bool IKanColleClientSettings.CheckFlagshipIsRepairShip => CheckFlagshipIsNotRepairShip.Value;

		bool IKanColleClientSettings.ShowCellOnArrival => ShowCellOnArrival.Value;

		bool IKanColleClientSettings.ShowAirSuperiority => ShowAirSuperiority.Value;

		// 追加: インターフェイスのインスタンス プロパティを明示的に実装
		bool IKanColleClientSettings.ShowSortieInfo => ShowSortieInfo.Value;

		#endregion


		private static string GetKey([CallerMemberName] string propertyName = "")
		{
			return nameof(KanColleSettings) + "." + propertyName;
		}
	}
}
