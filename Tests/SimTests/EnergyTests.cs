using System;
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
            UpgradeTakesMaterialsAndRaisesTheLevel();
            UpgradeNeedsAllMaterials();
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
            PlantsAreCountedByState();
            ChecksumSeesTheGrid();
        }

        private static void LevelsFollowTheRules()
        {
            _check("şebeke: 5 seviye", _definition.GridLevelCount == 5);
            _check("şebeke: ilk seviye bedelsiz", _definition.GridMaterialStart[1] == _definition.GridMaterialStart[0]);

            bool improves = true;
            bool costs = true;
            int transformer = _definition.ResourceIndex("transformer");
            int cable = _definition.ResourceIndex("cable");
            for (int level = 1; level < _definition.GridLevelCount; level++)
            {
                improves &= _definition.GridCapacityMilli[level] > _definition.GridCapacityMilli[level - 1];
                improves &= _definition.GridLossPermille[level] < _definition.GridLossPermille[level - 1];
                bool usesTransformer = false;
                bool usesCable = false;
                for (int i = _definition.GridMaterialStart[level]; i < _definition.GridMaterialStart[level + 1]; i++)
                {
                    usesTransformer |= _definition.GridMaterialResource[i] == transformer;
                    usesCable |= _definition.GridMaterialResource[i] == cable;
                }

                costs &= usesTransformer && usesCable;
            }

            _check("şebeke: her seviye kapasiteyi artırır, kaybı düşürür", improves);
            _check("şebeke: geliştirme trafo ve kablo ister", costs);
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

        private static void UpgradeTakesMaterialsAndRaisesTheLevel()
        {
            WorldState world = MakeWorld();
            int transformer = _definition.ResourceIndex("transformer");
            int cable = _definition.ResourceIndex("cable");
            long needTransformer = EnergyCommands.UpgradeNeedMilli(_definition, world, Player, transformer);
            long needCable = EnergyCommands.UpgradeNeedMilli(_definition, world, Player, cable);
            world.Stock[transformer] = needTransformer + Unit;
            world.Stock[cable] = needCable;

            bool done = EnergyCommands.TryUpgradeGrid(_definition, world, Player);

            _check("geliştirme: gerçekleşir", done && world.GridLevel[Player] == 2);
            _check("geliştirme: kapasite yükselir", world.GridCapacityMilli[Player] == _definition.GridCapacityMilli[1]);
            _check("geliştirme: kayıp düşer", world.GridLossPermille[Player] == _definition.GridLossPermille[1]);
            _check("geliştirme: trafo düşer", world.Stock[transformer] == Unit);
            _check("geliştirme: kablo düşer", world.Stock[cable] == 0);
        }

        private static void UpgradeNeedsAllMaterials()
        {
            WorldState world = MakeWorld();
            int transformer = _definition.ResourceIndex("transformer");
            int cable = _definition.ResourceIndex("cable");
            long needCable = EnergyCommands.UpgradeNeedMilli(_definition, world, Player, cable);
            world.Stock[transformer] = EnergyCommands.UpgradeNeedMilli(_definition, world, Player, transformer);
            world.Stock[cable] = needCable - 1;
            long transformerBefore = world.Stock[transformer];

            _check("geliştirme: eksik kabloyla olmaz", !EnergyCommands.TryUpgradeGrid(_definition, world, Player));
            _check("geliştirme: reddedilince seviye aynı", world.GridLevel[Player] == EnergyCommands.FirstGridLevel);
            _check("geliştirme: reddedilince stok aynı", world.Stock[transformer] == transformerBefore && world.Stock[cable] == needCable - 1);
        }

        private static void LastLevelStops()
        {
            WorldState world = MakeWorld();
            int transformer = _definition.ResourceIndex("transformer");
            int cable = _definition.ResourceIndex("cable");
            EnergyCommands.SetGridLevel(_definition, world, Player, _definition.GridLevelCount);
            world.Stock[transformer] = 1000000 * Unit;
            world.Stock[cable] = 1000000 * Unit;

            _check("geliştirme: son seviyede istek yok", EnergyCommands.UpgradeNeedMilli(_definition, world, Player, transformer) == 0);
            _check("geliştirme: son seviyeden öteye gidilmez", !EnergyCommands.TryUpgradeGrid(_definition, world, Player) && world.GridLevel[Player] == _definition.GridLevelCount);
        }

        private static void HigherLevelDeliversMore()
        {
            WorldState low = MakeWorld();
            WorldState high = MakeWorld();
            EnergyCommands.SetGridLevel(_definition, high, Player, 3);
            Place(low, 0, "solar_plant");
            Place(high, 0, "solar_plant");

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
            Place(world, 0, "solar_plant");
            Place(world, 1, "steel_factory");

            EconomySimulator.AdvanceCountry(_definition, world, Player);

            _check("akış: üretim yazılır", world.EnergyProducedMilli[Player] == 2 * Unit);
            _check("akış: kapasite üstü boşa gider", EnergyReport.WastedMilli(world, Player) == Unit);
            _check("akış: kayıp kapasiteden düşülür", EnergyReport.LostMilli(world, Player) == Unit / 5);
            _check("akış: ulaşan yazılır", world.EnergyDeliveredMilli[Player] == Unit * 4 / 5);
            _check("akış: fabrika talebi yazılır", world.EnergyFactoryDemandMilli[Player] == _definition.Balance.FactoryEnergyNeedMilli);
        }

        private static void PlantsAreCountedByState()
        {
            WorldState world = MakeWorld();
            int coal = _definition.ResourceIndex("coal");
            int solar = Place(world, 0, "solar_plant");
            int coalPlant = Place(world, 1, "coal_plant");
            int building = Place(world, 2, "wind_plant");
            world.FacilityBuildDays[building] = 5;
            world.Stock[coal] = 0;
            world.FacilityLevel[solar] = 2;

            EconomySimulator.AdvanceCountry(_definition, world, Player);

            int[] buildings = EnergyReport.EnergyBuildings(_definition);
            var rows = new EnergyPlantRow[buildings.Length];
            EnergyReport.CollectPlants(_definition, world, Player, buildings, rows);

            _check("santral: beş tür listelenir", buildings.Length == 5);
            EnergyPlantRow solarRow = Row(rows, "solar_plant");
            _check("santral: çalışan ve üretimi", solarRow.Working == 1 && solarRow.ProducedMilli == 2 * Unit * _definition.Balance.LevelBonusPermille / Permille + 2 * Unit);
            EnergyPlantRow coalRow = Row(rows, "coal_plant");
            _check("santral: yakıtsız duran sayılır", coalRow.Stopped == 1 && coalRow.Working == 0 && coalRow.ProducedMilli == 0 && world.FacilityAlarm[coalPlant] != WorldState.AlarmNone);
            _check("santral: inşaattaki ayrı sayılır", Row(rows, "wind_plant").UnderConstruction == 1);
            _check("santral: kurulmamış tür boş kalır", Row(rows, "nuclear_plant").Working == 0 && Row(rows, "nuclear_plant").Stopped == 0);
        }

        private static void ChecksumSeesTheGrid()
        {
            WorldState world = MakeWorld();
            ulong start = world.Checksum();
            EnergyCommands.SetGridLevel(_definition, world, Player, 2);
            ulong afterLevel = world.Checksum();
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
            Place(world, 0, "solar_plant");
            Place(world, 1, "steel_factory");
            foreach (string key in new[] { "iron", "coal", "chrome", "consumable", "food", "medicine", "fuel", "electronics" })
            {
                world.Stock[_definition.ResourceIndex(key)] = 100000 * Unit;
            }

            return world;
        }

        private static WorldState MakeWorld()
        {
            var world = new WorldState(1, 1, SlotsPerCity, _definition.ResourceCount);
            world.CountryCityStart[1] = 1;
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
