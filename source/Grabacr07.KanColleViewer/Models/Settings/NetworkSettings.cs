using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Grabacr07.KanColleWrapper;
using Kcv.Settings;

namespace Grabacr07.KanColleViewer.Models.Settings
{
	public class NetworkSettings
	{
		public class Proxy : IProxySettings
		{
			public static SerializableProperty<ProxyType> Type { get; }
				= new SerializableProperty<ProxyType>(GetKey(), Providers.Local, ProxyType.DirectAccess);

			public static SerializableProperty<string> Host { get; }
				= new SerializableProperty<string>(GetKey(), Providers.Local, "localhost");

			public static SerializableProperty<ushort> Port { get; }
				= new SerializableProperty<ushort>(GetKey(), Providers.Local, 8888);

			public static SerializableProperty<string> HttpsHost { get; }
				= new SerializableProperty<string>(GetKey(), Providers.Local, string.Empty);

			public static SerializableProperty<ushort> HttpsPort { get; }
				= new SerializableProperty<ushort>(GetKey(), Providers.Local, 443);

			public static SerializableProperty<string> SocksHost { get; }
				= new SerializableProperty<string>(GetKey(), Providers.Local, string.Empty);

			public static SerializableProperty<ushort> SocksPort { get; }
				= new SerializableProperty<ushort>(GetKey(), Providers.Local, 1080);

			public static SerializableProperty<bool> IsUseSocks5 { get; }
				= new SerializableProperty<bool>(GetKey(), Providers.Local, false);

			public static SerializableProperty<bool> IsUseHttpProxyForAllProtocols { get; }
				= new SerializableProperty<bool>(GetKey(), Providers.Local, true);

			#region IProxySettings members

			ProxyType IProxySettings.Type => Type.Value;

			string IProxySettings.HttpHost => Host.Value;

			ushort IProxySettings.HttpPort => Port.Value;

			string IProxySettings.HttpsHost => HttpsHost.Value;

			ushort IProxySettings.HttpsPort => HttpsPort.Value;

			string IProxySettings.SocksHost => SocksHost.Value;

			ushort IProxySettings.SocksPort => SocksPort.Value;

			bool IProxySettings.IsUseSocks5 => IsUseSocks5;

			bool IProxySettings.IsUseHttpProxyForAllProtocols => IsUseHttpProxyForAllProtocols;

			#endregion
			
			private static string GetKey([CallerMemberName] string propertyName = "")
			{
				return nameof(NetworkSettings) + "." + nameof(Proxy) + "." + propertyName;
			}
		}

		/// <summary>
		/// KanColleViewer 内蔵の中継プロキシ (RelayHttpProxy) に関する設定です。
		/// 有効にすると、艦これサーバー宛の HTTPS 通信を復号せずに
		/// 外部ツール（例: 公開日誌拡張版）へそのまま中継します。それ以外の通信は直接接続します。
		/// </summary>
		public class Relay
		{
			/// <summary>
			/// 内蔵中継プロキシを有効にするかどうかです。
			/// </summary>
			public static SerializableProperty<bool> IsEnabled { get; }
				= new SerializableProperty<bool>(GetKey(), Providers.Local, false);

			/// <summary>
			/// 転送先の外部ツール（上流プロキシ）のホスト名です。
			/// </summary>
			public static SerializableProperty<string> UpstreamHost { get; }
				= new SerializableProperty<string>(GetKey(), Providers.Local, "localhost");

			/// <summary>
			/// 転送先の外部ツール（上流プロキシ）のポート番号です。
			/// </summary>
			public static SerializableProperty<ushort> UpstreamPort { get; }
				= new SerializableProperty<ushort>(GetKey(), Providers.Local, 8888);

			private static string GetKey([CallerMemberName] string propertyName = "")
			{
				return nameof(NetworkSettings) + "." + nameof(Relay) + "." + propertyName;
			}
		}

		/// <summary>
		/// 外部サービス「艦ろぐ」との連携に関する設定です。
		/// </summary>
		public class Kanlog
		{
			/// <summary>
			/// ドロップ情報を艦ろぐへ送信するかどうかです。
			/// </summary>
			public static SerializableProperty<bool> IsEnabled { get; }
				= new SerializableProperty<bool>(GetKey(), Providers.Local, false);

			private static string GetKey([CallerMemberName] string propertyName = "")
			{
				return nameof(NetworkSettings) + "." + nameof(Kanlog) + "." + propertyName;
			}
		}

		/// <summary>
		/// ホスト名または IP アドレスの形式かを判定します。
		/// </summary>
		public static bool IsValidHostFormat(string host)
		{
			// 全角文字は Uri.CheckHostName を通過するため、先に除外します。
			if (host.Any(c => c > 127)) return false;

			// 999.999.999.999 などはホスト名扱いになるため、数字とドットだけの値は IPv4 として確認します。
			if (host.All(c => char.IsDigit(c) || c == '.'))
				return host.Split('.').Length == 4 && IPAddress.TryParse(host, out _);

			return Uri.CheckHostName(host) != UriHostNameType.Unknown;
		}

		/// <summary>
		/// 指定プロキシのホスト欄を調べ、形式が不正な欄の名前を返します。問題がなければ null です。空欄は未指定として扱います。
		/// </summary>
		public static string? FindInvalidProxyHost(bool isUseHttpProxyForAllProtocols, string http, string https, string socks)
		{
			var fields = new[] { (Name: "HTTP", Host: http), (Name: "HTTPS", Host: https), (Name: "SOCKS", Host: socks) };

			// IPv6 はポート番号と区別できるように、[ ] で囲む必要があります。
			return fields
				.Take(isUseHttpProxyForAllProtocols ? 1 : fields.Length)
				.Where(x => !string.IsNullOrEmpty(x.Host)
					&& (!IsValidHostFormat(x.Host) || (x.Host.Contains(':') && !x.Host.StartsWith('['))))
				.Select(x => x.Name)
				.FirstOrDefault();
		}

		public static string LocalProxySettingsString
		{
			get
			{
				switch (Proxy.Type.Value)
				{
					case ProxyType.SystemProxy:
						// WebView2 に個別のプロキシ引数を渡さず、システムプロキシを使用します。
						return string.Empty;

					case ProxyType.SpecificProxy:
						// 指定プロキシを WebView2 の --proxy-server 引数に渡す形式へ変換します。
						{
							var settings = IEStyleProxySettingsBuilder.Parse(new Proxy());
							return settings.ToIEStyleSettings();
						}
					case ProxyType.DirectAccess:
						// 直接接続では個別のプロキシ文字列は不要です。
						return string.Empty;
					default:
						throw new IndexOutOfRangeException();
				}
			}
		}

		private class IEStyleProxySettingsBuilder : IProxySettings
		{
			public ProxyType Type { get; set; }

			public string HttpHost { get; set; } = string.Empty;

			public ushort HttpPort { get; set; }

			public string HttpsHost { get; set; } = string.Empty;

			public ushort HttpsPort { get; set; }

			public string SocksHost { get; set; } = string.Empty;

			public ushort SocksPort { get; set; }

			public bool IsUseSocks5 { get; set; }

			public bool IsUseHttpProxyForAllProtocols { get; set; }

			internal static IEStyleProxySettingsBuilder Parse(IProxySettings settings)
			{
				return new IEStyleProxySettingsBuilder()
				{
					Type = settings.Type,
					HttpHost = settings.HttpHost,
					HttpPort = settings.HttpPort,
					HttpsHost = settings.HttpsHost,
					HttpsPort = settings.HttpsPort,
					SocksHost = settings.SocksHost,
					SocksPort = settings.SocksPort,
					IsUseSocks5 = settings.IsUseSocks5,
					IsUseHttpProxyForAllProtocols = settings.IsUseHttpProxyForAllProtocols,
				};
			}

			internal string ToIEStyleSettings(string? overrideHttpHost = null, ushort overrideHttpPort = 0)
			{
				var httpHost = overrideHttpHost ?? this.HttpHost;
				var httpPort = overrideHttpPort != 0 ? overrideHttpPort : this.HttpPort;
				var values = new List<string>();
				if (!string.IsNullOrWhiteSpace(httpHost))
					values.Add(httpPort == 0 ? $"http={httpHost}" : $"http={httpHost}:{httpPort}");
				if (this.IsUseHttpProxyForAllProtocols)
				{
					if (!string.IsNullOrWhiteSpace(this.HttpHost))
					{
						values.Add(this.HttpPort == 0 ? $"https={this.HttpHost}" : $"https={this.HttpHost}:{this.HttpPort}");
					}
				}
				else
				{
					if (!string.IsNullOrWhiteSpace(this.HttpsHost))
						values.Add(this.HttpsPort == 0 ? $"https={this.HttpsHost}" : $"https={this.HttpsHost}:{this.HttpsPort}");
					if (!string.IsNullOrWhiteSpace(this.SocksHost))
					{
						// 方式を付けない場合、Chromium は SOCKS4 として扱います。
						var socksHost = this.IsUseSocks5 ? $"socks5://{this.SocksHost}" : this.SocksHost;
						values.Add(this.SocksPort == 0 ? $"socks={socksHost}" : $"socks={socksHost}:{this.SocksPort}");
					}
				}
				return string.Join(";", values);
			}
		}
	}
}
