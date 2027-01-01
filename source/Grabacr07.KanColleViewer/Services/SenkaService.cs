using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Text.Json;
using System.Windows;
using Grabacr07.KanColleViewer.Composition;
using Grabacr07.KanColleWrapper;
using Newtonsoft.Json.Linq;

namespace Grabacr07.KanColleViewer.Services
{
	public sealed class SenkaService : IDisposable
	{
		public static SenkaService Current { get; } = new();

		private static readonly TimeZoneInfo JapanTime = TimeZoneInfo.FindSystemTimeZoneById("Tokyo Standard Time");
		private readonly object gate = new();
		private readonly IDisposable subscription;
		private List<SenkaEvent> events = new();
		private List<SenkaDataPoint> importedSeries = new();
		private string? memberId;
		private int? lastAdmiralExperience;
		private long pendingBattleExperience;
		private int recordMismatchStreak;
		private int? recordMismatchExperience;
		private bool failed;
		private bool warnedBeforePort;
		private bool warnedInvalidApi;

		public event EventHandler? SenkaChanged;

		public long? CurrentSenka => CurrentSenkaExact is double value ? (long)Math.Truncate(value) : null;

		public double? CurrentSenkaExact
		{
			get
			{
				lock (gate)
				{
					if (memberId == null || failed) return null;
					return CalculateCurrentSenka(DateTimeOffset.UtcNow);
				}
			}
		}

		private SenkaService()
		{
			subscription = KanColleClient.Current.Proxy.ApiSessionSource
				.Where(session => IsObservedPath(session.Request.PathAndQuery))
				.Subscribe(HandleSession);
		}

		private static bool IsObservedPath(string path) =>
			path == "/kcsapi/api_port/port"
			|| path == "/kcsapi/api_get_member/record"
			|| path == "/kcsapi/api_req_map/next"
			|| path == "/kcsapi/api_req_sortie/battleresult"
			|| path == "/kcsapi/api_req_combined_battle/battleresult"
			|| path == "/kcsapi/api_req_battle_midnight/battleresult"
			|| path == "/kcsapi/api_req_practice/battle_result"
			|| path == "/kcsapi/api_req_mission/result"
			|| path == "/kcsapi/api_req_quest/clearitemget";

		public IReadOnlyList<SenkaDataPoint> GetSenkaSeries(DateTimeOffset now, TimeSpan period)
		{
			lock (gate)
			{
				if (memberId == null || failed) return Array.Empty<SenkaDataPoint>();
				var series = SenkaCalculator.CreateSeries(events.ToArray(), now, period);
				return MergeImportedSenkaSeries(series, now, period);
			}
		}

		public bool ImportSenkaSeries(IReadOnlyList<SenkaDataPoint> series)
		{
			var imported = series.OrderBy(point => point.Time).ToList();
			if (imported.Any(point => !IsValidSenkaPoint(point)))
				throw new InvalidDataException("インポートされた戦果データの形式が不正です。");
			if (imported.Count == 0) return true;

			lock (gate)
			{
				if (failed || memberId == null) return false;
				importedSeries = imported;
				RunHistoryOperation(Save, "保存");
			}

			SenkaChanged?.Invoke(this, EventArgs.Empty);
			return true;
		}

		private double CalculateCurrentSenka(DateTimeOffset now)
		{
			if (importedSeries.Count > 0 && now.LocalDateTime <= importedSeries[^1].Time)
			{
				var importedPoint = importedSeries.LastOrDefault(point => new DateTimeOffset(point.Time) <= now);
				if (importedPoint != null) return importedPoint.Value;
			}

			var current = SenkaCalculator.CalculateCurrent(events, now);
			return importedSeries.Count > 0 && now.LocalDateTime > importedSeries[^1].Time
				? current + GetImportedSenkaOffset()
				: current;
		}

		private IReadOnlyList<SenkaDataPoint> MergeImportedSenkaSeries(
			IReadOnlyList<SenkaDataPoint> currentSeries, DateTimeOffset now, TimeSpan period)
		{
			if (importedSeries.Count == 0) return currentSeries;

			var firstImportedTime = importedSeries[0].Time;
			var lastImportedTime = importedSeries[^1].Time;
			var offset = now.LocalDateTime > lastImportedTime ? GetImportedSenkaOffset() : 0;
			var merged = currentSeries
				.Where(point => point.Time < firstImportedTime || point.Time > lastImportedTime)
				.Select(point => point.Time > lastImportedTime
					? new SenkaDataPoint(point.Time, point.Value + offset)
					: point)
				.ToList();

			var start = now.LocalDateTime - period;
			var firstVisible = importedSeries.FindIndex(point => point.Time >= start);
			if (firstVisible < 0) firstVisible = importedSeries.Count;
			if (firstVisible > 0) firstVisible--;
			for (var i = firstVisible; i < importedSeries.Count && importedSeries[i].Time <= now.LocalDateTime; i++)
				merged.Add(importedSeries[i]);

			return merged.OrderBy(point => point.Time).ToArray();
		}

		private double GetImportedSenkaOffset()
		{
			var lastImportedPoint = importedSeries[^1];
			return lastImportedPoint.Value
				- SenkaCalculator.CalculateCurrent(events, new DateTimeOffset(lastImportedPoint.Time));
		}

		private static bool IsValidSenkaPoint(SenkaDataPoint point)
		{
			if (point.Time == default || !double.IsFinite(point.Value) || point.Value < 0) return false;
			try
			{
				_ = new DateTimeOffset(point.Time);
				return true;
			}
			catch (ArgumentException)
			{
				return false;
			}
		}

		public bool SetCurrentSenka(int value)
		{
			if (value < 0 || value > 9999) throw new ArgumentOutOfRangeException(nameof(value));

			string? unavailableMessage = null;
			try
			{
				lock (gate)
				{
					if (failed)
						unavailableMessage = "戦果の記録が停止しているため、修正できません。アプリを再起動してください。";
					else if (memberId == null)
						unavailableMessage = "提督情報を取得していないため、修正できません。母港を表示してください。";
					else
					{
						foreach (var entry in events.Where(e => e.Kind == SenkaEventKind.PendingOtherExperience))
							entry.Kind = SenkaEventKind.OtherExperience;
						var correctionTime = DateTimeOffset.UtcNow;
						events.Add(new SenkaEvent { Time = correctionTime, Kind = SenkaEventKind.ManualCorrection, Value = value });
						if (importedSeries.Count > 0)
						{
							var correctionPoint = new SenkaDataPoint(correctionTime.LocalDateTime, value);
							importedSeries.RemoveAll(point => point.Time >= correctionPoint.Time);
							importedSeries.Add(correctionPoint);
						}
						RunHistoryOperation(Save, "保存");
					}
				}
			}
			catch (SenkaHistoryException ex)
			{
				Trace.WriteLine($"Senka: 戦果履歴の処理エラーにより記録を停止しました。 {ex}");
				ShowErrorDialog("戦果の記録を停止しました", $"戦果履歴の{ex.Operation}に失敗したため、記録を停止しました。\nアプリを再起動してください。\n\n{ex.InnerException?.Message}");
				SenkaChanged?.Invoke(this, EventArgs.Empty);
				return false;
			}

			if (unavailableMessage != null)
			{
				ShowErrorDialog("戦果を修正できません", unavailableMessage);
				return false;
			}

			SenkaChanged?.Invoke(this, EventArgs.Empty);
			return true;
		}

		// port の応答は大きいため、戦果の記録に使う api_result と api_basic だけを取り出す (メモリ確保を減らす)。
		private static JObject ParsePortSummary(string body)
		{
			using var document = JsonDocument.Parse(body);
			var source = document.RootElement;
			var root = new JObject();
			if (source.TryGetProperty("api_result", out var result))
				root["api_result"] = JToken.Parse(result.GetRawText());
			if (source.TryGetProperty("api_data", out var data) && data.ValueKind == JsonValueKind.Object)
			{
				var summary = new JObject();
				if (data.TryGetProperty("api_basic", out var basic))
					summary["api_basic"] = JToken.Parse(basic.GetRawText());
				root["api_data"] = summary;
			}
			return root;
		}

		private void HandleSession(ApiSession session)
		{
			var changed = false;
			var stateChanged = false;
			var notifyBeforePort = false;
			lock (gate)
			{
				if (failed) return;
			}
			try
			{
				var root = session.Request.PathAndQuery == "/kcsapi/api_port/port"
					? ParsePortSummary(session.Response.Body)
					: JObject.Parse(session.Response.Body);
				if (root["api_result"]?.Type == JTokenType.Integer && root["api_result"]?.Value<int>() != 1)
					return;
				var data = root["api_data"] as JObject ?? throw new InvalidDataException("api_data がありません。");
				lock (gate)
				{
					if (failed) return;
					var now = DateTimeOffset.UtcNow;
					if (session.Request.PathAndQuery == "/kcsapi/api_port/port")
					{
						var basic = data["api_basic"] as JObject ?? throw new InvalidDataException("提督情報がありません。");
						var id = basic["api_member_id"]?.ToString();
						if (string.IsNullOrEmpty(id) || id.Any(c => c < '0' || c > '9'))
							throw new InvalidDataException("提督 ID が不正です。");
						var experience = ReadNonNegativeInt(basic["api_experience"], "api_experience");
						if (memberId != id)
						{
							RunHistoryOperation(() => Load(id), "読み込み");
							changed = true;
						}

						// 経験値の差分確認・補正は api_get_member/record に一本化し、
						// 頻回に受信する port では提督 ID の初期化のみ行う（動作の重さを避けるため）。
						if (!lastAdmiralExperience.HasValue)
						{
							lastAdmiralExperience = experience;
							pendingBattleExperience = 0;
							RunHistoryOperation(Save, "保存");
							changed = true;
						}
					}
					else
					{
						if (memberId == null)
						{
							if (!warnedBeforePort)
							{
								warnedBeforePort = true;
								notifyBeforePort = true;
							}
							return;
						}

						var path = session.Request.PathAndQuery;
						if (path == "/kcsapi/api_get_member/record")
						{
							var id = data["api_member_id"]?.ToString();
							if (string.IsNullOrEmpty(id) || id != memberId)
								throw new InvalidDataException("提督 ID が一致しません。");
							var experienceArray = data["api_experience"] as JArray
								?? throw new InvalidDataException("api_experience がありません。");
							if (experienceArray.Count == 0)
								throw new InvalidDataException("api_experience が空です。");
							var experience = ReadNonNegativeInt(experienceArray[0], "api_experience[0]");

							var gained = lastAdmiralExperience.HasValue
								? (long)experience - lastAdmiralExperience.Value : 0;
							if (lastAdmiralExperience.HasValue && gained < pendingBattleExperience)
							{
								// 同じ経験値で 2 回連続して矛盾を確認した場合に再同期する。
								if (recordMismatchStreak == 0 || recordMismatchExperience != experience)
								{
									recordMismatchStreak = 1;
									recordMismatchExperience = experience;
									stateChanged = true;
									Trace.WriteLine("Senka: record の提督経験値が、未確定の戦果経験値を下回りました。次回の record を待って再確認します。");
								}
								else
								{
									Trace.WriteLine("Senka: record の経験値が連続して不整合だったため、サーバー値に合わせて再同期します。");
									lastAdmiralExperience = experience;
									pendingBattleExperience = 0;
									recordMismatchStreak = 0;
									recordMismatchExperience = null;
									changed = true;
									AppNotificationService.Show("戦果の記録について", "戦果集計にズレが生じたため、提督経験値をサーバーの値に合わせて再同期しました。", () => { }, ex => Trace.WriteLine(ex));
								}
								// この回の record は確定値を保留しているため、通常戦果への反映は行わない。
							}
							else
							{
								if (recordMismatchStreak != 0)
								{
									recordMismatchStreak = 0;
									recordMismatchExperience = null;
									stateChanged = true;
								}

								var pendingEntries = events.Where(e => e.Kind == SenkaEventKind.PendingOtherExperience).ToArray();
								var pendingExperience = pendingEntries.Sum(e => e.Value);
								var externalExperience = lastAdmiralExperience.HasValue ? gained - pendingBattleExperience : 0;
								if (pendingExperience > 0)
								{
									// PendingOtherExperience は、外部プレイや記録の遅延が発生した際に一時的に保存される
									// "通常戦果に含めないが、年間の繰り越しには影響する経験値" を表す状態で、
									// record 取得時に通常戦果の補正として昇格させる。
									foreach (var entry in pendingEntries)
										entry.Kind = SenkaEventKind.OtherExperience;
									events.Add(new SenkaEvent { Time = now, Kind = SenkaEventKind.NormalExperienceCorrection, Value = pendingExperience });
									changed = true;
								}
								if (externalExperience > 0)
								{
									events.Add(new SenkaEvent { Time = now, Kind = SenkaEventKind.BattleExperience, Value = externalExperience });
									changed = true;
								}
								if (lastAdmiralExperience != experience || pendingBattleExperience != 0)
								{
									lastAdmiralExperience = experience;
									pendingBattleExperience = 0;
									changed = true;
								}
							}
						}
						else if (path.EndsWith("/battleresult", StringComparison.Ordinal)
							|| path == "/kcsapi/api_req_practice/battle_result"
							|| path == "/kcsapi/api_req_mission/result")
						{
							var exp = ReadNonNegativeInt(data["api_get_exp"], "api_get_exp");
							var exmapToken = data["api_get_exmap_rate"];
							int? exmap = exmapToken == null || exmapToken.Type == JTokenType.Null
								? null : ReadExmapRate(exmapToken);
							events.Add(new SenkaEvent { Time = now, Kind = SenkaEventKind.BattleExperience, Value = exp });
							if (exmap.HasValue)
								events.Add(new SenkaEvent { Time = now, Kind = SenkaEventKind.ExtraOperation, Value = exmap.Value });
							pendingBattleExperience += exp;
							changed = true;
						}
						else if (path == "/kcsapi/api_req_map/next" && data["api_get_eo_rate"] != null)
						{
							var eo = ReadNonNegativeInt(data["api_get_eo_rate"], "api_get_eo_rate");
							events.Add(new SenkaEvent { Time = now, Kind = SenkaEventKind.ExtraOperation, Value = eo });
							changed = true;
						}
						else if (path == "/kcsapi/api_req_quest/clearitemget")
						{
							var bonuses = data["api_bounus"] ?? data["api_bonus"];
							if (bonuses != null && bonuses.Type != JTokenType.Array)
								throw new InvalidDataException("任務報酬の形式が不正です。");
							if (bonuses is JArray array)
							{
								long total = 0;
								foreach (var bonus in array)
								{
									if (bonus["api_type"]?.Value<int>() == 18)
										total += ReadNonNegativeInt(bonus["api_count"], "api_count");
								}
								if (total > 0)
								{
									events.Add(new SenkaEvent { Time = now, Kind = SenkaEventKind.Special, Value = total });
									changed = true;
								}
							}
						}
						if (changed || stateChanged) RunHistoryOperation(Save, "保存");
					}
				}
			}
			catch (SenkaHistoryException ex)
			{
				Trace.WriteLine($"Senka: 戦果履歴の処理エラーにより記録を停止しました。 {ex}");
				ShowErrorDialog("戦果の記録を停止しました", $"戦果履歴の{ex.Operation}に失敗したため、記録を停止しました。\nアプリを再起動してください。\n\n{ex.InnerException?.Message}");
				changed = true;
			}
			catch (Exception ex) when (ex is InvalidDataException || ex is Newtonsoft.Json.JsonException || ex is System.Text.Json.JsonException
				|| ex is FormatException || ex is InvalidOperationException || ex is OverflowException || ex is ArgumentException)
			{
				var notify = false;
				lock (gate)
				{
					if (!failed && !warnedInvalidApi)
					{
						warnedInvalidApi = true;
						notify = true;
					}
				}
				Trace.WriteLine($"Senka: 不正な API レスポンスをスキップしました ({session.Request.PathAndQuery})。 {ex}");
				if (notify)
					ShowErrorDialog("戦果の記録について", $"API の解析に失敗したため、一部の戦果を記録できませんでした。記録は続行しますが、表示値に不足が生じる可能性があります。\n\n対象: {session.Request.PathAndQuery}\n理由: {ex.Message}");
			}
			finally
			{
				if (notifyBeforePort)
				{
					Trace.WriteLine("Senka: 最初の port レスポンスより前に受信したイベントをスキップしました。");
					AppNotificationService.Show("戦果の記録について", "提督情報を取得する前の戦果は記録できません。母港を表示してください。", () => { }, ex => Trace.WriteLine(ex));
				}
			}
			if (changed) SenkaChanged?.Invoke(this, EventArgs.Empty);
		}

		private void RunHistoryOperation(Action operation, string description)
		{
			try
			{
				operation();
			}
			catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException
				|| ex is JsonException || ex is InvalidOperationException || ex is ArgumentException
				|| ex is FormatException || ex is OverflowException || ex is NotSupportedException
				|| ex is System.Security.SecurityException)
			{
				failed = true;
				throw new SenkaHistoryException(description, ex);
			}
		}

		private static void ShowErrorDialog(string title, string message)
		{
			Application.Current.Dispatcher.BeginInvoke(new Action(() =>
			{
				var application = Application.Current;
				var owner = application.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive)
					?? (application.MainWindow?.IsVisible == true ? application.MainWindow : null);
				if (owner != null)
					MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
				else
					MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
			}));
		}

		private sealed class SenkaHistoryException : Exception
		{
			public string Operation { get; }

			public SenkaHistoryException(string operation, Exception innerException)
				: base($"戦果履歴の{operation}に失敗しました。", innerException)
			{
				Operation = operation;
			}
		}

		private static int ReadNonNegativeInt(JToken? token, string name)
		{
			if (token == null || token.Type != JTokenType.Integer)
				throw new InvalidDataException($"{name} が不正です。");
			var value = token.Value<int>();
			if (value < 0) throw new InvalidDataException($"{name} が負数です。");
			return value;
		}

		private static int ReadExmapRate(JToken token)
		{
			if (token.Type == JTokenType.Integer)
				return ReadNonNegativeInt(token, "api_get_exmap_rate");
			if (token.Type == JTokenType.String && int.TryParse(token.Value<string>(), NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value >= 0)
				return value;
			throw new InvalidDataException("api_get_exmap_rate が不正です。");
		}

		private static string DataDirectoryPath => Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"grabacr.net", "KanColleViewer");

		private static string FilePath(string id) => Path.Combine(DataDirectoryPath, $"senka-{id}.json");

		private void Load(string id)
		{
			var path = FilePath(id);
			var state = File.Exists(path)
				? JsonSerializer.Deserialize<SenkaState>(File.ReadAllText(path)) ?? throw new InvalidDataException("戦果履歴が空です。")
				: new SenkaState();
			if (state.Events == null || state.PendingBattleExperience < 0 || state.LastAdmiralExperience < 0
				|| state.ImportedSeries == null || state.ImportedSeries.Any(point => !IsValidSenkaPoint(point))
				|| state.ImportedSeries.Zip(state.ImportedSeries.Skip(1), (a, b) => a.Time > b.Time).Any(outOfOrder => outOfOrder)
				|| (state.RecordMismatchStreak != 0 && state.RecordMismatchStreak != 1)
				|| (state.RecordMismatchStreak == 0) != (state.RecordMismatchExperience == null)
				|| state.RecordMismatchExperience < 0
				|| (state.RecordMismatchStreak != 0 && !state.LastAdmiralExperience.HasValue)
				|| state.Events.Any(e => e == null || e.Value < 0 || !Enum.IsDefined(e.Kind) || e.Time == default)
				|| state.Events.Zip(state.Events.Skip(1), (a, b) => a.Time > b.Time).Any(outOfOrder => outOfOrder))
				throw new InvalidDataException("戦果履歴の形式が不正です。");
			events = state.Events;
			importedSeries = state.ImportedSeries;
			lastAdmiralExperience = state.LastAdmiralExperience;
			pendingBattleExperience = state.PendingBattleExperience;
			recordMismatchStreak = state.RecordMismatchStreak;
			recordMismatchExperience = state.RecordMismatchExperience;
			memberId = id;
			warnedBeforePort = false;
		}

		private void Save()
		{
			Directory.CreateDirectory(DataDirectoryPath);
			var path = FilePath(memberId!);
			var temporary = Path.Combine(DataDirectoryPath, Path.GetRandomFileName());
			try
			{
				var state = new SenkaState
				{
					Events = events,
					ImportedSeries = importedSeries,
					LastAdmiralExperience = lastAdmiralExperience,
					PendingBattleExperience = pendingBattleExperience,
					RecordMismatchStreak = recordMismatchStreak,
					RecordMismatchExperience = recordMismatchExperience,
				};
				using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
				{
					JsonSerializer.Serialize(stream, state);
					stream.Flush(true);
				}
				File.Move(temporary, path, true);
			}
			finally
			{
				if (File.Exists(temporary)) File.Delete(temporary);
			}
		}

		public void Dispose() => subscription.Dispose();

		internal static DateTime ToJapanTime(DateTimeOffset time) => TimeZoneInfo.ConvertTime(time, JapanTime).DateTime;

		internal static DateTime OperationMonth(DateTime japanTime, int cutoffHour)
		{
			var month = new DateTime(japanTime.Year, japanTime.Month, 1);
			return japanTime >= month.AddMonths(1).AddDays(-1).AddHours(cutoffHour) ? month.AddMonths(1) : month;
		}

		// 既存のシリアライズ済み値と衝突させないよう、既存メンバーの番号は維持したまま
		// 末尾に追加する。これらは履歴の後方互換性を保つためのイベント種別である。
		public enum SenkaEventKind { BattleExperience, ExtraOperation, Special, OtherExperience, ManualCorrection, PendingOtherExperience, NormalExperienceCorrection }

		public sealed class SenkaEvent
		{
			public DateTimeOffset Time { get; set; }
			public SenkaEventKind Kind { get; set; }
			public long Value { get; set; }
		}

		public sealed class SenkaState
		{
			public List<SenkaEvent> Events { get; set; } = new();
			public List<SenkaDataPoint> ImportedSeries { get; set; } = new();
			public int? LastAdmiralExperience { get; set; }
			public long PendingBattleExperience { get; set; }
			public int RecordMismatchStreak { get; set; }
			public int? RecordMismatchExperience { get; set; }
		}

		private static class SenkaCalculator
		{
			public static double CalculateCurrent(IEnumerable<SenkaEvent> history, DateTimeOffset now)
			{
				var series = CreateSeries(history, now, TimeSpan.Zero);
				return series.Count == 0 ? 0 : series[^1].Value;
			}

			public static IReadOnlyList<SenkaDataPoint> CreateSeries(IEnumerable<SenkaEvent> history, DateTimeOffset now, TimeSpan period)
			{
				var entries = history.Where(e => e.Time <= now).OrderBy(e => e.Time).ToArray();
				if (entries.Length == 0) return Array.Empty<SenkaDataPoint>();

				var normal = new Dictionary<DateTime, double>();
				var special = new Dictionary<DateTime, long>();
				var experience = new Dictionary<int, long>();
				var points = new List<SenkaDataPoint>();
				var month = OperationMonth(ToJapanTime(entries[0].Time), 22);
				double carry = 0;
				double? correctedValue = null;
				double normalAtCorrection = 0;
				long specialAtCorrection = 0;

				double Current() => correctedValue.HasValue
					? correctedValue.Value + (normal.GetValueOrDefault(month) - normalAtCorrection) + (special.GetValueOrDefault(month) - specialAtCorrection)
					: carry + normal.GetValueOrDefault(month) + special.GetValueOrDefault(month);
				void AddPoint(DateTimeOffset time, double value) => points.Add(new SenkaDataPoint(time.LocalDateTime, value));
				DateTimeOffset Cutoff(DateTime operationMonth) => new(operationMonth.AddMonths(1).AddDays(-1).AddHours(22), TimeSpan.FromHours(9));
				void Advance(DateTimeOffset until)
				{
					while (Cutoff(month) <= until)
					{
						var cutoff = Cutoff(month);
						AddPoint(cutoff, Current());
						var previous = month;
						month = month.AddMonths(1);
						carry = month.Month == 1 ? 0 : experience.GetValueOrDefault(month.Year) / 50000.0 + special.GetValueOrDefault(previous) / 35.0;
						correctedValue = null;
						AddPoint(cutoff, Current());
					}
				}

				AddPoint(entries[0].Time, 0);
				foreach (var entry in entries)
				{
					Advance(entry.Time);
					var local = ToJapanTime(entry.Time);
					AddPoint(entry.Time, Current());
					switch (entry.Kind)
					{
						case SenkaEventKind.BattleExperience:
							normal[month] = normal.GetValueOrDefault(month) + entry.Value * 7.0 / 10000.0;
							experience[local.Year] = experience.GetValueOrDefault(local.Year) + entry.Value;
							break;
						case SenkaEventKind.ExtraOperation:
							special[month] = special.GetValueOrDefault(month) + entry.Value;
							break;
						case SenkaEventKind.Special:
							var specialMonth = OperationMonth(local, 14);
							special[specialMonth] = special.GetValueOrDefault(specialMonth) + entry.Value;
							break;
						case SenkaEventKind.OtherExperience:
						case SenkaEventKind.PendingOtherExperience:
							experience[local.Year] = experience.GetValueOrDefault(local.Year) + entry.Value;
							break;
						case SenkaEventKind.NormalExperienceCorrection:
							normal[month] = normal.GetValueOrDefault(month) + entry.Value * 7.0 / 10000.0;
							break;
						case SenkaEventKind.ManualCorrection:
							correctedValue = entry.Value;
							normalAtCorrection = normal.GetValueOrDefault(month);
							specialAtCorrection = special.GetValueOrDefault(month);
							break;
						default:
							throw new ArgumentOutOfRangeException(nameof(entry.Kind));
					}
					AddPoint(entry.Time, Current());
				}
				Advance(now);
				AddPoint(now, Current());

				var start = now.LocalDateTime - period;
				var firstVisible = points.FindIndex(point => point.Time >= start);
				if (firstVisible > 1) points.RemoveRange(0, firstVisible - 1);
				return points;
			}
		}
	}
}
