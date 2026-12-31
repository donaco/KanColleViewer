using Grabacr07.KanColleWrapper.Models;
using Grabacr07.KanColleWrapper.Models.Raw;
using System;
using System.Collections.Generic;
using System.Windows;

namespace Grabacr07.KanColleWrapper
{
	public class KanColleClient : Notifier
	{
		#region singleton

		public static KanColleClient Current { get; } = new KanColleClient();

		#endregion

		public IKanColleClientSettings Settings { get; set; } = null!;

		/// <summary>
		/// 艦これの通信をフックするプロキシを取得します。
		/// </summary>
		public KanColleProxy Proxy { get; private set; } = new KanColleProxy();

		/// <summary>
		/// ユーザーに依存しないマスター情報を取得します。
		/// </summary>
		public Master? Master { get; private set; }

		/// <summary>
		/// 母港の情報を取得します。
		/// </summary>
		public Homeport Homeport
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
		} = null!;

		#region IsStarted 変更通知プロパティ

		/// <summary>
		/// 艦これが開始されているかどうかを示す値を取得します。
		/// </summary>
		public bool IsStarted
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

		#region IsInSortie 変更通知プロパティ

		/// <summary>
		/// 艦隊が出撃中かどうかを示す値を取得します。
		/// </summary>
		public bool IsInSortie
		{
			get => field;
			internal set
			{
				if (field != value)
				{
					field = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region SortieInfo プロパティ

		/// <summary>
		/// 出撃中のマップ位置情報を取得します。
		/// </summary>
		public SortieInfo SortieInfo { get; } = new SortieInfo();

		#endregion

		#region カウンタープラグイン用

		/// <summary>
		/// 補給が行われた時に発生します。
		/// </summary>
		public event EventHandler? SupplyCompleted;

		/// <summary>
		/// 装備が破棄された時に発生します。
		/// </summary>
		public event EventHandler? ItemDestroyed;

		/// <summary>
		/// 遠征が成功した時に発生します。(api_clear_result == 1 or 2)
		/// </summary>
		public event EventHandler? MissionSucceeded;

		#endregion

		/// <summary>
		/// 戦闘結果受信時に発生します。
		/// 引数: mapId (エリアID*10+マップ番号), normalized JSON 文字列
		/// </summary>
		public event Action<int, string>? BattleResultReceived;

		/// <summary>
		/// <see cref="BattleResultReceived"/> イベントを発火します。ハンドラークラスから利用します。
		/// </summary>
		internal void RaiseBattleResultReceived(int mapId, string normalized)
		{
			this.BattleResultReceived?.Invoke(mapId, normalized);
		}

		/// <summary>
		/// <see cref="ItemDestroyed"/> イベントを発火します。ハンドラークラスから利用します。
		/// </summary>
		internal void RaiseItemDestroyed()
		{
			this.ItemDestroyed?.Invoke(this, EventArgs.Empty);
		}

		/// <summary>
		/// <see cref="SupplyCompleted"/> イベントを発火します。ハンドラークラスから利用します。
		/// </summary>
		internal void RaiseSupplyCompleted()
		{
			this.SupplyCompleted?.Invoke(this, EventArgs.Empty);
		}

		/// <summary>
		/// <see cref="MissionSucceeded"/> イベントを発火します。ハンドラークラスから利用します。
		/// </summary>
		internal void RaiseMissionSucceeded()
		{
			this.MissionSucceeded?.Invoke(this, EventArgs.Empty);
		}

		/// <summary>
		/// Homeport が未初期化の場合に生成します。UI スレッドから呼び出してください。
		/// </summary>
		internal void EnsureHomeport()
		{
			this.Homeport ??= new Homeport();
		}

		// Captured 処理を委譲するコンポーネント
		private readonly CapturedProcessor capturedProcessor;

		// 戦闘ハンドラー
		private readonly Handlers.BattleHandler battleHandler;

		// 基地航空隊ハンドラー
		private readonly Handlers.AirBaseHandler airBaseHandler;

		// 入渠ハンドラー
		private readonly Handlers.NyukyoHandler nyukyoHandler;

		// 建造ハンドラー
		private readonly Handlers.KenzoHandler kenzoHandler;

		// 編成ハンドラー
		private readonly Handlers.HenseiHandler henseiHandler;

		// 装備ハンドラー
		private readonly Handlers.SlotItemHandler slotItemHandler;

		// 艦娘装備（改装系）ハンドラー
		private readonly Handlers.KaisouHandler kaisouHandler;

		// 提督・任務・アイテム系ハンドラー
		private readonly Handlers.BasicHandler basicHandler;

		// 艦娘一覧・解体・補給系ハンドラー
		private readonly Handlers.ShipHandler shipHandler;

		// 母港・遠征系ハンドラー
		private readonly Handlers.PortHandler portHandler;

		// 出撃中の艦隊ID記録
		internal readonly HashSet<int> sortieDeckIds = [];

		// 入渠
		internal readonly HashSet<int> appliedRepairNdock = [];

		private KanColleClient()
		{
			// BattleHandler を初期化
			this.battleHandler = new Handlers.BattleHandler(this);

			// AirBaseHandler を初期化
			this.airBaseHandler = new Handlers.AirBaseHandler(this);

			// NyukyoHandler を初期化
			this.nyukyoHandler = new Handlers.NyukyoHandler(this);

			// KenzoHandler を初期化
			this.kenzoHandler = new Handlers.KenzoHandler(this);

			// HenseiHandler を初期化
			this.henseiHandler = new Handlers.HenseiHandler(this);

			// SlotItemHandler を初期化
			this.slotItemHandler = new Handlers.SlotItemHandler(this);

			// KaisouHandler を初期化
			this.kaisouHandler = new Handlers.KaisouHandler(this);

			// BasicHandler を初期化
			this.basicHandler = new Handlers.BasicHandler(this);

			// ShipHandler を初期化
			this.shipHandler = new Handlers.ShipHandler(this);

			// PortHandler を初期化
			this.portHandler = new Handlers.PortHandler(this);

			// CapturedProcessor を初期化
			this.capturedProcessor = new CapturedProcessor(
				// onInitialized
				(start2, requireInfo) =>
				{
					try
					{
						// UI スレッドで Master/Homeport/SetRequireInfo/IsStarted を設定する
						// 再読み込み時は Homeport を作り直さない（画面側の変更通知の購読が切れないようにするため）
						if (Application.Current != null)
						{
							Application.Current.Dispatcher.Invoke(() =>
							{
								this.Master = new Master(start2);
								if (!this.IsStarted) this.Homeport = new Homeport();
								this.SetRequireInfo(requireInfo);
								this.IsStarted = true;
							});
						}
						else
						{
							// UI が存在しない（テスト等）の場合は通常実行
							this.Master = new Master(start2);
							if (!this.IsStarted) this.Homeport = new Homeport();
							this.SetRequireInfo(requireInfo);
							this.IsStarted = true;
						}
					}
					catch (Exception ex) { LogError("KanColleClient.onInitialized", ex); }
				});
		}

		public void Initialize()
		{
			// Proxy はインスタンス生成時に初期化済みのため、ここでの処理は不要。
		}

		/// <summary>スペルミスのあった旧メソッド名。後方互換のため残します。</summary>
		[System.Obsolete("Initialize() を使用してください。このメソッドは将来のバージョンで削除されます。")]
		public void Initialieze() => this.Initialize();

		// SetRequireInfo の先頭に診断ログを追加（既存メソッドを置き換え）
		private void SetRequireInfo(kcsapi_require_info data)
		{
			// Homeport の更新は UI スレッドで行う（バインディング更新を確実にするため）
			if (Application.Current != null)
			{
				Application.Current.Dispatcher.Invoke(() =>
				{
					if (data.api_basic != null)
					{
						this.Homeport.UpdateAdmiral(data.api_basic);
					}
					if (data.api_slot_item != null) this.Homeport.Itemyard.Update(data.api_slot_item);
					if (data.api_useitem != null) this.Homeport.Itemyard.Update(data.api_useitem);
					if (data.api_kdock != null) this.Homeport.Dockyard.Update(data.api_kdock);
				});
			}
			else
			{
				if (data.api_basic != null)
				{
					this.Homeport.UpdateAdmiral(data.api_basic);
				}
				if (data.api_slot_item != null) this.Homeport.Itemyard.Update(data.api_slot_item);
				if (data.api_useitem != null) this.Homeport.Itemyard.Update(data.api_useitem);
				if (data.api_kdock != null) this.Homeport.Dockyard.Update(data.api_kdock);
			}
		}

		#region 各種フィード
		// 直近に処理した api_req_hensei/change の deckId を一時保持する（requestBody が来ない時用）
		internal int lastChangeDeckId = -1;

		/// <summary>戦闘関連の共有状態を保護するロックオブジェクト。</summary>
		internal readonly object BattleStateLock = new();

		/// <summary>基地航空隊関連の共有状態（AirBases）を保護するロックオブジェクト。</summary>
		internal readonly object AirBaseStateLock = new();

		/// <summary>入渠関連の共有状態（appliedRepairNdock）を保護するロックオブジェクト。</summary>
		internal readonly object NyukyoStateLock = new();

		/// <summary>編成関連の共有状態（lastChangeDeckId）を保護するロックオブジェクト。</summary>
		internal readonly object HenseiStateLock = new();

		/// <summary>装備関連の共有状態を保護するロックオブジェクト。</summary>
		internal readonly object SlotItemStateLock = new();

		/// <summary>艦娘装備系（改装系）の共有状態を保護するロックオブジェクト。</summary>
		internal readonly object KaisouStateLock = new();

		// start/next で取得した cellNo をキャッシュ（battle で使用）
		internal int cachedCellNo = 0;

		// start/next で取得した mapId (areaId*10+mapInfoNo) をキャッシュ（battleresult で使用）
		internal int cachedMapId = 0;

		// 直近に受信した battle 系 API の種別を保持 ("battle" / "ld_airbattle" / null)
		internal string? lastBattleApiType;

		// battle で解析したが表示を保留した制空情報を一時保持する
		internal AirSuperiority pendingAirResult = AirSuperiority.None;
		internal bool hasPendingAirResult = false;

		// 「次の行き先を表示する」が無効の場合、交戦形態を戦闘結果の受信まで保留する
		internal BattleEngagement? pendingEngagement;

		// goback_port のために battleresult から受け取った脱出艦・曳航艦IDを保持する
		internal int[]? pendingEscapeShipIds;
		internal int[]? pendingTowShipIds;

		#endregion

		/// <summary>
		/// ブラウザーから捕捉した HTTP 通信を外部から受け取る入口です。
		/// リファクタ: 各処理を TryHandle* 系に分割して可読性を向上
		/// </summary>
		public void ProcessCaptured(string url, string responseBody, string? requestBody = null)
		{
			// オリジン検証：正規サーバー以外からの注入を遮断する
			if (!KanColleServerOrigin.IsValid(url)) return;

			// 【一時的な計測コード】
			var isPort = url.Contains("/kcsapi/api_port/port");
			if (isPort) PortPerf.Begin(responseBody?.Length ?? 0);
			using var portPerfTotal = isPort ? PortPerf.Step("裏側の処理 合計 (ProcessCaptured)") : null;

			try
			{
				this.capturedProcessor.Process(url, responseBody);
			}
			catch (Exception ex) { LogError("ProcessCaptured/capturedProcessor", ex); }

			// api_start2/getData は CapturedProcessor が処理するのでここで PublishSession のみ発行
			try
			{
				if (url.Contains("/kcsapi/api_start2/getData") && !string.IsNullOrEmpty(responseBody))
				{
					var normalized0 = Grabacr07.KanColleWrapper.Internal.Extensions.NormalizeSvDataString(responseBody);
					this.Proxy.PublishSession("/kcsapi/api_start2/getData", string.IsNullOrEmpty(normalized0) ? responseBody : normalized0);
				}
			}
			catch (Exception ex) { LogError("ProcessCaptured/start2Publish", ex); }

			try
			{
				if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(responseBody)) return;

				// goback_port は api_data を持たない成功レスポンスのため、
				// NormalizeSvDataString が空を返してもハンドルできるよう、先に URL 判定する
				// 通常艦隊 (api_req_sortie) と 連合艦隊 (api_req_combined_battle) 両方に対応
				if (url.Contains("goback_port"))
				{
					if (TryHandleGobackPort(url)) return;
				}

				var normalized = Grabacr07.KanColleWrapper.Internal.Extensions.NormalizeSvDataString(responseBody);
				if (string.IsNullOrEmpty(normalized)) normalized = responseBody;
				var normalizedRequestBody = requestBody ?? string.Empty;

				// api_result 検証：サーバーがエラーを返したレスポンスは内部状態を変更しない
				// api_result が存在しない場合は後方互換性のため続行する
				try
				{
					// JSON でない応答（HTML/JS 等）で JToken.Parse が例外を投げるのを防ぐため、
					// 先頭文字と "api_result" の有無を先に文字列で確認してからパースする。
					var trimmed = normalized.TrimStart();
					if (trimmed.Length > 0
						&& trimmed[0] == '{'
						&& trimmed.Contains("\"api_result\""))
					{
						// 全体を解析せず、直下の api_result までだけ読む（母港のような大きいデータで高速化）
						using var reader = new Newtonsoft.Json.JsonTextReader(new System.IO.StringReader(trimmed));
						while (reader.Read())
						{
							if (reader.Depth == 1
								&& reader.TokenType == Newtonsoft.Json.JsonToken.PropertyName
								&& (string?)reader.Value == "api_result")
							{
								if (reader.Read() && int.TryParse(reader.Value?.ToString(), out var apiResult) && apiResult != 1) return;
								break;
							}
						}
					}
				}
				catch (Exception)
				{
					// JSON としてパース不能・想定外構造のレスポンスは無視してスキップ
				}

				var path = new Uri(url).AbsolutePath;
				if (path == "/kcsapi/api_get_member/record"
					|| path == "/kcsapi/api_req_sortie/battleresult"
					|| path == "/kcsapi/api_req_combined_battle/battleresult"
					|| path == "/kcsapi/api_req_battle_midnight/battleresult"
					|| path == "/kcsapi/api_req_practice/battle_result"
					|| path == "/kcsapi/api_req_mission/result"
					|| path == "/kcsapi/api_req_quest/clearitemget")
				{
					try
					{
						this.Proxy.PublishSession(path, normalized);
					}
					catch (Exception ex) { LogError("ProcessCaptured/PublishSession", ex); }
				}

				// （ProcessCaptured 内のハンドラ呼び出し群を以下に置換）
				// map/start を先に判定し、出撃フラグや該当艦隊の状態を反映します。
				if (TryHandleMapStart(url, normalizedRequestBody, normalized)) return;
				if (TryHandleBattle(url, normalized)) return;
				if (TryHandleMapNext(url, normalized)) return;
				if (TryHandleMapInfo(url, normalized)) return;
				if (TryHandleSelectEventmapRank(url, normalizedRequestBody, normalized)) return;

				// 小さな処理に分割して判定（早期 return ）
				if (TryHandlePort(url, normalized)) return;
				if (TryHandleBasic(url, normalized)) return;

				// 任務完了や個別素材/消費アイテムの更新
				if (TryHandleClearItemGet(url, normalized)) return;
				if (TryHandleDestroyItem2(url, normalized, normalizedRequestBody)) return;
				if (TryHandleDestroyShip(url, normalized, normalizedRequestBody)) return;
				if (TryHandleMarriage(url, normalized)) return;
				if (TryHandlePowerup(url, normalized, normalizedRequestBody)) return;
				if (TryHandleMaterial(url, normalized)) return;
				if (TryHandleUseItem(url, normalized)) return;

				if (TryHandleQuestList(url, normalized)) return;
				if (TryHandleShipArray(url, normalized)) return;

				// 装備系
				if (TryHandleSlotExchangeIndex(url, normalized, normalizedRequestBody)) return;
				if (TryHandleSlotDeprive(url, normalized, normalizedRequestBody)) return;
				if (TryHandleOpenExslot(url, normalized, normalizedRequestBody)) return;
				if (TryHandleSlotsetEx(url, normalized, normalizedRequestBody)) return;
				if (TryHandleShip3(url, normalized)) return;

				if (TryHandleCharge(url, normalized)) return;

				// preset_select は専用処理（※TryHandleDecks より前に配置）
				if (TryHandlePresetSelect(url, normalized)) return;

				// 艦隊名更新 は requestBody を使用して即時反映
				if (TryHandleUpdatedeckname(url, normalized, normalizedRequestBody)) return;

				// 編成情報一般（deck / deck_port / change / preset_select など）
				if (TryHandleDecks(url, normalized, normalizedRequestBody)) return;
				if (TryHandleShipDeck(url, normalized)) return;
				if (TryHandlePresetDeck(url, normalized)) return;
				if (TryHandleHenseiCombined(url, normalized)) return;
				if (TryHandleSlotItems(url, normalized)) return;
				if (TryHandleCreateItem(url, normalized, normalizedRequestBody)) return;

				// 建造系
				if (TryHandleCreateShip(url, normalized, normalizedRequestBody)) return;
				if (TryHandleKdock(url, normalized)) return;
				if (TryHandleGetShip(url, normalized)) return;

				if (TryHandleRemodelSlot(url, normalized, normalizedRequestBody)) return;
				if (TryHandleBattleResult(url, normalized)) return;
				// goback_port はここでは呼ばない（正規化前に処理済み）

				// 入渠系
				if (TryHandleNyukyoStart(url, normalized, normalizedRequestBody)) return;
				if (TryHandleNyukyoSpeedChange(url, normalized, normalizedRequestBody)) return;
				if (TryHandleNdockList(url, normalized)) return;

				// 基地航空隊
				if (TryHandleAirCorpsSupply(url, normalized, normalizedRequestBody)) return;
				if (TryHandleSetPlane(url, normalized, normalizedRequestBody)) return;
				if (TryHandleAirCorpsChangeOrSet(url, normalized, normalizedRequestBody)) return;

				if (TryHandleMissionResult(url, normalized)) return;
				if (TryHandleUpdateComment(url, normalized, normalizedRequestBody)) return;
				// 将来的なフォールバック追加箇所はここに追加
			}
			catch (Exception ex) { LogError("ProcessCaptured", ex); }
		}

		#region ProcessCaptured helpers (refactor)

		/// <summary>
		/// 例外をログに記録します。アプリを落とさないよう、再スローはしません。
		/// </summary>
		/// <param name="context">どの処理で発生したかを示す文字列（例: メソッド名や API パス）</param>
		/// <param name="ex">発生した例外</param>
		private static void LogError(string context, Exception ex)
			=> Grabacr07.KanColleWrapper.Handlers.HandlerHelper.LogError(context, ex);

		/// <summary>
		/// 出撃開始 (api_req_map/start)
		/// </summary>
		private bool TryHandleMapStart(string url, string requestBody, string normalized)
			=> this.battleHandler.TryHandleMapStart(url, requestBody, normalized);

		/// <summary>
		/// 次の海域へ進撃 (api_req_map/next)
		/// </summary>
		private bool TryHandleMapNext(string url, string normalized)
			=> this.battleHandler.TryHandleMapNext(url, normalized);

		/// <summary>
		/// 戦闘開始（各種 battle API）
		/// </summary>
		private bool TryHandleBattle(string url, string normalized)
			=> this.battleHandler.TryHandleBattle(url, normalized);

		/// <summary>
		/// 戦闘結果　BattleResult
		/// </summary>
		private bool TryHandleBattleResult(string url, string normalized)
			=> this.battleHandler.TryHandleBattleResult(url, normalized);

		/// <summary>
		/// マップ情報応答に含まれる基地航空隊情報の更新
		/// </summary>
		private bool TryHandleMapInfo(string url, string normalized)
			=> this.airBaseHandler.TryHandleMapInfo(url, normalized);

		/// <summary>
		/// イベントマップ難易度選択 (api_req_map/select_eventmap_rank)（PortHandler へ委譲）
		/// </summary>
		private bool TryHandleSelectEventmapRank(string url, string requestBody, string normalized)
			=> this.portHandler.TryHandleSelectEventmapRank(url, requestBody, normalized);

		/// <summary>
		/// 母港 (api_port/port)（PortHandler へ委譲）
		/// </summary>
		private bool TryHandlePort(string url, string normalized)
			=> this.portHandler.TryHandlePort(url, normalized);

		/// <summary>
		/// 提督情報 (api_get_member/basic)（BasicHandler へ委譲）
		/// </summary>
		private bool TryHandleBasic(string url, string normalized)
			=> this.basicHandler.TryHandleBasic(url, normalized);

		/// <summary>
		/// 任務完了 + 資源・アイテム更新（BasicHandler へ委譲）
		/// </summary>
		private bool TryHandleClearItemGet(string url, string normalized)
			=> this.basicHandler.TryHandleClearItemGet(url, normalized);

		/// <summary>
		/// 資源（BasicHandler へ委譲）
		/// </summary>
		private bool TryHandleMaterial(string url, string normalized)
			=> this.basicHandler.TryHandleMaterial(url, normalized);

		/// <summary>
		/// アイテム使用（BasicHandler へ委譲）
		/// </summary>
		private bool TryHandleUseItem(string url, string normalized)
			=> this.basicHandler.TryHandleUseItem(url, normalized);

		/// <summary>
		/// 装備廃棄（SlotItemHandler へ委譲）
		/// </summary>
		private bool TryHandleDestroyItem2(string url, string normalized, string requestBody)
			=> this.slotItemHandler.TryHandleDestroyItem2(url, normalized, requestBody);

		/// <summary>
		/// 解体
		/// </summary>
		private bool TryHandleDestroyShip(string url, string normalized, string requestBody)
			=> this.shipHandler.TryHandleDestroyShip(url, normalized, requestBody);

		/// <summary>
		/// 近代化改装（KaisouHandler へ委譲）
		/// </summary>
		private bool TryHandlePowerup(string url, string normalized, string requestBody)
			=> this.kaisouHandler.TryHandlePowerup(url, normalized, requestBody);

		/// <summary>
		/// ケッコンカッコカリ（KaisouHandler へ委譲）
		/// </summary>
		private bool TryHandleMarriage(string url, string normalized)
			=> this.kaisouHandler.TryHandleMarriage(url, normalized);

		/// <summary>
		/// 任務一覧（BasicHandler へ委譲）
		/// </summary>
		private bool TryHandleQuestList(string url, string normalized)
			=> this.basicHandler.TryHandleQuestList(url, normalized);

		/// <summary>
		/// 艦娘の情報更新
		/// </summary>
		private bool TryHandleShipArray(string url, string normalized)
			=> this.shipHandler.TryHandleShipArray(url, normalized);

		/// <summary>
		/// 改装系1（KaisouHandler へ委譲）
		/// </summary>
		private bool TryHandleShip3(string url, string normalized)
			=> this.kaisouHandler.TryHandleShip3(url, normalized);

		/// <summary>
		/// 改装系2 -装備スロット交換（KaisouHandler へ委譲）
		/// </summary>
		private bool TryHandleSlotExchangeIndex(string url, string normalized, string requestBody)
			=> this.kaisouHandler.TryHandleSlotExchangeIndex(url, normalized, requestBody);

		/// <summary>
		/// 改装系3 他艦 装備スロット解除（KaisouHandler へ委譲）
		/// </summary>
		private bool TryHandleSlotDeprive(string url, string normalized, string requestBody)
			=> this.kaisouHandler.TryHandleSlotDeprive(url, normalized, requestBody);

		/// <summary>
		/// 改装系4 拡張スロット開放（KaisouHandler へ委譲）
		/// </summary>
		private bool TryHandleOpenExslot(string url, string normalized, string requestBody)
			=> this.kaisouHandler.TryHandleOpenExslot(url, normalized, requestBody);

		/// <summary>
		/// 改装系5 拡張スロットへの装備設定（KaisouHandler へ委譲）
		/// </summary>
		private bool TryHandleSlotsetEx(string url, string normalized, string requestBody)
			=> this.kaisouHandler.TryHandleSlotsetEx(url, normalized, requestBody);

		/// <summary>
		/// 編成系1〜5・ship_deck（HenseiHandler へ委譲）
		/// </summary>
		private bool TryHandleDecks(string url, string normalized, string requestBody)
			=> this.henseiHandler.TryHandleDecks(url, normalized, requestBody);

		/// <summary>
		/// 編成系2　プリセット編成取得（HenseiHandler へ委譲）
		/// </summary>
		private bool TryHandlePresetDeck(string url, string normalized)
			=> this.henseiHandler.TryHandlePresetDeck(url, normalized);

		/// <summary>
		/// 編成系3　プリセット編成実行（HenseiHandler へ委譲）
		/// </summary>
		private bool TryHandlePresetSelect(string url, string normalized)
			=> this.henseiHandler.TryHandlePresetSelect(url, normalized);

		/// <summary>
		/// 編成系4　連合艦隊（HenseiHandler へ委譲）
		/// </summary>
		private bool TryHandleHenseiCombined(string url, string normalized)
			=> this.henseiHandler.TryHandleHenseiCombined(url, normalized);

		/// <summary>
		/// 編成系5　艦隊名の編集（HenseiHandler へ委譲）
		/// </summary>
		private bool TryHandleUpdatedeckname(string url, string normalized, string requestBody)
			=> this.henseiHandler.TryHandleUpdatedeckname(url, normalized, requestBody);

		/// <summary>
		/// ship_deck（編成系の一部・HenseiHandler へ委譲）
		/// </summary>
		private bool TryHandleShipDeck(string url, string normalized)
			=> this.henseiHandler.TryHandleShipDeck(url, normalized);


		/// <summary>
		/// 保有装備一覧の更新（SlotItemHandler へ委譲）
		/// </summary>
		private bool TryHandleSlotItems(string url, string normalized)
			=> this.slotItemHandler.TryHandleSlotItems(url, normalized);

		/// <summary>
		/// 開発（SlotItemHandler へ委譲）
		/// </summary>
		private bool TryHandleCreateItem(string url, string normalized, string requestBody)
			=> this.slotItemHandler.TryHandleCreateItem(url, normalized, requestBody);

		/// <summary>
		/// 建造系1 建造ドック ID をキャッシュ（KenzoHandler へ委譲）
		/// </summary>
		private bool TryHandleCreateShip(string url, string normalized, string requestBody)
			=> this.kenzoHandler.TryHandleCreateShip(url, normalized, requestBody);

		/// <summary>
		/// 建造系2 ドック一覧（KenzoHandler へ委譲）
		/// </summary>
		private bool TryHandleKdock(string url, string normalized)
			=> this.kenzoHandler.TryHandleKdock(url, normalized);

		/// <summary>
		/// 建造系3 艦娘の入手処理（KenzoHandler へ委譲）
		/// </summary>
		private bool TryHandleGetShip(string url, string normalized)
			=> this.kenzoHandler.TryHandleGetShip(url, normalized);

		/// <summary>
		/// 装備改修（SlotItemHandler へ委譲）
		/// </summary>
		private bool TryHandleRemodelSlot(string url, string normalized, string requestBody)
			=> this.slotItemHandler.TryHandleRemodelSlot(url, normalized, requestBody);

		/// <summary>
		/// 入渠系1 ドック一覧（NyukyoHandler へ委譲）
		/// </summary>
		private bool TryHandleNdockList(string url, string normalized)
			=> this.nyukyoHandler.TryHandleNdockList(url, normalized);

		/// <summary>
		/// 入渠系2 入渠開始（NyukyoHandler へ委譲）
		/// </summary>
		private bool TryHandleNyukyoStart(string url, string normalized, string requestBody)
			=> this.nyukyoHandler.TryHandleNyukyoStart(url, normalized, requestBody);

		/// <summary>
		/// 入渠系3 高速修復（NyukyoHandler へ委譲）
		/// </summary>
		private bool TryHandleNyukyoSpeedChange(string url, string normalized, string requestBody)
			=> this.nyukyoHandler.TryHandleNyukyoSpeedChange(url, normalized, requestBody);

		/// <summary>
		/// 補給処理
		/// </summary>
		private bool TryHandleCharge(string url, string normalized)
			=> this.shipHandler.TryHandleCharge(url, normalized);

		/// <summary>
		/// 基地航空隊のスロット変更
		/// </summary>
		private bool TryHandleSetPlane(string url, string normalized, string requestBody)
			=> this.airBaseHandler.TryHandleSetPlane(url, normalized, requestBody);

		/// <summary>
		/// 基地航空隊 名称・出撃状態の変更
		/// </summary>
		private bool TryHandleAirCorpsChangeOrSet(string url, string normalized, string requestBody)
			=> this.airBaseHandler.TryHandleAirCorpsChangeOrSet(url, normalized, requestBody);

		/// <summary>
		/// 基地航空隊 補給 (api_req_air_corps/supply)
		/// </summary>
		private bool TryHandleAirCorpsSupply(string url, string normalized, string requestBody)
			=> this.airBaseHandler.TryHandleAirCorpsSupply(url, normalized, requestBody);

		/// <summary>
		/// 遠征結果 (api_req_mission/result)（PortHandler へ委譲）
		/// </summary>
		private bool TryHandleMissionResult(string url, string normalized)
			=> this.portHandler.TryHandleMissionResult(url, normalized);

		/// <summary>
		/// goback_port：脱出艦の退避フラグを Organization に反映します。
		/// 通常艦隊 (api_req_sortie/goback_port) と
		/// 連合艦隊 (api_req_combined_battle/goback_port) 両方に対応します。
		/// 脱出情報は TryHandleBattleResult でキャッシュ済みのものを使用します。
		/// </summary>
		private bool TryHandleGobackPort(string url)
			=> this.battleHandler.TryHandleGobackPort(url);

		#endregion

		/// <summary>
		/// コメント更新 (api_req_member/updatecomment)（BasicHandler へ委譲）
		/// </summary>
		private bool TryHandleUpdateComment(string url, string normalized, string requestBody)
			=> this.basicHandler.TryHandleUpdateComment(url, normalized, requestBody);
	}
}
