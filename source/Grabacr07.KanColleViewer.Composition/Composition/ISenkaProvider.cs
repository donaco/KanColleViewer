using System;
using System.Collections.Generic;

namespace Grabacr07.KanColleViewer.Composition;

/// <summary>
/// 推定戦果を KanColleViewer の画面へ公開するプラグイン機能です。
/// </summary>
[PluginFeature]
public interface ISenkaProvider
{
	/// <summary>現在の推定戦果を整数で取得します。未記録の場合は null です。</summary>
	long? CurrentSenka { get; }

	/// <summary>指定期間の推定戦果の時系列を取得します。</summary>
	IReadOnlyList<SenkaDataPoint> GetSenkaSeries(DateTimeOffset now, TimeSpan period);

	/// <summary>現在の推定戦果を 0～9999 の整数に修正します。保存できなかった場合は false です。</summary>
	bool SetCurrentSenka(int value);

	/// <summary>推定戦果が更新されたときに発生します。</summary>
	event EventHandler? SenkaChanged;
}

/// <summary>特別戦果と年間引き継ぎの未記録分の補正に対応するプロバイダーです。</summary>
public interface ISenkaAdditionalCorrectionProvider
{
	/// <summary>現在値を修正し、指定された未記録分を上書きします。null は変更しません。</summary>
	bool SetCurrentSenka(int value, int? special, int? carry);
}

/// <summary>小数第２位までの現在戦果の修正に対応するプロバイダーです。</summary>
public interface ISenkaFractionalCorrectionProvider
{
	/// <summary>現在値を 0～9999.99 に修正し、指定された未記録分を上書きします。null は変更しません。</summary>
	bool SetCurrentSenka(decimal value, int? special, int? carry);
}

/// <summary>推定戦果系列のインポートに対応するプロバイダーです。</summary>
public interface ISenkaImportProvider
{
	/// <summary>インポートした推定戦果系列を保存します。履歴を利用できない場合は false を返します。</summary>
	bool ImportSenkaSeries(IReadOnlyList<SenkaDataPoint> series);
}

/// <summary>推定戦果を表示するときの丸め処理です。</summary>
public static class SenkaDisplay
{
	/// <summary>小数第３位を四捨五入します。</summary>
	public static double Round(double value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}

/// <summary>推定戦果のグラフ表示点です。</summary>
public sealed record SenkaDataPoint(DateTime Time, double Value);
