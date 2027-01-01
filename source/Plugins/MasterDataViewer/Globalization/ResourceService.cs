using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Resources;
using HostGlobalization = Grabacr07.KanColleViewer.Controls.Globalization;

namespace Grabacr07.KanColleViewer.Plugins.Globalization
{
	/// <summary>
	/// このプラグインが持つ翻訳文へのアクセスを提供します。
	/// 表示する言語とその切り替えは、本体の設定に合わせます。
	/// </summary>
	public sealed class ResourceService : INotifyPropertyChanged
	{
		public static ResourceService Current { get; } = new ResourceService();

		private readonly ResourceManager japanese = CreateResourceManager("Resources");

		// 翻訳を DLL 1 個にまとめるため、ファイル名は "Resources_en" のように "_" で区切ります。
		// ("Resources.en" にすると、言語ごとの別 DLL が作られます)
		private readonly Dictionary<string, ResourceManager> translations = new Dictionary<string, ResourceManager>
		{
			["en"] = CreateResourceManager("Resources_en"),
			["zh-CN"] = CreateResourceManager("Resources_zh_CN"),
			["ko-KR"] = CreateResourceManager("Resources_ko_KR"),
		};

		public event PropertyChangedEventHandler? PropertyChanged;

		public string this[string key]
		{
			get
			{
				var cultureName = HostGlobalization.Resources.Culture?.Name ?? string.Empty;
				var translated = this.translations.TryGetValue(cultureName, out var manager)
					? manager.GetString(key, CultureInfo.InvariantCulture)
					: null;

				// 翻訳が無い言語や文章は、日本語 (Resources.resx) を表示します。
				return translated
					?? this.japanese.GetString(key, CultureInfo.InvariantCulture)
					?? key;
			}
		}

		private ResourceService()
		{
			HostGlobalization.ResourceService.Current.PropertyChanged += (sender, e) =>
			{
				if (e.PropertyName == "Item[]") this.PropertyChanged?.Invoke(this, e);
			};
		}

		private static ResourceManager CreateResourceManager(string fileName)
			=> new ResourceManager($"Grabacr07.KanColleViewer.Plugins.Properties.{fileName}", typeof(ResourceService).Assembly);
	}
}
