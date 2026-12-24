using System;
using System.Linq;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Şebeke seviyesi, enerji dağıtımı ve enerji ekranının sorguları: docs/ENERGY.md 5, 6 ve 7.
    public static class EnergyTests
    {
        private const int Player = 0;
        private const long Unit = EconomyDefinition.MilliPerUnit;
        private const int Permille = EconomyDefinition.Permille;
        private const int SlotsPerCity = 6;

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;

            LevelsFollowTheRules();
            NewCountriesStartAtTheFirstLevel();
            UpgradeStartsWithOneCity();
            UpgradeNeedsEveryCost();
            DurationGrowsWithCitiesAndLevel();
            CapacityGrowsCityByCity();
            WorkWaitsForTheNextCity();
            WorkStopsWithoutCities();
            LastLevelStops();
            HigherLevelDeliversMore();
            EqualShareGivesBothTheSameRatio();
            FactoriesFirstFillsFactories();
            PeopleFirstFillsPeople();
            EnoughEnergyFillsBoth();
            NoDemandIsNotAShortage();
            PrioritySlowsOnlyTheOtherSide();
            PriorityChangesTheScreenAtOnce();
            DayRecordsTheFlow();
            FactoryDemandGrowsWithLevel();
            PlantsAreCountedByState();
            PlantsAreSortedByOutput();
            ChecksumSeesTheGrid();
        }

        private static void LevelsFollowTheRules()
        {
            _check("şebeke: 5 seviye", _definition.GridLevelCount == 5);
            _check("şebeke: ilk seviye bedelsiz", _definition.GridMaterialStart[1] == _definition.GridMaterialStart[0]);

            bool improves = true;
            bool costs = true;
            int[] materials = new[] { "steel", "cement", "iron", "chemical", "chrome" }.Select(_definition.ResourceIndex).ToArray();
            for (int level = 1; level < _definition.GridLevelCount; level++)
            {
                improves &= _definition.GridCapacityMilli[level] > _definition.GridCapacityMilli[level - 1];
                improves &= _definition.GridLossPermille[level] < _definition.GridLossPermille[level - 1];
                int start = _definition.GridMaterialStart[level];
                costs &= materials.OrderBy(resource => resource).SequenceEqual(_definition.GridMaterialResource.Skip(start).Take(_definition.GridMaterialStart[level + 1] - start).OrderBy(resource => resource));
                costs &= _definition.GridMoneyMilli[level] > _definition.GridMoneyMilli[level - 1];
            }

            _check("şebeke: her seviye kapasiteyi artırır, kaybı düşürür", improves);
            _check("şebeke: geliştirme beş malzeme ve nakit ister", costs);
        }

        private static void NewCountriesStartAtTheFirstLevel()
        {
            var settings = new WorldGeneratorSettings { CountryCount = 2, CityCount = 4, FacilitiesPerCity = 1, Seed = 4 };
            WorldState world = WorldGenerator.Create(_definition, settings);

            _check("şebeke: ülke birinci seviyede başlar", world.GridLevel[1] == EnergyCommands.FirstGridLevel);
            _check("şebeke: başlangıç kapasitesi veriden gelir", world.GridCapacityMilli[1] == _definition.GridCapacityMilli[0]);
            _check("şebeke: başlangıç kaybı veriden gelir", world.GridLossPermille[1] == _definition.GridLossPermille[0]);
            _check("dağıtım: varsayılan eşit", world.CountryEnergyPriority[1] == EnergyPriority.Equal);
        }

        private static void UpgradeStartsWithOneCity()
        {
            WorldState world = MakeWorld();
            FillForGrid(world, 1);
            long money = GridUpgrades.CityMoneyMilli(_definition, world, Player);

            bool done = GridUpgrades.TryStart(_definition, world, Player);

            _check("geliştirme: başlar, seviye hemen değişmez", done && GridUpgrades.IsRunning(world, Player) && world.GridLevel[Player] == EnergyCommands.FirstGridLevel);
            _check("geliştirme: kapasite başta aynı", world.GridCapacityMilli[Player] == _definition.GridCapacityMilli[0]);
            _check("geliştirme: ilk şehrin malzemesi düşer", GridResources().All(resource => world.Stock[resource] == 0));
            _check("geliştirme: ilk şehrin nakdi düşer", money > 0 && world.Money[Player] == 0);
            _check("geliştirme: sürerken ikincisi başlamaz", !GridUpgrades.TryStart(_definition, world, Player));
        }

        private static void UpgradeNeedsEveryCost()
        {
            foreach (int resource in GridResources())
            {
                WorldState world = MakeWorld();
                FillForGrid(world, 1);
                world.Stock[resource]--;
                long left = world.Stock[resource];
                _check("geliştirme: eksik malzemeyle başlamaz (" + _definition.ResourceKeys[resource] + ")",
                    !GridUpgrades.TryStart(_definition, world, Player) && world.Stock[resource] == left && !GridUpgrades.IsRunning(world, Player));
            }

            WorldState poor = MakeWorld();
            FillForGrid(poor, 1);
            poor.Money[Player]--;
            _check("geliştirme: eksik nakitle başlamaz", !GridUpgrades.TryStart(_definition, poor, Player)
                && GridUpgrades.MissingForCity(_definition, poor, Player) == GridUpgrades.MoneyMissing);
        }

        private static void DurationGrowsWithCitiesAndLevel()
        {
            WorldState world = MakeWorld();
            BalanceData balance = _definition.Balance;
            int Days(int index, int cities) => OrderCosts.GridDays(_definition, world, Player, index, cities);

            _check("geliştirme süresi: taban ve şehir payı", Days(1, 5) == balance.GridBaseDays + 5 * balance.GridDaysPerCity);
            _check("geliştirme süresi: şehirle uzar", Days(1, 81) > Days(1, 5));
            _check("geliştirme süresi: seviyeyle uzar", Days(2, 5) > Days(1, 5) && Days(3, 5) > Days(2, 5) && Days(4, 5) > Days(3, 5));
        }

        private static void CapacityGrowsCityByCity()
        {
            WorldState world = MakeWorld(4);
            FillForGrid(world, 4);
            int days = GridUpgrades.TotalDays(_definition, world, Player);
            GridUpgrades.TryStart(_definition, world, Player);

            Advance(world, days / 2);
            _check("geliştirme: sürenin yarısında şehirlerin yarısı biter", GridUpgrades.FinishedCities(world, Player) == 2);
            _check("geliştirme: kapasite biten şehirlerin oranında artar", world.GridCapacityMilli[Player] == (_definition.GridCapacityMilli[0] + _definition.GridCapacityMilli[1]) / 2);
            _check("geliştirme: kayıp biten şehirlerin oranında düşer", world.GridLossPermille[Player] == _definition.GridLossPermille[0] - (_definition.GridLossPermille[0] - _definition.GridLossPermille[1]) / 2);

            Advance(world, days - days / 2);
            _check("geliştirme: süre dolunca seviye çıkar", world.GridLevel[Player] == 2 && !GridUpgrades.IsRunning(world, Player));
            _check("geliştirme: sonunda kapasite ve kayıp yeni seviyenin", world.GridCapacityMilli[Player] == _definition.GridCapacityMilli[1] && world.GridLossPermille[Player] == _definition.GridLossPermille[1]);
            _check("geliştirme: her şehir bir kez ödenir", GridResources().All(resource => world.Stock[resource] == 0) && world.Money[Player] == 0);
        }

        private static void WorkWaitsForTheNextCity()
        {
            WorldState world = MakeWorld(4);
            FillForGrid(world, 1);
            int days = GridUpgrades.TotalDays(_definition, world, Player);
            GridUpgrades.TryStart(_definition, world, Player);
            Advance(world, days);

            _check("geliştirme: sıradaki şehrin bedeli yoksa bekler", GridUpgrades.FinishedCities(world, Player) == 1 && GridUpgrades.WaitingFor(_definition, world, Player) != GridUpgrades.NothingMissing);
            int left = GridUpgrades.DaysLeft(world, Player);

            FillForGrid(world, 3);
            _check("geliştirme: bedel gelince beklemez", GridUpgrades.WaitingFor(_definition, world, Player) == GridUpgrades.NothingMissing);
            Advance(world, left);
            _check("geliştirme: kaldığı yerden sürüp biter", world.GridLevel[Player] == 2);
        }

        private static void WorkStopsWithoutCities()
        {
            WorldState world = MakeWorld(4);
            FillForGrid(world, 4);
            GridUpgrades.TryStart(_definition, world, Player);
            Advance(world, GridUpgrades.TotalDays(_definition, world, Player) / 2);
            world.CountryCityStart[1] = 0;
            Advance(world, 1);

            _check("geliştirme: şehri kalmayan ülkede iş kapanır", !GridUpgrades.IsRunning(world, Player) && world.GridCapacityMilli[Player] == _definition.GridCapacityMilli[0]);
        }

        private static void LastLevelStops()
        {
            WorldState world = MakeWorld();
            EnergyCommands.SetGridLevel(_definition, world, Player, _definition.GridLevelCount);

            _check("geliştirme: son seviyede istek yok", GridResources().All(resource => GridUpgrades.CityNeedMilli(_definition, world, Player, resource) == 0));
            _check("geliştirme: son seviyeden öteye gidilmez", !GridUpgrades.TryStart(_definition, world, Player) && world.GridLevel[Player] == _definition.GridLevelCount);
        }

        private static void Advance(WorldState world, int days)
        {
            for (int day = 0; day < days; day++)
            {
                GridUpgrades.AdvanceDay(_definition, world, Player);
            }
        }

        private static int[] GridResources()
        {
            return _definition.GridMaterialResource.Distinct().ToArray();
        }

        // Tam bu kadar şehre yetecek malzeme ve nakit.
        private static void FillForGrid(WorldState world, int cities)
        {
            foreach (int resource in GridResources())
            {
                world.Stock[resource] = GridUpgrades.CityNeedMilli(_definition, world, Player, resource) * cities;
            }

            world.Money[Player] = GridUpgrades.CityMoneyMilli(_definition, world, Player) * cities;
        }

        private static void HigherLevelDeliversMore()
        {
            WorldState low = MakeWorld();
            WorldState high = MakeWorld();
            EnergyCommands.SetGridLevel(_definition, high, Player, 3);
            Place(low, 0, "dam");
            Place(high, 0, "dam");

            EconomySimulator.AdvanceCountry(_definition, low, Player);
            EconomySimulator.AdvanceCountry(_definition, high, Player);

            _check("şebeke: üst seviyede daha az kayıp", high.EnergyDeliveredMilli[Player] > low.EnergyDeliveredMilli[Player]);
        }

        private static void EqualShareGivesBothTheSameRatio()
        {
            EnergyCommands.Share(EnergyPriority.Equal, 100 * Unit, 100 * Unit, 100 * Unit, out int people, out int factories);
            _check("dağıtım: eşitte ikisi aynı oran", people == 500 && factories == 500);
        }

        private static void FactoriesFirstFillsFactories()
        {
            EnergyCommands.Share(EnergyPriority.Factories, 100 * Unit, 80 * Unit, 80 * Unit, out int people, out int factories);
            _check("dağıtım: önce fabrikalar tam alır", factories == Permille);
            _check("dağıtım: kalanı halka gider", people == 250);

            EnergyCommands.Share(EnergyPriority.Factories, 50 * Unit, 80 * Unit, 80 * Unit, out people, out factories);
            _check("dağıtım: yetmeyen enerji fabrikalarda biter", factories == 625 && people == 0);
        }

        private static void PeopleFirstFillsPeople()
        {
            EnergyCommands.Share(EnergyPriority.People, 100 * Unit, 80 * Unit, 80 * Unit, out int people, out int factories);
            _check("dağıtım: önce halk tam alır", people == Permille);
            _check("dağıtım: kalanı fabrikalara gider", factories == 250);
        }

        private static void EnoughEnergyFillsBoth()
        {
            foreach (EnergyPriority priority in new[] { EnergyPriority.Equal, EnergyPriority.Factories, EnergyPriority.People })
            {
                EnergyCommands.Share(priority, 200 * Unit, 80 * Unit, 80 * Unit, out int people, out int factories);
                _check("dağıtım: enerji yetince ikisi de tam (" + priority + ")", people == Permille && factories == Permille);
            }
        }

        private static void NoDemandIsNotAShortage()
        {
            EnergyCommands.Share(EnergyPriority.Factories, 0, 0, 0, out int people, out int factories);
            _check("dağıtım: talep yoksa eksik de yok", people == Permille && factories == Permille);
        }

        private static void PrioritySlowsOnlyTheOtherSide()
        {
            WorldState factoriesFirst = MakeShortWorld(EnergyPriority.Factories);
            WorldState peopleFirst = MakeShortWorld(EnergyPriority.People);

            EconomySimulator.AdvanceCountry(_definition, factoriesFirst, Player);
            EconomySimulator.AdvanceCountry(_definition, peopleFirst, Player);

            _check("dağıtım: fabrika önceliğinde fabrika tam hız", factoriesFirst.EnergyFactoryPermille[Player] == Permille);
            _check("dağıtım: halk önceliğinde fabrika yavaş", peopleFirst.EnergyFactoryPermille[Player] < Permille);
            _check("dağıtım: üretim fabrika oranını izler", factoriesFirst.FacilityOutputSpeedPermille[1] > peopleFirst.FacilityOutputSpeedPermille[1]);
            _check("dağıtım: memnuniyet halk oranını izler", peopleFirst.Satisfaction[0] > factoriesFirst.Satisfaction[0]);
            _check("dağıtım: genel oran öncelikten etkilenmez", factoriesFirst.EnergyRatioPermille[Player] == peopleFirst.EnergyRatioPermille[Player]);
        }

        private static void PriorityChangesTheScreenAtOnce()
        {
            WorldState world = MakeShortWorld(EnergyPriority.Equal);
            EconomySimulator.AdvanceCountry(_definition, world, Player);
            int before = world.EnergyFactoryPermille[Player];

            EnergyCommands.SetPriority(world, Player, EnergyPriority.Factories);

            _check("dağıtım: oran hemen yazılır", world.EnergyFactoryPermille[Player] > before);
        }

        private static void DayRecordsTheFlow()
        {
            WorldState world = MakeWorld();
            world.GridCapacityMilli[Player] = Unit;
            world.GridLossPermille[Player] = 200;
            Place(world, 0, "dam");
            Place(world, 1, "steel_factory");

            EconomySimulator.AdvanceCountry(_definition, world, Player);

            _check("akış: üretim yazılır", world.EnergyProducedMilli[Player] == 2 * Unit);
            _check("akış: kapasite üstü boşa gider", EnergyReport.WastedMilli(world, Player) == Unit);
            _check("akış: kayıp kapasiteden düşülür", EnergyReport.LostMilli(world, Player) == Unit / 5);
            _check("akış: ulaşan yazılır", world.EnergyDeliveredMilli[Player] == Unit * 4 / 5);
            _check("akış: fabrika talebi yazılır", world.EnergyFactoryDemandMilli[Player] == _definition.Balance.FactoryEnergyNeedMilli);
        }

        private static void FactoryDemandGrowsWithLevel()
        {
            BalanceData balance = _definition.Balance;
            WorldState world = MakeWorld();
            Place(world, 0, "steel_factory");
            Place(world, 1, "steel_factory");
            world.FacilityLevel[1] = 3;

            EconomySimulator.AdvanceCountry(_definition, world, Player);

            long third = balance.FactoryEnergyNeedMilli * (Permille + 2 * balance.LevelBonusPermille) / Permille;
            _check("fabrika: enerji talebi seviyeyle artar", third > balance.FactoryEnergyNeedMilli && world.EnergyFactoryDemandMilli[Player] == balance.FactoryEnergyNeedMilli + third);
        }

        private static void PlantsAreCountedByState()
        {
            WorldState world = MakeWorld();
            int coal = _definition.ResourceIndex("coal");
            int solar = Place(world, 0, "solar_plant");
            int coalPlant = Place(world, 1, "coal_plant");
            int building = Place(world, 2, "dam");
            world.FacilityBuildDays[building] = 5;
            world.Stock[coal] = 0;
            world.FacilityLevel[solar] = 2;

            EconomySimulator.AdvanceCountry(_definition, world, Player);

            int[] buildings = EnergyReport.EnergyBuildings(_definition);
            var rows = new EnergyPlantRow[buildings.Length];
            EnergyReport.CollectPlants(_definition, world, Player, buildings, rows);

            _check("santral: beş tür listelenir", buildings.Length == 5);
            EnergyPlantRow solarRow = Row(rows, "solar_plant");
            _check("santral: çalışan ve üretimi", solarRow.Working == 1 && solarRow.ProducedMilli == Unit * (Permille + _definition.Balance.LevelBonusPermille) / Permille);
            EnergyPlantRow coalRow = Row(rows, "coal_plant");
            _check("santral: yakıtsız duran sayılır", coalRow.Stopped == 1 && coalRow.Working == 0 && coalRow.ProducedMilli == 0 && world.FacilityAlarm[coalPlant] != WorldState.AlarmNone);
            _check("santral: inşaattaki ayrı sayılır", Row(rows, "dam").UnderConstruction == 1);

            FacilityCommands.TryClose(_definition, world, solar);
            EnergyReport.CollectPlants(_definition, world, Player, buildings, rows);
            solarRow = Row(rows, "solar_plant");
            _check("santral: yıkılan ayrı sayılır", solarRow.Demolishing == 1 && solarRow.Working == 0 && solarRow.ProducedMilli == 0);
            _check("santral: kurulmamış tür boş kalır", Row(rows, "gas_plant").Working == 0 && Row(rows, "gas_plant").Stopped == 0);
        }

        private static void PlantsAreSortedByOutput()
        {
            var rows = new[]
            {
                new EnergyPlantRow { Building = 0 },
                new EnergyPlantRow { Building = 1, ProducedMilli = 5 },
                new EnergyPlantRow { Building = 2, Stopped = 1 },
                new EnergyPlantRow { Building = 3, ProducedMilli = 9 },
                new EnergyPlantRow { Building = 4, ProducedMilli = 5 }
            };

            EnergyReport.SortByOutput(rows);

            _check("santral: üretime göre çoktan aza, eşitlikte sıra korunur, kurulu olmayan en sonda", rows.Select(row => row.Building).SequenceEqual(new[] { 3, 1, 4, 2, 0 }));
        }

        private static void ChecksumSeesTheGrid()
        {
            WorldState world = MakeWorld();
            ulong start = world.Checksum();
            EnergyCommands.SetGridLevel(_definition, world, Player, 2);
            ulong afterLevel = world.Checksum();
            FillForGrid(world, 1);
            ulong beforeWork = world.Checksum();
            world.GridWorkDays[Player]++;
            _check("kontrol toplamı: süren geliştirme", beforeWork != world.Checksum());
            world.GridWorkDays[Player]--;
            afterLevel = world.Checksum();
            EnergyCommands.SetPriority(world, Player, EnergyPriority.People);

            _check("kontrol toplamı: şebeke seviyesi", start != afterLevel);
            _check("kontrol toplamı: dağıtım ayarı", afterLevel != world.Checksum());
        }

        private static EnergyPlantRow Row(EnergyPlantRow[] rows, string key)
        {
            int building = _definition.BuildingIndex(key);
            return Array.Find(rows, row => row.Building == building);
        }

        // Halk ve fabrika talebinin ikisi de karşılanamaz: 2 enerji üretilir, kayıp yoktur.
        private static WorldState MakeShortWorld(EnergyPriority priority)
        {
            WorldState world = MakeWorld();
            world.GridLossPermille[Player] = 0;
            world.Population[0] = 1000000;
            world.CountryPopulation[Player] = 1000000;
            world.Satisfaction[0] = _definition.Balance.BaseSatisfactionPermille;
            world.CountryEnergyPriority[Player] = priority;
            Place(world, 0, "dam");
            Place(world, 1, "steel_factory");
            foreach (string key in new[] { "iron", "coal", "chrome", "spare", "food", "medicine", "fuel" })
            {
                world.Stock[_definition.ResourceIndex(key)] = 100000 * Unit;
            }

            return world;
        }

        // Tesisler ilk şehirdedir; öbür şehirler yalnızca şebeke bedeli için sayılır.
        private static WorldState MakeWorld(int cities = 1)
        {
            var world = new WorldState(1, cities, SlotsPerCity, _definition.ResourceCount);
            world.CountryCityStart[1] = cities;
            world.CountryFacilityStart[1] = SlotsPerCity;
            world.CitySlotStart[1] = SlotsPerCity;
            world.Satisfaction[0] = _definition.Balance.BaseSatisfactionPermille;
            world.RandomState[0] = 1;
            EnergyCommands.SetGridLevel(_definition, world, Player, EnergyCommands.FirstGridLevel);
            for (int resource = 0; resource < _definition.ResourceCount; resource++)
            {
                world.PriceMilli[resource] = _definition.BasePriceMilli[resource];
            }

            return world;
        }

        private static int Place(WorldState world, int slot, string building)
        {
            int buildingIndex = _definition.BuildingIndex(building);
            world.FacilityBuilding[slot] = buildingIndex;
            world.FacilityRecipe[slot] = _definition.BuildingDefaultRecipe(buildingIndex);
            world.FacilityLevel[slot] = 1;
            world.FacilityMachineDays[slot] = _definition.Balance.MachineLifeDays;
            return slot;
        }
    }
}
