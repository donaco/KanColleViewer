using System;

namespace Grabacr07.KanColleWrapper.Models
{
	/// <summary>
	/// 航空戦の制空状態 api_kouku.api_stage1.api_disp_seiku
	/// </summary>
	public enum AirSuperiority
	{
		/// <summary>航空戦なし（api_kouku または api_stage1 が null）</summary>
		None = -1,

		/// <summary>航空均衡</summary>
		AirParity = 0,

		/// <summary>制空確保</summary>
		AirSupremacy = 1,

		/// <summary>航空優勢</summary>
		AirSuperior = 2,

		/// <summary>航空劣勢</summary>
		AirInferior = 3,

		/// <summary>制空喪失</summary>
		AirIncapability = 4,
	}

	/// <summary>
	/// 戦闘時の交戦形態 api_formation[2]
	/// </summary>
	public enum BattleEngagement
	{
		SameCourse = 1,
		OppositeCourse = 2,
		TAdvantage = 3,
		TDisadvantage = 4,
	}

	/// <summary>
	/// 出撃中のマップ位置情報を保持します。
	/// </summary>
	public class SortieInfo : Notifier
	{
		#region MapAreaId 変更通知プロパティ

		/// <summary>
		/// 海域 ID を取得します (例: 6)
		/// </summary>
		public int MapAreaId
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.DisplayText));
				}
			}
		}

		#endregion

		#region MapInfoNo 変更通知プロパティ

		/// <summary>
		/// マップ番号を取得します (例: 2 → 6-2)
		/// </summary>
		public int MapInfoNo
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.DisplayText));
				}
			}
		}

		#endregion

		#region CellNo 変更通知プロパティ

		/// <summary>
		/// 現在のセル番号を取得します (例: 2 → 6-2-2)
		/// </summary>
		public int? CellNo
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.DisplayText));
				}
			}
		}

		#endregion

		#region WinRank 変更通知プロパティ

		/// <summary>
		/// 戦闘結果のランクを取得します (例: "S", "A", "B" など)
		/// </summary>
		public string? WinRank
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.DisplayText));
				}
			}
		}

		#endregion

		/// <summary>
		/// 直近の戦闘結果で取得した消費アイテムの API ID を取得します。
		/// </summary>
		public int? BattleResultUseItemId
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.DisplayText));
				}
			}
		}

		#region AirResult 変更通知プロパティ

		/// <summary>
		/// 航空戦の制空状態を取得します。
		/// </summary>
		public AirSuperiority AirResult
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.DisplayText));
				}
			}
		} = AirSuperiority.None;

		#endregion

		#region Engagement 変更通知プロパティ

		/// <summary>
		/// 戦闘時の交戦形態を取得します。
		/// </summary>
		public BattleEngagement? Engagement
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.DisplayText));
				}
			}
		}

		#endregion

		#region IsActive 変更通知プロパティ

		/// <summary>
		/// 出撃中かどうかを取得します。
		/// </summary>
		public bool IsActive
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.DisplayText));
				}
			}
		}

		#endregion

		#region IsDestruction 変更通知プロパティ

		/// <summary>
		/// 防空戦が発生したかどうかを示す値を取得します。
		/// </summary>
		public bool IsDestruction
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.DisplayText));
				}
			}
		}

		#endregion

		#region IsLdAirbattle 変更通知プロパティ

		/// <summary>
		/// 航空戦マス（ld_airbattle）かどうかを示す値を取得します。
		/// </summary>
		public bool IsLdAirbattle
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.DisplayText));
				}
			}
		}

		#endregion

		/// <summary>
		/// 表示用テキストを取得します。
		/// </summary>
		public string DisplayText
		{
			get
			{
				if (!this.IsActive) return string.Empty;

				// ベーステキスト: 海域ラベル-マップ番号（例: "E1-1" や "7-4"）
				var baseText = MapCellNameProvider.FormatDisplayKey(this.MapAreaId, this.MapInfoNo);

				// セル番号がある場合のみ追加
				if (this.CellNo.HasValue)
				{
					var cellName = MapCellNameProvider.GetCellName(this.MapAreaId, this.MapInfoNo, this.CellNo.Value);
					baseText += $"-{cellName} ";

					// ボス/帰港判定を追加
					var cellInfo = MapCellNameProvider.GetCellInfo(this.MapAreaId, this.MapInfoNo, this.CellNo.Value);
					if (cellInfo != null)
					{
						if (cellInfo.IsKiko)
						{
							baseText += "[帰港]";
						}
						else if (cellInfo.IsBoss)
						{
							baseText += "[ボス]";
						}
					}
				}

				// 防空戦の表示
				if (this.IsDestruction)
				{
					baseText += "[防空]";
				}

				// 航空戦マス表示
				if (this.IsLdAirbattle)
				{
					baseText += "[航空]";
				}

				// ランクがある場合のみ追加
				if (!string.IsNullOrEmpty(this.WinRank))
				{
					baseText += $"[{this.WinRank}]";
				}

				// 航空戦結果がある場合のみ追加（None 以外）
				if (this.AirResult != AirSuperiority.None)
				{
					baseText += $"[{GetAirSuperiorityText(this.AirResult)}]";
				}

				if (this.Engagement.HasValue)
				{
					baseText += $"[{GetBattleEngagementText(this.Engagement.Value)}]";
				}

				baseText += this.BattleResultUseItemId switch
				{
					(int)UseItemId.Saury => " 🐟️",
					(int)UseItemId.Pumpkin => " 🎃",
					(int)UseItemId.SetsubunBeans => " 🥜",
					_ => string.Empty,
				};

				return baseText;
			}
		}

		/// <summary>
		/// <see cref="AirSuperiority"/> を日本語の短縮表記に変換します。
		/// </summary>
		private static string GetAirSuperiorityText(AirSuperiority value)
		{
			switch (value)
			{
				case AirSuperiority.AirParity: return "均衡";
				case AirSuperiority.AirSupremacy: return "確保";
				case AirSuperiority.AirSuperior: return "優勢";
				case AirSuperiority.AirInferior: return "劣勢";
				case AirSuperiority.AirIncapability: return "喪失";
				default: return string.Empty;
			}
		}

		private static string GetBattleEngagementText(BattleEngagement value)
		{
			switch (value)
			{
				case BattleEngagement.SameCourse: return "同航";
				case BattleEngagement.OppositeCourse: return "反航";
				case BattleEngagement.TAdvantage: return "有利";
				case BattleEngagement.TDisadvantage: return "不利";
				default: return string.Empty;
			}
		}

		/// <summary>
		/// 出撃開始時に呼び出します (api_req_map/start)
		/// start取得時は api_no を表示しません
		/// </summary>
		public void Start(int mapAreaId, int mapInfoNo, int cellNo)
		{
			this.MapAreaId = mapAreaId;
			this.MapInfoNo = mapInfoNo;
			this.CellNo = null;
			this.WinRank = null;
			this.BattleResultUseItemId = null;
			this.AirResult = AirSuperiority.None;
			this.Engagement = null;
			this.IsDestruction = false;
			this.IsLdAirbattle = false;
			this.IsActive = true;
		}

		/// <summary>
		/// 戦闘開始時に呼び出します (api_req_sortie/battle など)
		/// cellNo を表示開始し、戦闘結果・制空状態・交戦形態をクリアします
		/// </summary>
		public void EnterBattle(int cellNo)
		{
			this.CellNo = cellNo;
			this.WinRank = null;
			this.BattleResultUseItemId = null;
			this.AirResult = AirSuperiority.None;
			this.Engagement = null;
			this.IsDestruction = false;
			this.IsLdAirbattle = false;
		}

		/// <summary>
		/// 航空戦の制空状態を設定します。
		/// battle API のレスポンスから api_kouku.api_stage1.api_disp_seiku を読み取って呼び出します。
		/// </summary>
		public void SetAirResult(AirSuperiority airResult)
		{
			this.AirResult = airResult;
		}

		/// <summary>
		/// 戦闘時の交戦形態を設定します。
		/// </summary>
		public void SetEngagement(BattleEngagement engagement)
		{
			this.Engagement = engagement;
		}

		/// <summary>
		/// 戦闘結果時に呼び出します (api_req_sortie/battleresult)
		/// </summary>
		public void SetBattleResult(string winRank)
		{
			this.WinRank = winRank;
		}

		/// <summary>
		/// 次のセルへ移動時に呼び出します (api_req_map/next)
		/// </summary>
		public void Next(int cellNo)
		{
			this.CellNo = cellNo;
			this.WinRank = null;
			this.BattleResultUseItemId = null;
			this.AirResult = AirSuperiority.None;
			this.Engagement = null;
			this.IsDestruction = false;
			this.IsLdAirbattle = false;
		}

		/// <summary>
		/// 防空戦の制空状態を設定します。(api_destruction_battle)
		/// 例: "5-5 [優勢]"
		/// </summary>
		public void SetDestructionAirResult(AirSuperiority airResult)
		{
			this.CellNo = null;
			this.WinRank = null;
			this.BattleResultUseItemId = null;
			this.AirResult = airResult;
			this.IsDestruction = true;
			this.IsLdAirbattle = false;
		}

		/// <summary>
		/// 母港帰還時に呼び出します (api_port/port)
		/// </summary>
		public void Reset()
		{
			this.MapAreaId = 0;
			this.MapInfoNo = 0;
			this.CellNo = null;
			this.WinRank = null;
			this.BattleResultUseItemId = null;
			this.AirResult = AirSuperiority.None;
			this.Engagement = null;
			this.IsDestruction = false;
			this.IsLdAirbattle = false;
			this.IsActive = false;
		}
	}
}
