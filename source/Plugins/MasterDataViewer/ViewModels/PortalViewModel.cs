using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using Grabacr07.KanColleViewer.Plugins.Globalization;
using Grabacr07.KanColleWrapper;
using Grabacr07.KanColleWrapper.Models;
using Microsoft.Win32;

namespace Grabacr07.KanColleViewer.Plugins.ViewModels
{
	internal class PortalViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
		{
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		}
		#region Categories 変更通知プロパティ

		public MasterDataCategory[] Categories { get; } = new[]
		{
			new MasterDataCategory("艦娘", "MasterData_Ships"),
			new MasterDataCategory("深海棲艦", "MasterData_DeepSeaShips"),
			new MasterDataCategory("艦種", "MasterData_ShipTypes"),
			new MasterDataCategory("装備", "MasterData_Equipment"),
			new MasterDataCategory("深海装備", "MasterData_DeepSeaEquipment"),
			new MasterDataCategory("装備タイプ", "MasterData_EquipmentTypes"),
			new MasterDataCategory("消費アイテム", "MasterData_UseItems"),
			new MasterDataCategory("課金アイテム", "MasterData_PayItems"),
			new MasterDataCategory("任務 (遠征)", "MasterData_Missions"),
			new MasterDataCategory("海域", "MasterData_MapAreas"),
			new MasterDataCategory("マップ", "MasterData_Maps"),
			new MasterDataCategory("家具", "MasterData_Furniture"),
			new MasterDataCategory("BGM", "MasterData_Bgm"),
		};

		#endregion

		#region SelectedCategory 変更通知プロパティ

		public string SelectedCategory
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.OnPropertyChanged();
					this.UpdateItems();
				}
			}
		} = System.String.Empty;

		#endregion

		#region Items 変更通知プロパティ

		public IReadOnlyList<MasterDataItemViewModel>? Items
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.OnPropertyChanged();
				}
			}
		} = null;

		#endregion

		#region IsLoaded 変更通知プロパティ

		public bool IsLoaded
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.OnPropertyChanged();
				}
			}
		}

		#endregion

		#region IsTopMost 変更通知プロパティ

		/// <summary>
		/// ポップアップウィンドウを常に最前面に表示するかどうかを示す値を取得または設定します。
		/// </summary>
		public bool IsTopMost
		{
			get => field;
			set
			{
				if (field != value)
				{
					field = value;
					this.OnPropertyChanged();
				}
			}
		}

		#endregion

		private const int DeepSeaThreshold = 1500;
		private static readonly char[] CsvSpecialCharacters = { ',', '"', '\n', '\r' };
		private static readonly Regex HtmlBreakRegex = new Regex(
			@"<\s*br\s*/?\s*>",
			RegexOptions.IgnoreCase | RegexOptions.Compiled);

		/// <summary>
		/// ポップアップウィンドウのインスタンスを保持します（多重起動防止用）。
		/// </summary>
		private Views.MasterDataWindow? _popupWindow;

		public PortalViewModel()
		{
			this.SelectedCategory = this.Categories[0].Key;
			PropertyChangedEventManager.AddHandler(ResourceService.Current, this.OnCultureChanged, "Item[]");
		}

		private void OnCultureChanged(object? sender, PropertyChangedEventArgs e)
		{
			foreach (var category in this.Categories)
			{
				category.RefreshDisplayName();
			}

			if (this.IsLoaded) this.UpdateItems();
		}

		/// <summary>
		/// マスターデータを読み込みます。CallMethodButton から呼ばれます。
		/// </summary>
		public void Load()
		{
			this.UpdateItems();
		}

		/// <summary>
		/// 別ウィンドウでマスターデータを表示します。
		/// </summary>
		public void ShowPopupWindow()
		{
			try
			{
				if (this._popupWindow != null && this._popupWindow.IsLoaded)
				{
					this._popupWindow.Activate();
					return;
				}

				if (!this.IsLoaded)
				{
					this.UpdateItems();
				}

				this._popupWindow = new Views.MasterDataWindow
				{
					DataContext = this,
				};

				this._popupWindow.Closed += (s, e) =>
				{
					this._popupWindow = null;
				};

				this._popupWindow.Show();
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[MasterDataViewer] ポップアップウィンドウの表示に失敗: {ex.Message}");
				this._popupWindow = null;
			}
		}

		/// <summary>
		/// 現在表示中のマスターデータを CSV でエクスポートします。
		/// </summary>
		public void ExportCsv()
		{
			var items = this.Items;
			if (items == null || items.Count == 0) return;

			var dialog = new SaveFileDialog
			{
				Title = ResourceService.Current["MasterData_ExportCsv"],
				Filter = ResourceService.Current["MasterData_CsvFilter"],
				FileName = $"MasterData_{this.SelectedCategory}_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
			};

			if (dialog.ShowDialog() != true) return;

			// パス検証（無効文字・拡張子チェック）
			if (!IsValidExportPath(dialog.FileName, ".csv")) return;

			try
			{
				using (var writer = new StreamWriter(dialog.FileName, false, Encoding.UTF8))
				{
					// BOM 付き UTF-8 で出力（Excel 対応）
					writer.WriteLine("Id,Name,Detail");

					foreach (var item in items)
					{
						writer.WriteLine($"{item.Id},{EscapeCsvField(item.Name)},{EscapeCsvField(item.ExportDetail)}");
					}
				}
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[MasterDataViewer] CSV エクスポートに失敗: {ex.Message}");
			}
		}

		/// <summary>
		/// 現在表示中のマスターデータを XML でエクスポートします。
		/// </summary>
		public void ExportXml()
		{
			var items = this.Items;
			if (items == null || items.Count == 0) return;

			var dialog = new SaveFileDialog
			{
				Title = ResourceService.Current["MasterData_ExportXml"],
				Filter = ResourceService.Current["MasterData_XmlFilter"],
				FileName = $"MasterData_{this.SelectedCategory}_{DateTime.Now:yyyyMMdd_HHmmss}.xml",
			};

			if (dialog.ShowDialog() != true) return;

			// パス検証（無効文字・拡張子チェック）
			if (!IsValidExportPath(dialog.FileName, ".xml")) return;

			try
			{
				var document = new XDocument(
					new XDeclaration("1.0", "utf-8", "yes"),
					new XElement("MasterData",
						new XAttribute("Category", this.SelectedCategory ?? ""),
						new XAttribute("ExportedAt", DateTime.Now.ToString("o")),
						items.Select(item =>
							new XElement("Item",
								new XElement("Id", item.Id),
								new XElement("Name", item.Name ?? ""),
								new XElement("Detail", item.ExportDetail ?? "")
							)
						)
					)
				);

				document.Save(dialog.FileName);
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[MasterDataViewer] XML エクスポートに失敗: {ex.Message}");
			}
		}

		/// <summary>
		/// エクスポート先パスの妥当性を検証します。
		/// </summary>
		/// <param name="path">検証するファイルパス。</param>
		/// <param name="expectedExtension">期待する拡張子（例: ".csv"）。</param>
		/// <returns>パスが有効な場合 true。</returns>
		private static bool IsValidExportPath(string path, string expectedExtension)
		{
			if (string.IsNullOrWhiteSpace(path)) return false;

			// 無効文字チェック
			if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return false;

			// 拡張子チェック（大文字小文字を区別しない）
			if (!Path.GetExtension(path).Equals(expectedExtension, StringComparison.OrdinalIgnoreCase)) return false;

			return true;
		}

		/// <summary>
		/// CSV フィールドをエスケープします。カンマ・改行・ダブルクォートを含む場合はダブルクォートで囲みます。
		/// </summary>
		private static string EscapeCsvField(string field)
		{
			if (string.IsNullOrEmpty(field)) return "";

			if (field.IndexOfAny(CsvSpecialCharacters) >= 0)
			{
				return "\"" + field.Replace("\"", "\"\"") + "\"";
			}
			return field;
		}

		private string FormatShipName(ShipInfo ship)
		{
			// 読み仮名が空、またはハイフンのみの場合は非表示
			if (string.IsNullOrEmpty(ship.Kana) || ship.Kana.Trim() == "-")
			{
				return ship.Name;
			}
			return $"{ship.Name} ({ship.Kana})";
		}

		private string RemoveHtmlBreaks(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return text;
			}
			return HtmlBreakRegex.Replace(text, string.Empty);
		}

		private static MasterDataItemViewModel CreateItem(int id, string name, string detailKey, params object?[] values)
		{
			var japaneseFormat = Properties.Resources.ResourceManager.GetString(detailKey, CultureInfo.InvariantCulture)
				?? throw new InvalidOperationException($"Missing resource: {detailKey}");
			return new MasterDataItemViewModel(id, name,
				string.Format(ResourceService.Current[detailKey], values),
				string.Format(japaneseFormat, values));
		}

		// 局地戦闘機は命中/回避の欄が対爆/迎撃を表す
		private static MasterDataItemViewModel CreateEquipmentItem(SlotItemInfo x)
			=> x.Type == SlotItemType.局地戦闘機
				? CreateItem(x.Id, x.Name, "MasterData_InterceptorDetail", x.EquipType.Name, x.Firepower, x.Torpedo, x.AA, x.Armer, x.Interception, x.AntiBomber, x.ViewRange)
				: CreateItem(x.Id, x.Name, "MasterData_EquipmentDetail", x.EquipType.Name, x.Firepower, x.Torpedo, x.AA, x.Armer, x.Hit, x.Evade, x.ViewRange);

		private void UpdateItems()
		{
			var master = KanColleClient.Current.Master;
			if (master == null)
			{
				this.Items = null;
				this.IsLoaded = false;
				return;
			}

			this.IsLoaded = true;

			switch (this.SelectedCategory)
			{
				case "艦娘":
					this.Items = master.Ships.Values
						.Where(x => x.Id <= DeepSeaThreshold)
						.OrderBy(x => x.SortId)
						.Select(x => CreateItem(
							x.Id,
							this.FormatShipName(x),
							"MasterData_ShipDetail", x.ShipType.Name, x.HP, x.MaxArmer, x.MaxFirepower, x.MaxTorpedo, x.MaxAA))
						.ToList();
					break;

				case "深海棲艦":
					this.Items = master.Ships.Values
						.Where(x => x.Id > DeepSeaThreshold)
						.OrderBy(x => x.SortId)
						.Select(x => CreateItem(
							x.Id,
							this.FormatShipName(x),
							"MasterData_ShipDetail", x.ShipType.Name, x.HP, x.MaxArmer, x.MaxFirepower, x.MaxTorpedo, x.MaxAA))
						.ToList();
					break;

				case "艦種":
					this.Items = master.ShipTypes.Values
						.OrderBy(x => x.Id)
						.Select(x => CreateItem(
							x.Id,
							x.Name,
							"MasterData_SortDetail", x.SortNumber))
						.ToList();
					break;

				case "装備":
					this.Items = master.SlotItems.Values
						.Where(x => x.Id <= DeepSeaThreshold)
						.OrderBy(x => x.Id)
						.Select(CreateEquipmentItem)
						.ToList();
					break;

				case "深海装備":
					this.Items = master.SlotItems.Values
						.Where(x => x.Id > DeepSeaThreshold)
						.OrderBy(x => x.Id)
						.Select(CreateEquipmentItem)
						.ToList();
					break;

				case "装備タイプ":
					this.Items = master.SlotItemEquipTypes.Values
						.OrderBy(x => x.Id)
						.Select(x => new MasterDataItemViewModel(
							x.Id,
							x.Name,
							""))
						.ToList();
					break;

				case "消費アイテム":
					this.Items = master.UseItems.Values
						.OrderBy(x => x.Id)
						.Select(x => new MasterDataItemViewModel(
							x.Id,
							x.Name,
							""))
						.ToList();
					break;

				case "課金アイテム":
					this.Items = master.PayItems.Values
						.OrderBy(x => x.Id)
						.Select(x => CreateItem(
							x.Id,
							x.Name,
							"MasterData_PriceDetail", x.Price, this.RemoveHtmlBreaks(x.Description)))
						.ToList();
					break;

				case "任務 (遠征)":
					this.Items = master.Missions.Values
						.OrderBy(x => x.Id)
						.Select(x => new MasterDataItemViewModel(
							x.Id,
							x.Title,
							this.RemoveHtmlBreaks(x.Detail ?? "")))
						.ToList();
					break;

				case "海域":
					this.Items = master.MapAreas.Values
						.OrderBy(x => x.Id)
						.Select(x => new MasterDataItemViewModel(
							x.Id,
							x.Name,
							""))
						.ToList();
					break;

				case "マップ":
					this.Items = master.MapInfos.Values
						.OrderBy(x => x.Id)
						.Select(x => new MasterDataItemViewModel(
							x.Id,
							x.Name,
							$"{x.MapArea?.Name ?? "?"} / {x.OperationName} / {this.RemoveHtmlBreaks(x.OperationSummary)}"))
						.ToList();
					break;

				case "家具":
					this.Items = master.Furnitures.Values
						.OrderBy(x => x.Id)
						.Select(x => CreateItem(
							x.Id,
							x.Name,
							"MasterData_FurnitureDetail", x.Price, x.IsForSale ? "○" : "×", this.RemoveHtmlBreaks(x.Description)))
						.ToList();
					break;

				case "BGM":
					this.Items = master.BGMs.Values
						.OrderBy(x => x.Id)
						.Select(x => new MasterDataItemViewModel(
							x.Id,
							x.Name,
							this.RemoveHtmlBreaks(x.Detail ?? "")))
						.ToList();
					break;

				default:
					this.Items = null;
					break;
			}
		}
	}

	public class MasterDataCategory : INotifyPropertyChanged
	{
		private readonly string resourceKey;

		public string Key { get; }
		public string DisplayName => ResourceService.Current[this.resourceKey];
		public event PropertyChangedEventHandler? PropertyChanged;

		public MasterDataCategory(string key, string resourceKey)
		{
			this.Key = key;
			this.resourceKey = resourceKey;
		}

		public void RefreshDisplayName() => this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.DisplayName)));
	}

	/// <summary>
	/// マスターデータの 1 件分を表す ViewModel です。
	/// </summary>
	public class MasterDataItemViewModel
	{
		public int Id { get; }
		public string Name { get; }
		public string Detail { get; }
		public string ExportDetail { get; }

		public MasterDataItemViewModel(int id, string name, string detail, string? exportDetail = null)
		{
			this.Id = id;
			this.Name = name;
			this.Detail = detail;
			this.ExportDetail = exportDetail ?? detail;
		}
	}
}
