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
		private string? memberId;
		private int? lastAdmiralExperience;
		private long pendingBattleExperience;
		private bool failed;
		private bool warnedBeforePort;
		private bool warnedInvalidApi;

		public event EventHandler? SenkaChanged;

		public long? CurrentSenka
		{
			get
			{
				lock (gate)
				{
					if (memberId == null || failed) return null;
					return SenkaCalculator.CalculateCurrent(events, DateTimeOffset.UtcNow);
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
			path == "/kcsapi/api_port/port" || path == "/kcsapi/api_req_map/next"
			|| path == "/kcsapi/api_req_sortie/battleresult"
			|| path == "/kcsapi/api_req_combined_battle/battleresult"
			|| path == "/kcsapi/api_req_battle_midnight/battleresult"
			|| path == "/kcsapi/api_req_quest/clearitemget";

		public IReadOnlyList<SenkaDataPoint> GetSenkaSeries(DateTimeOffset now, TimeSpan period)
		{
			lock (gate)
			{
				return memberId == null || failed
					? Array.Empty<SenkaDataPoint>()
					: SenkaCalculator.CreateSeries(events.ToArray(), now, period);
			}
		}

		private void HandleSession(ApiSession session)
		{
			var changed = false;
			var notifyBeforePort = false;
			lock (gate)
			{
				if (failed) return;
			}
			try
			{
				var root = JObject.Parse(session.Response.Body);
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
						if (memberId != id) RunHistoryOperation(() => Load(id), "読み込み");

						if (lastAdmiralExperience.HasValue)
						{
							var gained = (long)experience - lastAdmiralExperience.Value;
							if (gained > pendingBattleExperience)
								events.Add(new SenkaEvent { Time = now, Kind = SenkaEventKind.OtherExperience, Value = gained - pendingBattleExperience });
							else if (gained < pendingBattleExperience)
								Trace.WriteLine("Senka: Admiral experience increase was less than the recorded battle experience.");
						}

						lastAdmiralExperience = experience;
						pendingBattleExperience = 0;
						RunHistoryOperation(Save, "保存");
						changed = true;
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
						if (path.EndsWith("/battleresult", StringComparison.Ordinal))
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
						if (changed) RunHistoryOperation(Save, "保存");
					}
				}
			}
			catch (SenkaHistoryException ex)
			{
				Trace.WriteLine($"Senka: Tracking stopped due to a history error. {ex}");
				ShowErrorDialog("戦果の記録を停止しました", $"戦果履歴の{ex.Operation}に失敗したため、記録を停止しました。\nアプリを再起動してください。\n\n{ex.InnerException?.Message}");
				changed = true;
			}
			catch (Exception ex) when (ex is InvalidDataException || ex is Newtonsoft.Json.JsonException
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
				Trace.WriteLine($"Senka: Skipping invalid API response ({session.Request.PathAndQuery}). {ex}");
				if (notify)
					ShowErrorDialog("戦果の記録について", $"API の解析に失敗したため、一部の戦果を記録できませんでした。記録は続行しますが、表示値に不足が生じる可能性があります。\n\n対象: {session.Request.PathAndQuery}\n理由: {ex.Message}");
			}
			finally
			{
				if (notifyBeforePort)
				{
					Trace.WriteLine("Senka: Skipping events received before the first port response.");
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
			"grabacr.net", "KanColleViewer", "Plugins", "MaterialChartPlugin");

		private static string FilePath(string id) => Path.Combine(DataDirectoryPath, $"senka-{id}.json");

		private void Load(string id)
		{
			var path = FilePath(id);
			var state = File.Exists(path)
				? JsonSerializer.Deserialize<SenkaState>(File.ReadAllText(path)) ?? throw new InvalidDataException("戦果履歴が空です。")
				: new SenkaState();
			if (state.Events == null || state.PendingBattleExperience < 0 || state.LastAdmiralExperience < 0
				|| state.Events.Any(e => e == null || e.Value < 0 || !Enum.IsDefined(e.Kind) || e.Time == default)
				|| state.Events.Zip(state.Events.Skip(1), (a, b) => a.Time > b.Time).Any(outOfOrder => outOfOrder))
				throw new InvalidDataException("戦果履歴の形式が不正です。");
			events = state.Events;
			lastAdmiralExperience = state.LastAdmiralExperience;
			pendingBattleExperience = state.PendingBattleExperience;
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
				var state = new SenkaState { Events = events, LastAdmiralExperience = lastAdmiralExperience, PendingBattleExperience = pendingBattleExperience };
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

		public enum SenkaEventKind { BattleExperience, ExtraOperation, Special, OtherExperience }

		public sealed class SenkaEvent
		{
			public DateTimeOffset Time { get; set; }
			public SenkaEventKind Kind { get; set; }
			public long Value { get; set; }
		}

		public sealed class SenkaState
		{
			public List<SenkaEvent> Events { get; set; } = new();
			public int? LastAdmiralExperience { get; set; }
			public long PendingBattleExperience { get; set; }
		}

		private static class SenkaCalculator
		{
			public static long CalculateCurrent(IEnumerable<SenkaEvent> history, DateTimeOffset now)
			{
				var series = CreateSeries(history, now, TimeSpan.Zero);
				return series.Count == 0 ? 0 : (long)Math.Truncate(series[^1].Value);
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

				double Current() => carry + normal.GetValueOrDefault(month) + special.GetValueOrDefault(month);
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
							normal[month] = normal.GetValueOrDefault(month) + entry.Value / 7000.0;
							experience[local.Year] = experience.GetValueOrDefault(local.Year) + entry.Value;
							break;
						case SenkaEventKind.ExtraOperation:
							normal[month] = normal.GetValueOrDefault(month) + entry.Value;
							break;
						case SenkaEventKind.Special:
							var specialMonth = OperationMonth(local, 14);
							special[specialMonth] = special.GetValueOrDefault(specialMonth) + entry.Value;
							break;
						case SenkaEventKind.OtherExperience:
							experience[local.Year] = experience.GetValueOrDefault(local.Year) + entry.Value;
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
