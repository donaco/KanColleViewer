using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace Grabacr07.KanColleWrapper
{
	/// <summary>
	/// 【一時的な計測コード】母港 (api_port/port) 受信時の処理時間を %TEMP% のファイルに記録します。
	/// 通信内容は記録せず、外部への送信もしません。調査が終わったら削除します。
	/// </summary>
	internal static class PortPerf
	{
		private static readonly string logPath = Path.Combine(Path.GetTempPath(), "KanColleViewer-port-perf.log");
		private static readonly object gate = new();
		private static readonly Dictionary<DispatcherOperation, long> operationStarts = new();
		private static Session? current;
		private static bool hooked;

		private sealed class Session
		{
			public readonly long Start = Stopwatch.GetTimestamp();
			public readonly DateTime Time = DateTime.Now;
			public readonly StringBuilder Lines = new();
			public readonly int Gen0 = GC.CollectionCount(0);
			public readonly int Gen1 = GC.CollectionCount(1);
			public readonly int Gen2 = GC.CollectionCount(2);
			public readonly TimeSpan GcPause = GC.GetTotalPauseDuration();
			public readonly long Allocated = GC.GetTotalAllocatedBytes();
		}

		private sealed class StepTimer : IDisposable
		{
			private readonly string name;
			private readonly long start = Stopwatch.GetTimestamp();

			public StepTimer(string name) => this.name = name;

			public void Dispose()
				=> Add($"{this.name}: {Stopwatch.GetElapsedTime(this.start).TotalMilliseconds:F1} ms (スレッド {Environment.CurrentManagedThreadId})");
		}

		internal static void Begin(int bodyLength)
		{
			var session = new Session();
			lock (gate) current = session;
			Add($"応答サイズ: {bodyLength:N0} 文字");
			HookDispatcher();
			_ = Task.Delay(3000).ContinueWith(_ => Write(session));
		}

		internal static IDisposable Step(string name) => new StepTimer(name);

		internal static void Add(string text)
		{
			lock (gate)
			{
				if (current == null || Stopwatch.GetElapsedTime(current.Start).TotalSeconds > 3) return;
				current.Lines.AppendLine($"  +{Stopwatch.GetElapsedTime(current.Start).TotalMilliseconds,7:F1} ms  {text}");
			}
		}

		// 画面スレッドで 8 ms 以上かかった処理 (レイアウトや描画を含む) を記録します。
		private static void HookDispatcher()
		{
			var dispatcher = Application.Current?.Dispatcher;
			if (hooked || dispatcher == null) return;
			hooked = true;

			dispatcher.Hooks.OperationStarted += (_, e) =>
			{
				lock (gate) operationStarts[e.Operation] = Stopwatch.GetTimestamp();
			};
			dispatcher.Hooks.OperationCompleted += (_, e) =>
			{
				long start;
				lock (gate)
				{
					if (!operationStarts.Remove(e.Operation, out start)) return;
				}
				var ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
				if (ms >= 8) Add($"画面スレッドの処理が {ms:F1} ms (優先度 {e.Operation.Priority})");
			};
		}

		private static void Write(Session session)
		{
			try
			{
				string text;
				lock (gate)
				{
					var config = "Release";
#if DEBUG
					config = "Debug";
#endif
					text = $"===== {session.Time:yyyy-MM-dd HH:mm:ss} port ({config}, デバッガー{(Debugger.IsAttached ? "あり" : "なし")}) ====={Environment.NewLine}"
						+ session.Lines
						+ $"  GC回数 gen0={GC.CollectionCount(0) - session.Gen0}, gen1={GC.CollectionCount(1) - session.Gen1}, gen2={GC.CollectionCount(2) - session.Gen2}"
						+ $", GC停止 {(GC.GetTotalPauseDuration() - session.GcPause).TotalMilliseconds:F1} ms"
						+ $", 確保メモリ {(GC.GetTotalAllocatedBytes() - session.Allocated) / 1024.0 / 1024.0:F1} MB (3秒間)" + Environment.NewLine;
				}
				File.AppendAllText(logPath, text, Encoding.UTF8);
			}
			catch (Exception ex)
			{
				Debug.WriteLine("PortPerf: ログを書き込めません: " + ex.Message);
			}
		}
	}
}
