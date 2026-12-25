using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Grabacr07.KanColleWrapper.Models.Raw;

namespace Grabacr07.KanColleWrapper.Models
{
	public class SlotItem : RawDataWrapper<kcsapi_slotitem>, IIdentifiable
	{
		public int Id => this.RawData.api_id;

		public SlotItemInfo Info { get; private set; }

		public int Level => this.RawData.api_level;

		public string LevelText => GetLevelText(this.Level);

		public string NameWithLevel => FormatNameWithLevel(this.Info.Name, this.Level, this.Proficiency);

		public static string FormatNameWithLevel(string name, int level, int proficiency)
		{
			return $"{name}{(level >= 1 ? (" " + GetLevelText(level)) : "")}{(proficiency >= 1 ? (" " + GetProficiencyText(proficiency)) : "")}";
		}

		private static string GetLevelText(int level) => level >= 10 ? "★max" : level >= 1 ? ("★+" + level) : "";

		private static string GetProficiencyText(int proficiency) => proficiency >= 1 ? (" (熟練度 " + proficiency + ")") : "";

		public int Proficiency => this.RawData.api_alv;

		public string ProficiencyText => GetProficiencyText(this.Proficiency);

		internal SlotItem(kcsapi_slotitem rawData)
			: base(rawData)
		{
			var master = KanColleClient.Current.Master;
			this.Info = master?.SlotItems[this.RawData.api_slotitem_id] ?? SlotItemInfo.Dummy;
		}


		public void Remodel(int level, int masterId)
		{
			this.RawData.api_level = level;
			var master = KanColleClient.Current.Master;
			this.Info = master?.SlotItems[masterId] ?? SlotItemInfo.Dummy;

			this.RaisePropertyChanged(nameof(this.Info));
			this.RaisePropertyChanged(nameof(this.Level));
		}

		public override string ToString()
		{
			return $"ID = {this.Id}, Name = \"{this.Info.Name}\", Level = {this.Level}, Proficiency = {this.Proficiency}";
		}


		public static SlotItem Dummy { get; } = new SlotItem(new kcsapi_slotitem { api_slotitem_id = -1, });
	}
}
