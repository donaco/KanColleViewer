using Grabacr07.KanColleViewer.Models;
using Grabacr07.KanColleViewer.Models.Settings;
using Grabacr07.KanColleWrapper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Kcv.Mvvm;

using Grabacr07.KanColleViewer.Infrastructure.Mvvm;
namespace Grabacr07.KanColleViewer.ViewModels.Settings
{
	public class NetworkSettingsViewModel : ViewModelBase
	{
		#region ProxyType 変更通知プロパティ

		private ProxyType _ProxyType;

		public ProxyType ProxyType
		{
			get { return this._ProxyType; }
			set
			{
				if (this._ProxyType != value)
				{
					this._ProxyType = value;
					this.RaisePropertyChanged();

				}
			}
		}

		#endregion

		#region SpecificHttpProxyHost 変更通知プロパティ

		private string _SpecificHttpProxyHost = string.Empty;

		public string SpecificHttpProxyHost
		{
			get { return this._SpecificHttpProxyHost; }
			set
			{
				if (this._SpecificHttpProxyHost != value)
				{
					this._SpecificHttpProxyHost = value;
					this.RaisePropertyChanged();
					if (this.IsUseHttpProxyForAllProtocols) this.SpecificHttpsProxyHost = value;
				}
			}
		}

		#endregion

		#region SpecificHttpProxyPort 変更通知プロパティ

		private string _SpecificHttpProxyPort = string.Empty;

		public string SpecificHttpProxyPort
		{
			get { return this._SpecificHttpProxyPort; }
			set
			{
				if (this._SpecificHttpProxyPort != value)
				{
					this._SpecificHttpProxyPort = value;
					this.RaisePropertyChanged();
					if (this.IsUseHttpProxyForAllProtocols) this.SpecificHttpsProxyPort = value;
				}
			}
		}

		#endregion

		#region IsUseHttpProxyForAllProtocols 変更通知プロパティ

		private bool _IsUseHttpProxyForAllProtocols;

		public bool IsUseHttpProxyForAllProtocols
		{
			get { return this._IsUseHttpProxyForAllProtocols; }
			set
			{
				if (this._IsUseHttpProxyForAllProtocols != value)
				{
					this._IsUseHttpProxyForAllProtocols = value;
					this.RaisePropertyChanged();
				}
				this.IsUseHttpProxyForAllProtocolsChanged();
			}
		}

		#endregion

		#region SpecificHttpsProxyHost 変更通知プロパティ

		private string _SpecificHttpsProxyHost = string.Empty;

		public string SpecificHttpsProxyHost
		{
			get { return this._SpecificHttpsProxyHost; }
			set
			{
				if (this._SpecificHttpsProxyHost != value)
				{
					this._SpecificHttpsProxyHost = value;
					this.RaisePropertyChanged();

				}
			}
		}

		#endregion

		#region SpecificHttpsProxyPort 変更通知プロパティ

		private string _SpecificHttpsProxyPort = string.Empty;

		public string SpecificHttpsProxyPort
		{
			get { return this._SpecificHttpsProxyPort; }
			set
			{
				if (this._SpecificHttpsProxyPort != value)
				{
					this._SpecificHttpsProxyPort = value;
					this.RaisePropertyChanged();

				}
			}
		}

		#endregion

		#region SpecificSocksProxyHost 変更通知プロパティ

		private string _SpecificSocksProxyHost = string.Empty;

		public string SpecificSocksProxyHost
		{
			get { return this._SpecificSocksProxyHost; }
			set
			{
				if (this._SpecificSocksProxyHost != value)
				{
					this._SpecificSocksProxyHost = value;
					this.RaisePropertyChanged();

				}
			}
		}

		#endregion

		#region SpecificSocksProxyPort 変更通知プロパティ

		private string _SpecificSocksProxyPort = string.Empty;

		public string SpecificSocksProxyPort
		{
			get { return this._SpecificSocksProxyPort; }
			set
			{
				if (this._SpecificSocksProxyPort != value)
				{
					this._SpecificSocksProxyPort = value;
					this.RaisePropertyChanged();

				}
			}
		}

		#endregion

		#region IsUseSocks5 変更通知プロパティ

		private bool _IsUseSocks5;

		public bool IsUseSocks5
		{
			get { return this._IsUseSocks5; }
			set
			{
				if (this._IsUseSocks5 != value)
				{
					this._IsUseSocks5 = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region IsRelayEnabled 変更通知プロパティ

		private bool _IsRelayEnabled;

		public bool IsRelayEnabled
		{
			get { return this._IsRelayEnabled; }
			set
			{
				if (this._IsRelayEnabled != value)
				{
					this._IsRelayEnabled = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region RelayUpstreamHost 変更通知プロパティ

		private string _RelayUpstreamHost = string.Empty;

		public string RelayUpstreamHost
		{
			get { return this._RelayUpstreamHost; }
			set
			{
				if (this._RelayUpstreamHost != value)
				{
					this._RelayUpstreamHost = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region RelayUpstreamPort 変更通知プロパティ

		private string _RelayUpstreamPort = string.Empty;

		public string RelayUpstreamPort
		{
			get { return this._RelayUpstreamPort; }
			set
			{
				if (this._RelayUpstreamPort != value)
				{
					this._RelayUpstreamPort = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		#region IsKanlogEnabled 変更通知プロパティ

		private bool _IsKanlogEnabled;

		public bool IsKanlogEnabled
		{
			get { return this._IsKanlogEnabled; }
			set
			{
				if (this._IsKanlogEnabled != value)
				{
					this._IsKanlogEnabled = value;
					this.RaisePropertyChanged();
				}
			}
		}

		#endregion

		private static bool TryParsePort(string value, out ushort port)
			=> ushort.TryParse(value, out port) && port != 0;

		// 空欄は初期値にします。指定プロキシを選んでいない場合の不正な値は、以前の設定を残します。
		private static ushort ToSavedPort(string value, ushort current, ushort defaultValue)
			=> string.IsNullOrEmpty(value) ? defaultValue
				: TryParsePort(value, out var port) ? port
				: current;

		// 指定プロキシの入力に問題があれば、表示するメッセージを返します。問題がなければ null です。
		private string? GetSpecificProxyError()
		{
			if (this.IsUseHttpProxyForAllProtocols)
			{
				if (this.SpecificHttpProxyHost.Length == 0)
					return ResourceService.Current["Ui_Proxy_HttpHostRequired"];
			}
			else if (this.SpecificHttpsProxyHost.Length == 0 && this.SpecificSocksProxyHost.Length == 0)
			{
				return ResourceService.Current["Ui_Proxy_HttpsOrSocksHostRequired"];
			}

			var invalidHostName = NetworkSettings.FindInvalidProxyHost(
				this.IsUseHttpProxyForAllProtocols,
				this.SpecificHttpProxyHost,
				this.SpecificHttpsProxyHost,
				this.SpecificSocksProxyHost);
			if (invalidHostName is not null)
				return string.Format(ResourceService.Current["Ui_Proxy_InvalidHost"], invalidHostName);

			var ports = new[]
			{
				(Name: "HTTP", Port: this.SpecificHttpProxyPort),
				(Name: "HTTPS", Port: this.SpecificHttpsProxyPort),
				(Name: "SOCKS", Port: this.SpecificSocksProxyPort),
			};
			var invalidPortName = ports
				.Take(this.IsUseHttpProxyForAllProtocols ? 1 : ports.Length)
				.Where(x => x.Port.Length != 0 && !TryParsePort(x.Port, out _))
				.Select(x => x.Name)
				.FirstOrDefault();
			return invalidPortName is null
				? null
				: string.Format(ResourceService.Current["Ui_Proxy_InvalidPort"], invalidPortName);
		}

		// 名前解決（外部への問い合わせ）はせず、localhost とループバックアドレスだけを自分の PC とみなします。
		private static bool IsLocalHost(string host)
			=> string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
				|| (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));

		public void Initialize()
		{
			this.RevertToSavedSettings();
			NetworkSettings.Proxy.Type.Subscribe(x => this.ProxyType = x).AddTo(this);
			NetworkSettings.Proxy.Host.Subscribe(x => this.SpecificHttpProxyHost = x).AddTo(this);
			NetworkSettings.Proxy.Port.Subscribe(x => this.SpecificHttpProxyPort = x.ToString()).AddTo(this);
			NetworkSettings.Proxy.HttpsHost.Subscribe(x => this.SpecificHttpsProxyHost = x).AddTo(this);
			NetworkSettings.Proxy.HttpsPort.Subscribe(x => this.SpecificHttpsProxyPort = x.ToString()).AddTo(this);
			NetworkSettings.Proxy.SocksHost.Subscribe(x => this.SpecificSocksProxyHost = x).AddTo(this);
			NetworkSettings.Proxy.SocksPort.Subscribe(x => this.SpecificSocksProxyPort = x.ToString()).AddTo(this);
			NetworkSettings.Proxy.IsUseSocks5.Subscribe(x => this.IsUseSocks5 = x).AddTo(this);
			NetworkSettings.Proxy.IsUseHttpProxyForAllProtocols.Subscribe(x => this.IsUseHttpProxyForAllProtocols = x).AddTo(this);
			NetworkSettings.Relay.IsEnabled.Subscribe(x => this.IsRelayEnabled = x).AddTo(this);
			NetworkSettings.Relay.UpstreamHost.Subscribe(x => this.RelayUpstreamHost = x).AddTo(this);
			NetworkSettings.Relay.UpstreamPort.Subscribe(x => this.RelayUpstreamPort = x.ToString()).AddTo(this);
			NetworkSettings.Kanlog.IsEnabled.Subscribe(x => this.IsKanlogEnabled = x).AddTo(this);
		}

		public void Apply()
		{
			// コピー＆ペーストで混じりやすい前後の空白は取り除きます。
			this.SpecificHttpProxyHost = this.SpecificHttpProxyHost.Trim();
			this.SpecificHttpsProxyHost = this.SpecificHttpsProxyHost.Trim();
			this.SpecificSocksProxyHost = this.SpecificSocksProxyHost.Trim();
			this.RelayUpstreamHost = this.RelayUpstreamHost.Trim();

			var isRelayPortValid = TryParsePort(this.RelayUpstreamPort, out var relayPort);
			if (this.IsRelayEnabled && !isRelayPortValid)
			{
				MessageBox.Show(ResourceService.Current["Ui_Proxy_Relay_InvalidPort"],
					ProductInfo.Title, MessageBoxButton.OK, MessageBoxImage.Warning);
				return;
			}

			var error = this.ProxyType == ProxyType.SpecificProxy ? this.GetSpecificProxyError() : null;
			if (error is null && this.IsRelayEnabled && !NetworkSettings.IsValidHostFormat(this.RelayUpstreamHost))
			{
				error = string.Format(ResourceService.Current["Ui_Proxy_InvalidHost"], ResourceService.Current["Ui_Proxy_Relay_Host"]);
			}
			if (error is not null)
			{
				MessageBox.Show(error, ProductInfo.Title, MessageBoxButton.OK, MessageBoxImage.Warning);
				return;
			}

			if (this.IsRelayEnabled
				&& !IsLocalHost(this.RelayUpstreamHost)
				&& MessageBox.Show(ResourceService.Current["Ui_Proxy_Relay_RemoteHostWarning"],
					ProductInfo.Title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
			{
				return;
			}

			NetworkSettings.Proxy.Type.Value = this.ProxyType;
			NetworkSettings.Proxy.Host.Value = this.SpecificHttpProxyHost;
			NetworkSettings.Proxy.Port.Value = ToSavedPort(this.SpecificHttpProxyPort, NetworkSettings.Proxy.Port.Value, NetworkSettings.Proxy.Port.Default);
			// グレー表示の欄は保存せず、以前の設定を残します。
			if (!this.IsUseHttpProxyForAllProtocols)
			{
				NetworkSettings.Proxy.HttpsHost.Value = this.SpecificHttpsProxyHost;
				NetworkSettings.Proxy.HttpsPort.Value = ToSavedPort(this.SpecificHttpsProxyPort, NetworkSettings.Proxy.HttpsPort.Value, NetworkSettings.Proxy.HttpsPort.Default);
				NetworkSettings.Proxy.SocksHost.Value = this.SpecificSocksProxyHost;
				NetworkSettings.Proxy.SocksPort.Value = ToSavedPort(this.SpecificSocksProxyPort, NetworkSettings.Proxy.SocksPort.Value, NetworkSettings.Proxy.SocksPort.Default);
				NetworkSettings.Proxy.IsUseSocks5.Value = this.IsUseSocks5;
			}
			NetworkSettings.Proxy.IsUseHttpProxyForAllProtocols.Value = this.IsUseHttpProxyForAllProtocols;
			NetworkSettings.Relay.IsEnabled.Value = this.IsRelayEnabled;
			NetworkSettings.Relay.UpstreamHost.Value = this.RelayUpstreamHost;
			if (isRelayPortValid) NetworkSettings.Relay.UpstreamPort.Value = relayPort;
			NetworkSettings.Kanlog.IsEnabled.Value = this.IsKanlogEnabled;
			this.RevertToSavedSettings();    // Parse 結果書き戻し
		}

		public void Cancel()
		{
			this.RevertToSavedSettings();
		}

		private void RevertToSavedSettings()
		{
			this.ProxyType = NetworkSettings.Proxy.Type;
			this.SpecificHttpProxyHost = NetworkSettings.Proxy.Host;
			this.SpecificHttpProxyPort = NetworkSettings.Proxy.Port.Value.ToString();
			this.SpecificHttpsProxyHost = NetworkSettings.Proxy.HttpsHost;
			this.SpecificHttpsProxyPort = NetworkSettings.Proxy.HttpsPort.Value.ToString();
			this.SpecificSocksProxyHost = NetworkSettings.Proxy.SocksHost;
			this.SpecificSocksProxyPort = NetworkSettings.Proxy.SocksPort.Value.ToString();
			this.IsUseSocks5 = NetworkSettings.Proxy.IsUseSocks5;
			this.IsUseHttpProxyForAllProtocols = NetworkSettings.Proxy.IsUseHttpProxyForAllProtocols;
			this.IsRelayEnabled = NetworkSettings.Relay.IsEnabled;
			this.RelayUpstreamHost = NetworkSettings.Relay.UpstreamHost;
			this.RelayUpstreamPort = NetworkSettings.Relay.UpstreamPort.Value.ToString();
			this.IsKanlogEnabled = NetworkSettings.Kanlog.IsEnabled;
		}

		private void IsUseHttpProxyForAllProtocolsChanged()
		{
			if (this.IsUseHttpProxyForAllProtocols)
			{
				this.SpecificHttpsProxyHost = this.SpecificHttpProxyHost;
				this.SpecificHttpsProxyPort = this.SpecificHttpProxyPort;
				this.SpecificSocksProxyHost = NetworkSettings.Proxy.SocksHost.Default;
				this.SpecificSocksProxyPort = NetworkSettings.Proxy.SocksPort.Default.ToString();
			}
			else
			{
				this.SpecificHttpsProxyHost = NetworkSettings.Proxy.HttpsHost;
				this.SpecificHttpsProxyPort = NetworkSettings.Proxy.HttpsPort.Value.ToString();
				this.SpecificSocksProxyHost = NetworkSettings.Proxy.SocksHost;
				this.SpecificSocksProxyPort = NetworkSettings.Proxy.SocksPort.Value.ToString();
			}
		}
	}
}
