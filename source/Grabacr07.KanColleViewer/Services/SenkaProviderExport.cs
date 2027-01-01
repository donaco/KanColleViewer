using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using Grabacr07.KanColleViewer.Composition;

namespace Grabacr07.KanColleViewer.Services
{
	[Export(typeof(ISenkaProvider))]
	[PartCreationPolicy(CreationPolicy.Shared)]
	public sealed class SenkaProviderExport : ISenkaProvider, ISenkaImportProvider, ISenkaAdditionalCorrectionProvider, ISenkaFractionalCorrectionProvider
	{
		public long? CurrentSenka => SenkaService.Current.CurrentSenka;

		public event EventHandler? SenkaChanged
		{
			add => SenkaService.Current.SenkaChanged += value;
			remove => SenkaService.Current.SenkaChanged -= value;
		}

		public IReadOnlyList<SenkaDataPoint> GetSenkaSeries(DateTimeOffset now, TimeSpan period)
			=> SenkaService.Current.GetSenkaSeries(now, period);

		public bool SetCurrentSenka(int value) => SenkaService.Current.SetCurrentSenka(value);

		public bool SetCurrentSenka(int value, int? special, int? carry)
			=> SenkaService.Current.SetCurrentSenka(value, special, carry);

		public bool SetCurrentSenka(decimal value, int? special, int? carry)
			=> SenkaService.Current.SetCurrentSenka(value, special, carry);

		public bool ImportSenkaSeries(IReadOnlyList<SenkaDataPoint> series)
			=> SenkaService.Current.ImportSenkaSeries(series);
	}
}
