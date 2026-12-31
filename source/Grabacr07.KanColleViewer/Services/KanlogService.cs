using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Grabacr07.KanColleViewer.Models;
using Grabacr07.KanColleViewer.Models.Settings;
using Grabacr07.KanColleWrapper;
using Grabacr07.KanColleWrapper.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Grabacr07.KanColleViewer.Services
{
	/// <summary>
	/// 外部サービス「艦ろぐ」(https://kanlog.info/) へドロップ情報を送信します。
	/// 艦これサーバーへは何も送信しません。受信済みの通信内容を読み取るだけです。
	/// 設定がオフの間は通信内容を受け取らないため、データを取得しません。
	/// </summary>
	public sealed class KanlogService : IDisposable
	{
		// 仮実装のため、自分の PC 上のテスト用サーバーを指定しています。
		// 運営元の了承後に "https://api.kanlog.info/drop" へ変更します。
		private const string Endpoint = "http://127.0.0.1:4010/drop";

		private const string SenderName = "KCV-DEBUG/5.3.0";

		public static KanlogService Current { get; } = new();

		private readonly object gate = new();
		private readonly IDisposable settingSubscription;
		private IDisposable? apiSubscription;
		private HttpClient? httpClient;

		// マップ ID → 選択中のイベント海域の難易度
		private readonly Dictionary<int, int> difficulties = new();
		// 今回の出撃でドロップした艦 (母港に戻るまで所持艦の一覧に反映されないため)
		private readonly List<int> droppedShipIds = new();
		private int? mapId;
		private int cellNo;
		// 現在のセルの最初の戦闘データ
		private JObject? battle;

		private KanlogService()
		{
			this.settingSubscription = NetworkSettings.Kanlog.IsEnabled.Subscribe(this.SetEnabled);
		}

		private void SetEnabled(bool isEnabled)
		{
			lock (this.gate)
			{
				if (isEnabled)
				{
					this.apiSubscription ??= KanColleClient.Current.Proxy.ApiSessionSource.Subscribe(this.HandleSession);
				}
				else
				{
					this.apiSubscription?.Dispose();
					this.apiSubscription = null;
					this.difficulties.Clear();
					this.ClearSortie();
				}
			}
		}

		private void ClearSortie()
		{
			this.droppedShipIds.Clear();
			this.mapId = null;
			this.cellNo = 0;
			this.battle = null;
		}

		private void HandleSession(ApiSession session)
		{
			try
			{
				lock (this.gate)
				{
					if (this.apiSubscription == null) return;

					var path = session.Request.PathAndQuery;
					switch (path)
					{
						case "/kcsapi/api_port/port":
							this.ClearSortie();
							break;

						case "/kcsapi/api_get_member/mapinfo":
							this.ReadMapInfo(ReadData(session));
							break;

						case "/kcsapi/api_req_map/select_eventmap_rank":
							this.ReadSelectedRank(session.Request);
							break;

						case "/kcsapi/api_req_map/start":
							this.ClearSortie();
							this.ReadCell(ReadData(session));
							break;

						case "/kcsapi/api_req_map/next":
							this.ReadCell(ReadData(session));
							break;

						case "/kcsapi/api_req_sortie/battleresult":
						case "/kcsapi/api_req_combined_battle/battleresult":
						case "/kcsapi/api_req_battle_midnight/battleresult":
							this.ReadBattleResult(ReadData(session));
							break;

						default:
							if (path.StartsWith("/kcsapi/api_req_sortie/")
								|| path.StartsWith("/kcsapi/api_req_battle_midnight/")
								|| path.StartsWith("/kcsapi/api_req_combined_battle/"))
								this.ReadBattle(session);
							break;
					}
				}
			}
			catch (Exception ex)
			{
				Trace.WriteLine($"Kanlog: 通信内容を処理できませんでした。 {ex}");
			}
		}

		private static JObject ReadData(ApiSession session)
		{
			var root = JObject.Parse(session.Response.Body);
			return root["api_data"] as JObject ?? root;
		}

		private void ReadMapInfo(JObject data)
		{
			if (data["api_map_info"] is not JArray maps) return;

			this.difficulties.Clear();
			foreach (var map in maps.OfType<JObject>())
			{
				var id = map["api_id"]?.Value<int>() ?? 0;
				var rank = (map["api_eventmap"] as JObject)?["api_selected_rank"]?.Value<int>() ?? 0;
				if (id > 0 && rank > 0) this.difficulties[id] = rank;
			}
		}

		private void ReadSelectedRank(ApiRequest request)
		{
			if (int.TryParse(request["api_maparea_id"], out var area)
				&& int.TryParse(request["api_map_no"] ?? request["api_mapinfo_no"], out var no)
				&& int.TryParse(request["api_rank"], out var rank))
			{
				this.difficulties[area * 10 + no] = rank;
			}
		}

		private void ReadCell(JObject data)
		{
			var area = data["api_maparea_id"]?.Value<int>() ?? 0;
			var no = data["api_mapinfo_no"]?.Value<int>() ?? 0;
			if (area > 0 && no > 0) this.mapId = area * 10 + no;
			this.cellNo = data["api_no"]?.Value<int>() ?? 0;
			this.battle = null;
		}

		private void ReadBattle(ApiSession session)
		{
			// 夜戦への移行時は、最初に受信した昼戦のデータを使います。
			if (this.mapId == null || this.battle != null) return;

			var data = ReadData(session);
			if (data["api_ship_ke"] is JArray) this.battle = data;
		}

		private void ReadBattleResult(JObject data)
		{
			var battleData = this.battle;
			this.battle = null;

			var shipId = data["api_get_ship"]?["api_ship_id"]?.Value<int>() ?? -1;
			try
			{
				if (battleData == null || this.mapId is not int map || this.cellNo <= 0) return;

				var drop = this.CreateDropData(map, battleData, data, shipId);
				if (drop != null) _ = this.SendAsync(new JArray(drop).ToString(Formatting.None));
			}
			finally
			{
				if (shipId > 0) this.droppedShipIds.Add(shipId);
			}
		}

		private JObject? CreateDropData(int map, JObject battleData, JObject result, int shipId)
		{
			var client = KanColleClient.Current;
			var admiral = client.Homeport?.Admiral;
			var masterShips = client.Master?.Ships;
			if (client.Homeport == null || admiral == null || masterShips == null) return null;

			var ships = client.Homeport.Organization.Ships.Values.ToArray();
			if (ships.Length == 0) return null;

			// 母港か装備が満杯だと艦娘はドロップしないため、集計を乱さないように送信しません (ドロップ ID -2 に当たる場合も含みます)。
			// 装備は余裕を持って、上限の 3 個手前から満杯とみなします。
			if (ships.Length + this.droppedShipIds.Count >= admiral.MaxShipCount
				|| client.Homeport.Itemyard.SlotItemsCount >= admiral.MaxSlotItemCount - 3)
				return null;

			// 通常海域は 1～7 です。イベント海域は難易度が分からなければ送信しません。
			var difficulty = 0;
			if (map / 10 > 10 && !this.difficulties.TryGetValue(map, out difficulty)) return null;

			var rank = result["api_win_rank"]?.Value<string>();
			if (rank is not ("S" or "A" or "B" or "C" or "D" or "E")) return null;

			var formation = (battleData["api_formation"] as JArray)?.ElementAtOrDefault(1)?.Value<int>() ?? 0;
			if (formation is not ((>= 1 and <= 6) or (>= 11 and <= 14))) return null;

			var enemies = ReadEnemyIds(battleData["api_ship_ke"]);
			if (enemies.Count == 0) return null;

			var drop = new JObject
			{
				["v"] = 1,
				["mid"] = map,
				["cno"] = this.cellNo,
				["efm"] = formation,
				["mlv"] = difficulty,
				["sid"] = shipId,
				["ocnt"] = shipId > 0 ? this.CountOwnedShips(shipId, ships, masterShips.Values) : 0,
				["rank"] = rank,
				["es1"] = enemies,
				["dt"] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
				// サーバー番号は集計に使われないため、固定値にしています。
				["srv"] = "0",
			};

			var escortEnemies = ReadEnemyIds(battleData["api_ship_ke_combined"]);
			if (escortEnemies.Count > 0) drop["es2"] = escortEnemies;

			var itemId = result["api_get_useitem"]?["api_useitem_id"]?.Value<int>() ?? 0;
			if (itemId > 0)
			{
				drop["its"] = new JArray(new JObject
				{
					["id"] = itemId,
					["ocnt"] = client.Homeport.Itemyard.GetUseItemCount((UseItemId)itemId),
				});
			}

			return drop;
		}

		private static JArray ReadEnemyIds(JToken? token)
			=> new((token as JArray)?.Select(x => x.Value<int>()).Where(id => id > 0) ?? Enumerable.Empty<int>());

		// 改装前後の艦を同じ艦として、ドロップ前の所持数を数えます。
		private int CountOwnedShips(int shipId, IEnumerable<Ship> ships, IEnumerable<ShipInfo> masterShips)
		{
			var remodels = masterShips
				.Select(x => (Before: x.Id, After: int.TryParse(x.RawData.api_aftershipid, out var after) ? after : 0))
				.Where(x => x.After > 0)
				.ToArray();

			var family = new HashSet<int> { shipId };
			bool added;
			do
			{
				added = false;
				foreach (var (before, after) in remodels)
				{
					if (family.Contains(before)) added |= family.Add(after);
					if (family.Contains(after)) added |= family.Add(before);
				}
			}
			while (added);

			return ships.Count(x => family.Contains(x.Info.Id))
				+ this.droppedShipIds.Count(family.Contains);
		}

		private async Task SendAsync(string json)
		{
			try
			{
				Debug.WriteLine($"Kanlog: 送信します。 {json}");

				using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
				{
					Content = new StringContent(json, Encoding.UTF8, new MediaTypeHeaderValue("application/json")),
				};
				request.Headers.TryAddWithoutValidation("Kc-Intake-Sender", SenderName);

				using var response = await this.GetHttpClient().SendAsync(request).ConfigureAwait(false);
				if (!response.IsSuccessStatusCode)
					Trace.WriteLine($"Kanlog: 送信に失敗しました。 HTTP {(int)response.StatusCode}");
			}
			catch (Exception ex)
			{
				Trace.WriteLine($"Kanlog: 送信に失敗しました。 {ex.Message}");
			}
		}

		private HttpClient GetHttpClient()
		{
			lock (this.gate)
			{
				if (this.httpClient != null) return this.httpClient;

				// 自分の PC 宛の通信にはプロキシを使いません。
				var handler = new Uri(Endpoint).IsLoopback
					? new HttpClientHandler { UseProxy = false }
					: Helper.GetProxyConfiguredHandler();
				handler.AllowAutoRedirect = false;

				return this.httpClient = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
			}
		}

		public void Dispose()
		{
			this.settingSubscription.Dispose();
			this.SetEnabled(false);
			this.httpClient?.Dispose();
		}
	}
}
