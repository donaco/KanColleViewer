namespace Grabacr07.KanColleWrapper.Models
{
	/// <summary>
	/// 獲得した季節アイテムの表示を提供します。
	/// </summary>
	public static class UseItemDisplay
	{
		/// <summary>
		/// アイテム ID に対応する絵文字を取得します。対象外の場合は空文字を返します。
		/// </summary>
		public static string GetIcon(int? id) => id switch
		{
			(int)UseItemId.Saury => "🐟️",
			(int)UseItemId.Pumpkin => "🎃",
			(int)UseItemId.SetsubunBeans => "🥜",
			_ => string.Empty,
		};
	}
}
