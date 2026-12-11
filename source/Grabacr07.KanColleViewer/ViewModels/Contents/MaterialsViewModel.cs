using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;
using Grabacr07.KanColleViewer.Composition;
using Grabacr07.KanColleViewer.Infrastructure.Lifetime;
using Grabacr07.KanColleViewer.Models;
using Grabacr07.KanColleViewer.Models.Settings;
using Grabacr07.KanColleViewer.Services;
using Grabacr07.KanColleWrapper;
using Grabacr07.KanColleWrapper.Models;
using Kcv.Mvvm;

using Grabacr07.KanColleViewer.Infrastructure.Mvvm;
namespace Grabacr07.KanColleViewer.ViewModels.Contents
{
	public class MaterialsViewModel : ViewModelBase
	{
		public Materials Model { get; }

		public ObservableCollection<MaterialViewModel> Values { get; }

		#region SelectedItem1 変更通知プロパティ

		private MaterialViewModel? _SelectedItem1;

		public MaterialViewModel? SelectedItem1
		{
			get { return this._SelectedItem1; }
			set
			{
				if (this._SelectedItem1 != value)
				{
					this._SelectedItem1 = value;
					this.RaisePropertyChanged();
					KanColleSettings.DisplayMaterial1.Value = value?.Key ?? string.Empty;
				}
			}
		}

		#endregion

		#region SelectedItem2 変更通知プロパティ

		private MaterialViewModel? _SelectedItem2;

		public MaterialViewModel? SelectedItem2
		{
			get { return this._SelectedItem2; }
			set
			{
				if (this._SelectedItem2 != value)
				{
					this._SelectedItem2 = value;
					this.RaisePropertyChanged();
					KanColleSettings.DisplayMaterial2.Value = value?.Key ?? string.Empty;
				}
			}
		}

		#endregion

		public MaterialsViewModel()
		{
			this.Model = KanColleClient.Current.Homeport.Materials;

			var fuel = new MaterialViewModel(nameof(Materials.Fuel), "Materials_Fuel").AddTo(this);
			this.Model.Subscribe(fuel.Key, () => fuel.Value = this.Model.Fuel).AddTo(this);

			var ammunition = new MaterialViewModel(nameof(Materials.Ammunition), "Materials_Ammunition").AddTo(this);
			this.Model.Subscribe(ammunition.Key, () => ammunition.Value = this.Model.Ammunition).AddTo(this);

			var steel = new MaterialViewModel(nameof(Materials.Steel), "Materials_Steel").AddTo(this);
			this.Model.Subscribe(steel.Key, () => steel.Value = this.Model.Steel).AddTo(this);

			var bauxite = new MaterialViewModel(nameof(Materials.Bauxite), "Materials_Bauxite").AddTo(this);
			this.Model.Subscribe(bauxite.Key, () => bauxite.Value = this.Model.Bauxite).AddTo(this);

			var develop = new MaterialViewModel(nameof(Materials.DevelopmentMaterials), "Materials_DevelopmentMaterials").AddTo(this);
			this.Model.Subscribe(develop.Key, () => develop.Value = this.Model.DevelopmentMaterials).AddTo(this);

			var repair = new MaterialViewModel(nameof(Materials.InstantRepairMaterials), "Materials_InstantRepairMaterials").AddTo(this);
			this.Model.Subscribe(repair.Key, () => repair.Value = this.Model.InstantRepairMaterials).AddTo(this);

			var build = new MaterialViewModel(nameof(Materials.InstantBuildMaterials), "Materials_InstantBuildMaterials").AddTo(this);
			this.Model.Subscribe(build.Key, () => build.Value = this.Model.InstantBuildMaterials).AddTo(this);

			var improvement = new MaterialViewModel(nameof(Materials.ImprovementMaterials), "Materials_ImprovementMaterials").AddTo(this);
			this.Model.Subscribe(improvement.Key, () => improvement.Value = this.Model.ImprovementMaterials).AddTo(this);

			this.Values = new ObservableCollection<MaterialViewModel>
			{
				fuel,
				ammunition,
				steel,
				bauxite,
				develop,
				repair,
				build,
				improvement,
			};

			var senka = new MaterialViewModel("Senka", "Materials_Senka", isSenka: true).AddTo(this);
			var senkaProvider = SenkaService.Current;
			var itemyard = KanColleClient.Current.Homeport.Itemyard;
			var baseMaterialCount = this.Values.Count;
			var useItems = new[]
			{
				(Id: UseItemId.RemodelingBlueprint, HideWhenZero: false),
				(Id: UseItemId.ActionReport, HideWhenZero: false),
				(Id: UseItemId.ArsenalResources, HideWhenZero: false),
				(Id: UseItemId.OverseasShipTechnology, HideWhenZero: false),
				(Id: UseItemId.NewAircraftBlueprint, HideWhenZero: false),
				(Id: UseItemId.NewGunArmamentMaterial, HideWhenZero: false),
				(Id: UseItemId.NewAerialArmamentMaterial, HideWhenZero: false),
				(Id: UseItemId.NewRocketDevelopmentMaterial, HideWhenZero: false),
				(Id: UseItemId.NewArmamentMaterial, HideWhenZero: false),
				(Id: UseItemId.HishiMochi, HideWhenZero: true),
				(Id: UseItemId.Saury, HideWhenZero: true),
				(Id: UseItemId.SetsubunBeans, HideWhenZero: true),
				(Id: UseItemId.Pumpkin, HideWhenZero: true),
				(Id: UseItemId.TeruTeruBozu, HideWhenZero: true),
			}.Select(x => (x.Id, x.HideWhenZero, ViewModel: new MaterialViewModel($"UseItem_{(int)x.Id}", $"Materials_{x.Id}").AddTo(this))).ToArray();

			void UpdateUseItems()
			{
				var insertIndex = baseMaterialCount;
				foreach (var item in useItems)
				{
					item.ViewModel.Value = itemyard.GetUseItemCount(item.Id);
					if (!item.HideWhenZero || item.ViewModel.Value != 0)
					{
						if (!this.Values.Contains(item.ViewModel)) this.Values.Insert(insertIndex, item.ViewModel);
						insertIndex++;
					}
					else if (this.Values.Contains(item.ViewModel))
					{
						if (this.SelectedItem1 == item.ViewModel) this.SelectedItem1 = repair;
						if (this.SelectedItem2 == item.ViewModel) this.SelectedItem2 = build;
						this.Values.Remove(item.ViewModel);
					}
				}
			}

			UpdateUseItems();
			this.Values.Add(senka);
			void UpdateSenka() => this.InvokeOnUIDispatcher(() => senka.SenkaValue = senkaProvider.CurrentSenkaExact);
			EventHandler senkaChangedHandler = (_, _) => UpdateSenka();
			senkaProvider.SenkaChanged += senkaChangedHandler;
			this.CompositeDisposable.Add(new DelegateDisposable(() => senkaProvider.SenkaChanged -= senkaChangedHandler));
			this.CompositeDisposable.Add(Observable.Interval(TimeSpan.FromMinutes(1)).Subscribe(_ => UpdateSenka()));
			UpdateSenka();
			this._SelectedItem1 = this.Values.FirstOrDefault(x => x.Key == KanColleSettings.DisplayMaterial1) ?? repair;
			this._SelectedItem2 = this.Values.FirstOrDefault(x => x.Key == KanColleSettings.DisplayMaterial2) ?? build;

			var firstUseItemsUpdate = true;
			System.ComponentModel.PropertyChangedEventHandler itemyardChangedHandler = (s, e) =>
			{
				if (e.PropertyName != nameof(Itemyard.UseItems)) return;
				UpdateUseItems();
				if (firstUseItemsUpdate)
				{
					firstUseItemsUpdate = false;
					this.SelectedItem1 = this.Values.FirstOrDefault(x => x.Key == KanColleSettings.DisplayMaterial1) ?? this.SelectedItem1;
					this.SelectedItem2 = this.Values.FirstOrDefault(x => x.Key == KanColleSettings.DisplayMaterial2) ?? this.SelectedItem2;
				}
			};
			itemyard.PropertyChanged += itemyardChangedHandler;
			this.CompositeDisposable.Add(new DelegateDisposable(() => itemyard.PropertyChanged -= itemyardChangedHandler));
		}

		public class MaterialViewModel : ViewModelBase
		{
			private readonly string resourceKey;
			private readonly bool isSenka;
			private double? _SenkaValue;

			public string Key { get; }

			public string Display => ResourceService.Current[this.resourceKey];

			public string ValueText => this.isSenka
				? this.SenkaValue is double senka ? Math.Truncate(SenkaDisplay.Round(senka)).ToString("N0") : "—"
				: this.Value.ToString();

			public double? SenkaValue
			{
				get => _SenkaValue;
				set
				{
					if (_SenkaValue == value) return;
					_SenkaValue = value;
					this.RaisePropertyChanged();
					this.RaisePropertyChanged(nameof(this.ValueText));
				}
			}

			#region Value 変更通知プロパティ

			private int _Value;

			public int Value
			{
				get { return this._Value; }
				set
				{
					if (this._Value != value)
					{
						this._Value = value;
						this.RaisePropertyChanged();
						this.RaisePropertyChanged(nameof(this.ValueText));
					}
				}
			}

			#endregion

			public MaterialViewModel(string key, string resourceKey, bool isSenka = false)
			{
				this.Key = key;
				this.resourceKey = resourceKey;
				this.isSenka = isSenka;

				System.ComponentModel.PropertyChangedEventHandler cultureChangedHandler = (s, e) =>
				{
					if (e.PropertyName == nameof(ResourceService.Resources))
					{
						this.RaisePropertyChanged(nameof(this.Display));
						this.RaisePropertyChanged(nameof(this.ValueText));
					}
				};
				ResourceService.Current.PropertyChanged += cultureChangedHandler;
				this.CompositeDisposable.Add(new DelegateDisposable(() => ResourceService.Current.PropertyChanged -= cultureChangedHandler));
			}
		}
	}
}
