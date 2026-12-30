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

		#region SpecificFtpProxyHost 変更通知プロパティ

		private string _SpecificFtpProxyHost = string.Empty;

		public string SpecificFtpProxyHost
		{
			get { return this._SpecificFtpProxyHost; }
			set
			{
				if (this._SpecificFtpProxyHost != value)
				{
					this._SpecificFtpProxyHost = value;
					this.RaisePropertyChanged();

				}
			}
		}

		#endregion

		#region SpecificFtpProxyPort 変更通知プロパティ

		private string _SpecificFtpProxyPort = string.Empty;

		public string SpecificFtpProxyPort
		{
			get { return this._SpecificFtpProxyPort; }
			set
			{
				if (this._SpecificFtpProxyPort != value)
				{
					this._SpecificFtpProxyPort = value;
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

		private static bool TryParsePort(string value, out ushort port)
			=> ushort.TryParse(value, out port) && port != 0;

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
			NetworkSettings.Proxy.FtpHost.Subscribe(x => this.SpecificFtpProxyHost = x).AddTo(this);
			NetworkSettings.Proxy.FtpPort.Subscribe(x => this.SpecificFtpProxyPort = x.ToString()).AddTo(this);
			NetworkSettings.Proxy.SocksHost.Subscribe(x => this.SpecificSocksProxyHost = x).AddTo(this);
			NetworkSettings.Proxy.SocksPort.Subscribe(x => this.SpecificSocksProxyPort = x.ToString()).AddTo(this);
			NetworkSettings.Proxy.IsUseHttpProxyForAllProtocols.Subscribe(x => this.IsUseHttpProxyForAllProtocols = x).AddTo(this);
			NetworkSettings.Relay.IsEnabled.Subscribe(x => this.IsRelayEnabled = x).AddTo(this);
			NetworkSettings.Relay.UpstreamHost.Subscribe(x => this.RelayUpstreamHost = x).AddTo(this);
			NetworkSettings.Relay.UpstreamPort.Subscribe(x => this.RelayUpstreamPort = x.ToString()).AddTo(this);
		}

		public void Apply()
		{
			// コピー＆ペーストで混じりやすい前後の空白は取り除きます。
			this.SpecificHttpProxyHost = this.SpecificHttpProxyHost.Trim();
			this.SpecificHttpsProxyHost = this.SpecificHttpsProxyHost.Trim();
			this.SpecificFtpProxyHost = this.SpecificFtpProxyHost.Trim();
			this.SpecificSocksProxyHost = this.SpecificSocksProxyHost.Trim();
			this.RelayUpstreamHost = this.RelayUpstreamHost.Trim();

			var isRelayPortValid = TryParsePort(this.RelayUpstreamPort, out var relayPort);
			if (this.IsRelayEnabled && !isRelayPortValid)
			{
				MessageBox.Show(ResourceService.Current["Ui_Proxy_Relay_InvalidPort"],
					ProductInfo.Title, MessageBoxButton.OK, MessageBoxImage.Warning);
				return;
			}

			var invalidHostName = this.ProxyType == ProxyType.SpecificProxy
				? NetworkSettings.FindInvalidProxyHost(
					this.IsUseHttpProxyForAllProtocols,
					this.SpecificHttpProxyHost,
					this.SpecificHttpsProxyHost,
					this.SpecificFtpProxyHost,
					this.SpecificSocksProxyHost)
				: null;
			if (invalidHostName is null && this.IsRelayEnabled && !NetworkSettings.IsValidHostFormat(this.RelayUpstreamHost))
			{
				invalidHostName = ResourceService.Current["Ui_Proxy_Relay_Host"];
			}
			if (invalidHostName is not null)
			{
				MessageBox.Show(string.Format(ResourceService.Current["Ui_Proxy_InvalidHost"], invalidHostName),
					ProductInfo.Title, MessageBoxButton.OK, MessageBoxImage.Warning);
				return;
			}

			if (this.IsRelayEnabled
				&& !IsLocalHost(this.RelayUpstreamHost)
				&& MessageBox.Show(ResourceService.Current["Ui_Proxy_Relay_RemoteHostWarning"],
					ProductInfo.Title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
			{
				return;
			}

			ushort port;
			NetworkSettings.Proxy.Type.Value = this.ProxyType;
			NetworkSettings.Proxy.Host.Value = this.SpecificHttpProxyHost;
			NetworkSettings.Proxy.Port.Value = ushort.TryParse(this.SpecificHttpProxyPort, out port) ? port : NetworkSettings.Proxy.Port.Default;
			NetworkSettings.Proxy.HttpsHost.Value = this.SpecificHttpsProxyHost;
			NetworkSettings.Proxy.HttpsPort.Value = ushort.TryParse(this.SpecificHttpsProxyPort, out port) ? port : NetworkSettings.Proxy.HttpsPort.Default;
			NetworkSettings.Proxy.FtpHost.Value = this.SpecificFtpProxyHost;
			NetworkSettings.Proxy.FtpPort.Value = ushort.TryParse(this.SpecificFtpProxyPort, out port) ? port : NetworkSettings.Proxy.FtpPort.Default;
			NetworkSettings.Proxy.SocksHost.Value = this.SpecificSocksProxyHost;
			NetworkSettings.Proxy.SocksPort.Value = ushort.TryParse(this.SpecificSocksProxyPort, out port) ? port : NetworkSettings.Proxy.SocksPort.Default;
			NetworkSettings.Proxy.IsUseHttpProxyForAllProtocols.Value = this.IsUseHttpProxyForAllProtocols;
			NetworkSettings.Relay.IsEnabled.Value = this.IsRelayEnabled;
			NetworkSettings.Relay.UpstreamHost.Value = this.RelayUpstreamHost;
			if (isRelayPortValid) NetworkSettings.Relay.UpstreamPort.Value = relayPort;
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
			this.SpecificFtpProxyHost = NetworkSettings.Proxy.FtpHost;
			this.SpecificFtpProxyPort = NetworkSettings.Proxy.FtpPort.Value.ToString();
			this.SpecificSocksProxyHost = NetworkSettings.Proxy.SocksHost;
			this.SpecificSocksProxyPort = NetworkSettings.Proxy.SocksPort.Value.ToString();
			this.IsUseHttpProxyForAllProtocols = NetworkSettings.Proxy.IsUseHttpProxyForAllProtocols;
			this.IsRelayEnabled = NetworkSettings.Relay.IsEnabled;
			this.RelayUpstreamHost = NetworkSettings.Relay.UpstreamHost;
			this.RelayUpstreamPort = NetworkSettings.Relay.UpstreamPort.Value.ToString();
		}

		private void IsUseHttpProxyForAllProtocolsChanged()
		{
			if (this.IsUseHttpProxyForAllProtocols)
			{
				this.SpecificHttpsProxyHost = this.SpecificHttpProxyHost;
				this.SpecificHttpsProxyPort = this.SpecificHttpProxyPort;
				this.SpecificFtpProxyHost = this.SpecificHttpProxyHost;
				this.SpecificFtpProxyPort = this.SpecificHttpProxyPort;
				this.SpecificSocksProxyHost = NetworkSettings.Proxy.SocksHost.Default;
				this.SpecificSocksProxyPort = NetworkSettings.Proxy.SocksPort.Default.ToString();
			}
			else
			{
				this.SpecificHttpsProxyHost = NetworkSettings.Proxy.HttpsHost;
				this.SpecificHttpsProxyPort = NetworkSettings.Proxy.HttpsPort.Value.ToString();
				this.SpecificFtpProxyHost = NetworkSettings.Proxy.FtpHost;
				this.SpecificFtpProxyPort = NetworkSettings.Proxy.FtpPort.Value.ToString();
				this.SpecificSocksProxyHost = NetworkSettings.Proxy.SocksHost;
				this.SpecificSocksProxyPort = NetworkSettings.Proxy.SocksPort.Value.ToString();
			}
		}
	}
}
