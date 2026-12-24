using System;
using System.Linq;
using GeoWar.Simulation;
using GeoWar.Tools;

namespace GeoWar.Tests
{
    // Tek miktar çarpanı: docs/RESOURCES.md 11. Çarpan büyüyünce sayılar büyür, denge değişmez.
    public static class QuantityBaseTests
    {
        private const int Factor = 100;
        private const int Days = 120;
        private const long StartingStock = 5000;
        private const long Unit = EconomyDefinition.MilliPerUnit;

        // Büyük çarpan küsuratı daha ince böldüğü için iki dünya birebir değil, bu paya kadar aynı kalır.
        private const double Tolerance = 0.01;

        // Yuvarlama bir siparişi bir gün kaydırabilir; fiyat bir günde en çok bu kadar oynar (PriceMaxStepPermille).
        private const double PriceTolerance = 0.02;

        private static Action<string, bool> _check;
        private static EconomyDefinition _one;
        private static EconomyDefinition _many;

        public static void Run(Action<string, bool> check)
        {
            _check = check;
            _one = EconomyJsonLoader.Load(1);
            _many = EconomyJsonLoader.Load(Factor);

            DataFileIsValid();
            AmountsAndMoneyGrowTogether();
            CountedProductsKeepTheirAmount();
            BalanceOnlyScalesAmounts();
            MilitaryNeedsGrow();
            DepositsKeepTheirDensity();
            WorldStaysInBalance();
        }

        private static void DataFileIsValid()
        {
            EconomyDefinition file = EconomyJsonLoader.Load();
            MilitaryDefinition military = EconomyJsonLoader.LoadMilitary(file);
            _check("base: dosyada yazılı", file.QuantityBase >= 1);
            _check("base: makine ve ekipman tane ile sayılır", file.ResourceScale[file.Machine] == 1 && military.EquipmentResources.All(resource => file.ResourceScale[resource] == 1));
        }

        private static void AmountsAndMoneyGrowTogether()
        {
            _check("base: girdiler", Scales(_one.InputMilliPerDay, _many.InputMilliPerDay, i => _many.ResourceScale[_many.InputResource[i]]));
            _check("base: ürünler", Scales(_one.OutputMilliPerDay, _many.OutputMilliPerDay, i => _many.ResourceScale[_many.OutputResource[i]]));
            _check("base: enerji", Scales(_one.EnergyMilliPerDay, _many.EnergyMilliPerDay, i => Factor));
            _check("base: şebeke", Scales(_one.GridCapacityMilli, _many.GridCapacityMilli, i => Factor)
                && Scales(_one.GridMoneyMilli, _many.GridMoneyMilli, i => Factor) && _one.GridDaysPermille.SequenceEqual(_many.GridDaysPermille)
                && Scales(_one.GridMaterialMilli, _many.GridMaterialMilli, i => _many.ResourceScale[_many.GridMaterialResource[i]]));
            _check("base: tesis bedeli", Scales(_one.BuildingMoneyMilli, _many.BuildingMoneyMilli, i => Factor)
                && Scales(_one.BuildingMaterialMilli, _many.BuildingMaterialMilli, i => _many.ResourceScale[_many.BuildingMaterialResource[i]]));
            _check("base: süreler değişmez", _one.BuildingUpgradeBaseDays.SequenceEqual(_many.BuildingUpgradeBaseDays)
                && _one.Balance.BuildDays == _many.Balance.BuildDays && _one.Balance.DemolishDays == _many.Balance.DemolishDays);
        }

        private static void CountedProductsKeepTheirAmount()
        {
            int tank = _many.ResourceIndex("tank");
            int steel = _many.ResourceIndex("steel");
            int recipe = _many.RecipeIndex("tank");
            _check("base: fabrika yine 5 günde tek tank üretir", _many.OutputMilliPerDay[_many.OutputStart[recipe]] == Unit / 5);
            _check("base: tankın çeliği artar", _many.InputMilliPerDay[_many.InputStart[recipe]] == _one.InputMilliPerDay[_one.InputStart[recipe]] * Factor);
            _check("base: tankın fiyatı artar, çeliğin birim fiyatı aynı kalır", _many.BasePriceMilli[tank] == _one.BasePriceMilli[tank] * Factor
                && _many.BasePriceMilli[steel] == _one.BasePriceMilli[steel]);
            _check("base: sefer çeliği daha çok, tankı aynı sayıda taşır", _many.TripMilli(0, steel) == _one.TripMilli(0, steel) * Factor
                && _many.TripMilli(0, tank) == _one.TripMilli(0, tank));
        }

        private static void BalanceOnlyScalesAmounts()
        {
            BalanceData one = _one.Balance;
            BalanceData many = _many.Balance;
            _check("base: vergi, yardım, arama bedeli ve en küçük teklif", many.TaxIncomePerMillionPerPercent == one.TaxIncomePerMillionPerPercent * Factor
                && many.AidCostMilliPerMillion == one.AidCostMilliPerMillion * Factor
                && many.SurveyMoney == one.SurveyMoney * Factor
                && many.MarketMinOfferValue == one.MarketMinOfferValue * Factor);
            _check("base: halkın ve fabrikanın tüketimi", many.FoodMilliPerMillion == one.FoodMilliPerMillion * Factor
                && many.GoodsMilliPerMillion == one.GoodsMilliPerMillion * Factor
                && many.PopulationEnergyMilliPerMillion == one.PopulationEnergyMilliPerMillion * Factor
                && many.FactorySpareMilli == one.FactorySpareMilli * Factor
                && many.FactoryEnergyNeedMilli == one.FactoryEnergyNeedMilli * Factor);

            // Geri kalan alanlar gün, oran veya sınırdır; çarpılan alan sayısı değişirse bu kontrol uyarır.
            const int scaledFields = 9;
            int changed = typeof(BalanceData).GetFields().Count(field => !field.GetValue(one).Equals(field.GetValue(many)));
            _check("base: gün, oran ve sınırlar değişmez", changed == scaledFields);
        }

        private static void MilitaryNeedsGrow()
        {
            MilitaryDefinition one = EconomyJsonLoader.LoadMilitary(_one);
            MilitaryDefinition many = EconomyJsonLoader.LoadMilitary(_many);
            int[] counts = one.Parts.Select(part => part.Step).ToArray();
            UnitStats before = one.StatsOf(counts);
            UnitStats after = many.StatsOf(counts);
            _check("base: birliğin gıdası, yakıtı ve mühimmatı artar", after.FoodMilli == before.FoodMilli * Factor
                && after.FuelMovingMilli == before.FuelMovingMilli * Factor && after.FuelIdleMilli == before.FuelIdleMilli * Factor
                && after.AmmoMilli == before.AmmoMilli * Factor);
            _check("base: birliğin gücü aynı kalır", after.AttackMilli == before.AttackMilli
                && after.DefenseMilli == before.DefenseMilli);
        }

        private static void DepositsKeepTheirDensity()
        {
            _check("base: maden yoğunluğu aynı kalır", Density(_one) == Density(_many) && Density(_one) > EconomyDefinition.Permille);
        }

        private static int Density(EconomyDefinition definition)
        {
            var data = new DepositData
            {
                Resources = new System.Collections.Generic.List<DepositResourceData>
                {
                    new DepositResourceData
                    {
                        Building = "oil_well",
                        WorldCapacity = 300,
                        Countries = new System.Collections.Generic.List<DepositCountryData>
                        {
                            new DepositCountryData
                            {
                                Country = "AA",
                                SharePermille = EconomyDefinition.Permille,
                                Provinces = new System.Collections.Generic.List<DepositProvinceData>
                                {
                                    new DepositProvinceData { Id = "AA-1", SharePermille = EconomyDefinition.Permille }
                                }
                            }
                        }
                    }
                }
            };
            int[] densities = DepositTable.ForCities(definition, data, new[] { "AA" }, new byte[] { 0 }, new[] { "AA-1" }, 1);
            return densities[definition.BuildingIndex("oil_well")];
        }

        private static void WorldStaysInBalance()
        {
            WorldState one = NewWorld(_one);
            WorldState many = NewWorld(_many);
            int steel = _one.ResourceIndex("steel");
            _check("base: başlangıç parası ve stoğu artar", many.Money[0] == one.Money[0] * Factor && many.Stock[steel] == one.Stock[steel] * Factor);
            _check("base: başlangıçtaki makine sayısı aynı kalır", many.Stock[_many.Machine] == one.Stock[_one.Machine]);

            for (int day = 0; day < Days; day++)
            {
                EconomySimulator.AdvanceDay(_one, one);
                EconomySimulator.AdvanceDay(_many, many);
            }

            double money = Difference(one.Money.Sum() * (double)Factor, many.Money.Sum());
            double people = Difference(one.Population.Sum(), many.Population.Sum());
            double price = Enumerable.Range(0, _one.ResourceCount).Max(resource =>
                Difference(one.PriceMilli[resource] * (double)Factor / _many.ResourceScale[resource], many.PriceMilli[resource]));
            double stock = Enumerable.Range(0, _one.ResourceCount).Max(resource =>
                Difference(Total(one, resource) * _many.ResourceScale[resource], Total(many, resource)));
            Console.WriteLine("base farkı: para {0:P3}, nüfus {1:P3}, fiyat {2:P3}, stok {3:P3}", money, people, price, stock);
            _check("base: " + Days + " gün sonra para aynı oranda", money < Tolerance);
            _check("base: " + Days + " gün sonra nüfus aynı", people < Tolerance);
            _check("base: " + Days + " gün sonra fiyatlar aynı oranda", price < PriceTolerance);
            _check("base: " + Days + " gün sonra stoklar aynı oranda", stock < Tolerance);
            _check("base: sayı taşması yok", many.Money.All(value => value >= 0) && many.Stock.All(value => value >= 0));
        }

        private static WorldState NewWorld(EconomyDefinition definition)
        {
            InitialCountryData start = EconomyJsonLoader.LoadInitial()[InitialData.SharedName];
            return WorldGenerator.Create(definition, new WorldGeneratorSettings
            {
                CountryCount = 8,
                CityCount = 160,
                StartingStockUnits = StartingStock,
                StartingMoney = start.Money * Unit
            });
        }

        private static double Total(WorldState world, int resource)
        {
            double total = 0;
            for (int country = 0; country < world.CountryCount; country++)
            {
                int index = country * world.ResourceCount + resource;
                total += world.Stock[index] + world.OfferMilli[index] + world.InTransitMilli[index];
            }

            return total;
        }

        private static double Difference(double expected, double actual)
        {
            return Math.Abs(expected - actual) / Math.Max(1, Math.Abs(expected));
        }

        private static bool Scales(long[] one, long[] many, Func<int, long> factor)
        {
            // Güne bölünen miktar binde bire kesilir; büyük çarpanda kesilen pay daha küçüktür.
            return one.Length == many.Length && Enumerable.Range(0, one.Length).All(i => many[i] >= one[i] * factor(i) && many[i] < (one[i] + 1) * factor(i));
        }
    }
}
