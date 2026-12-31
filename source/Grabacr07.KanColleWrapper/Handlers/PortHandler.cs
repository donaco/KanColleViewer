using Grabacr07.KanColleWrapper.Models;
using Grabacr07.KanColleWrapper.Models.Raw;
using System;
using System.Linq;

namespace Grabacr07.KanColleWrapper.Handlers
{
	/// <summary>
	/// 母港・遠征・イベント難易度選択に関する API を処理するハンドラーです。
	/// </summary>
	internal class PortHandler
	{
		private readonly KanColleClient client;

		public PortHandler(KanColleClient client)
		{
			this.client = client;
		}

		/// <summary>
		/// イベントマップ難易度選択 (api_req_map/select_eventmap_rank)
		/// </summary>
		public bool TryHandleSelectEventmapRank(string url, string requestBody, string normalized)
		{
			if (!url.Contains("/kcsapi/api_req_map/select_eventmap_rank")) return false;

			this.client.Proxy.PublishSession(
				"/kcsapi/api_req_map/select_eventmap_rank",
				normalized,
				HandlerHelper.ParseRequestBody(requestBody));

			return true;
		}

		/// <summary>
		/// 母港 (api_port/port)
		/// </summary>
		public bool TryHandlePort(string url, string normalized)
		{
			if (!url.Contains("/kcsapi/api_port/port")) return false;

			try
			{
				kcsapi_port? port;
				bool deserialized;
				using (PortPerf.Step("データ解析 (裏側)"))
					deserialized = ApiDataDeserializer.TryDeserializeApiData(normalized, out port);

				if (deserialized && port != null)
				{
					PortPerf.Add($"艦娘 {port.api_ship?.Length ?? 0} 隻");
					HandlerHelper.RunOnUi(() =>
					{
						using var uiTotal = PortPerf.Step("画面スレッドの反映 合計");
						PortPerf.Add("表示中の画面: " + string.Join(", ", System.Windows.Application.Current?.Windows
							.Cast<System.Windows.Window>().Where(w => w.IsVisible).Select(w => w.GetType().Name) ?? []));
						try
						{
							// Homeport が未初期化の場合は安全に作成する
							try
							{
								this.client.EnsureHomeport();
							}
							catch (Exception)
							{
								// 初期化に失敗したら以降の処理をスキップ
								return;
							}
							if (this.client.Homeport == null) return;

							using (PortPerf.Step("提督情報"))
								if (port.api_basic != null) this.client.Homeport.UpdateAdmiral(port.api_basic);
							using (PortPerf.Step("艦娘一覧"))
								if (port.api_ship != null) this.client.Homeport.Organization.Update(port.api_ship);
							using (PortPerf.Step("入渠"))
								if (port.api_ndock != null) this.client.Homeport.Repairyard.Update(port.api_ndock);
							using (PortPerf.Step("艦隊"))
								if (port.api_deck_port != null) this.client.Homeport.Organization.Update(port.api_deck_port);

							using (PortPerf.Step("連合艦隊"))
								this.client.Homeport.Organization.Combined = port.api_combined_flag != 0;

							using (PortPerf.Step("資材・アイテム"))
							{
								if (port.api_material != null) this.client.Homeport.Materials.Update(port.api_material);
								if (port.api_useitem != null) this.client.Homeport.Itemyard.Update(port.api_useitem);
							}

							// 艦隊の更新後の状態を艦娘一覧へ反映させるため、艦娘の変更だけを再通知する。
							// Fleets まで再通知すると艦隊の画面がすべて作り直され、カクつきの原因になる。
							try
							{
								using (PortPerf.Step("艦娘一覧の再通知"))
									this.client.Homeport?.Organization?.RaiseShipsChanged();
							}
							catch (Exception)
							{
							}

							// 各艦隊を明示的に再計算・再通知して UI を確実に更新
							try
							{
								var org = this.client.Homeport?.Organization;
								if (org != null)
								{
									using var fleetStep = PortPerf.Step("艦隊の再計算と再通知");
									foreach (var f in org.Fleets.Values)
									{
										try
										{
											f.State.Calculate();
											f.State.Update();
											f.RaiseShipsUpdated();
										}
										catch (Exception ex) { HandlerHelper.LogError("TryHandlePort", ex); }
									}
								}
							}
							catch (Exception)
							{
							}
						}
						catch (Exception)
						{
						}

						// 出撃していたデッキを復帰させる処理とグローバル出撃フラグ更新
						try
						{
							var org = this.client.Homeport?.Organization;
							if (org != null)
							{
								// lock 内で sortieDeckIds を読み取り、returning をローカルにコピー
								int[] returning;
								lock (this.client.BattleStateLock)
									returning = this.client.sortieDeckIds.Intersect(org.Fleets.Keys).ToArray();

								if (returning.Length > 0)
								{
									try
									{
										// 脱出フラグのクリアや全艦 Situation のリセットも含めて一括処理
										// (Homing は lock 外で実行してデッドロックを避ける)
										org.Homing();
									}
									catch (Exception ex) { HandlerHelper.LogError("TryHandlePort", ex); }

									lock (this.client.BattleStateLock)
									{
										foreach (var returningDeckId in returning)
											this.client.sortieDeckIds.Remove(returningDeckId);
									}
								}

								bool isInSortie;
								lock (this.client.BattleStateLock)
									isInSortie = this.client.sortieDeckIds.Count > 0;
								this.client.IsInSortie = isInSortie;
							}
						}
						catch (Exception)
						{
						}

						// SortieInfo をリセット
						try
						{
							this.client.SortieInfo.Reset();
							// 母港に戻ったら pending は破棄
							lock (this.client.BattleStateLock)
							{
								this.client.hasPendingAirResult = false;
								this.client.pendingAirResult = AirSuperiority.None;
								this.client.pendingEngagement = null;
							}
						}
						catch (Exception ex) { HandlerHelper.LogError("TryHandlePort", ex); }
					});
				}
				else
				{
					// 解析失敗でも true を返してハンドリング済みとする（既存ハンドラと同様の挙動）
				}
			}
			catch (Exception)
			{
			}

			using (PortPerf.Step("戦果記録などへの通知 (裏側)"))
				this.client.Proxy.PublishSession("/kcsapi/api_port/port", normalized);
			return true;
		}

		/// <summary>
		/// 遠征結果 (api_req_mission/result)
		/// </summary>
		public bool TryHandleMissionResult(string url, string normalized)
		{
			if (!url.Contains("/kcsapi/api_req_mission/result")) return false;

			try
			{
				if (ApiDataDeserializer.TryDeserializeApiData<kcsapi_mission_result>(normalized, out var result))
				{
					// api_clear_result: 0=失敗, 1=成功, 2=大成功
					if (result.api_clear_result == 1 || result.api_clear_result == 2)
					{
						HandlerHelper.RunOnUi(() =>
						{
							try { this.client.RaiseMissionSucceeded(); } catch { }
						});
					}
				}
			}
			catch (Exception ex) { HandlerHelper.LogError("TryHandleMissionResult", ex); }

			return true;
		}
	}
}
