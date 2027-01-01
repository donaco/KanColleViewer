namespace Grabacr07.KanColleViewer.Composition;

	/// <summary>
	/// プラグイン一覧に表示する名前と説明を、現在の言語で公開します。
	/// このインターフェイスは、KanColleViewer プラグインのコントラクト型です。
	/// </summary>
	[PluginFeature]
	public interface ILocalizedPluginInfo
	{
		/// <summary>
		/// 現在の言語のプラグイン名を取得します。
		/// </summary>
		string Title { get; }

		/// <summary>
		/// 現在の言語のプラグインの説明を取得します。
		/// </summary>
		string Description { get; }
}
