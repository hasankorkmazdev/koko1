using System;
using System.Collections.Generic;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    public static class FacilityTests
    {
        private const long Unit = EconomyDefinition.MilliPerUnit;
        private const int Slots = 4;

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;

            SlotsFollowPopulation();
            BuildSpendsMoneyAndMaterials();
            BuildNeedsTimeBeforeWorking();
            BuildIsBlockedWithReasons();
            ExtractionNeedsDepositAndIsUniquePerCity();
            PortNeedsCoast();
            KombinaFollowsFinishedFactories();
            KombinaFollowsTheChosenProduct();
            KombinaCountsEveryFeedingFacility();
            MinesBoostFactoriesInTheSameCity();
            ExperienceFollowsWorkAndWaitsWhenFull();
            UpgradeCostsTakesTimeAndStopsProduction();
            UpgradingFactoryUsesOnlyEnergy();
            UpgradingPlantMakesNoEnergy();
            UpgradeClearsTheAlarm();
            BatchUpgradeStopsWhenMoneyRunsOut();
            BuildAndDemolishTimesAreTheSameForAll();
            DemolishingEmptiesTheSlotWhenTimeIsUp();
            DemolishedFacilityLeavesServiceAtOnce();
            DemolishingUnfinishedFacilityTakesFullTime();
            HandoverCancelsDemolition();
            PausedFactoryUsesNothing();
            PausedFacilityGivesNoAlarm();
            PausedPlantMakesNoEnergy();
            PauseIsOnlyForWorkingFacilities();
            PausedFacilityStillUpgrades();
            PauseEndsWithTheFacilityAndTheOwner();
            ProductIsChosenWhenBuilding();
            ProductCanBeChangedLater();
            DefenseFactoriesMakeMilitaryProducts();
            MilitaryProductsStartEmptyAndDefenseIsNotPlaced();
            GeneratedWorldRespectsRules();
            EmptySlotsCostNothingAndDoNotAllocate();
        }

        private static void SlotsFollowPopulation()
        {
            int machineRecipe = _definition.RecipeIndex("machine");
            _check("reçete: günlük miktar kesilir", _definition.OutputMilliPerDay[_definition.OutputStart[machineRecipe]] == 333);
            _check("reçete: enerji miktarı saklanır", _definition.EnergyMilliPerDay[_definition.RecipeIndex("coal_plant")] == 4 * Unit);
            _check("reçete: iki günde üretilen enerji güne bölünür", _definition.EnergyMilliPerDay[_definition.RecipeIndex("wind_plant")] == 3 * Unit / 2);

            BalanceData balance = _definition.Balance;
            _check("slot: küçük şehir en az sınırında", FacilityCommands.CitySlots(balance, 100000) == balance.MinCitySlots);
            _check("slot: nüfus artırır", FacilityCommands.CitySlots(balance, balance.PopulationPerSlot * 3) == balance.MinCitySlots + 3);
            _check("slot: en çok sınırı aşılmaz", FacilityCommands.CitySlots(balance, 500000000) == balance.MaxCitySlots);
        }

        private static void BuildSpendsMoneyAndMaterials()
        {
            WorldState world = EmptyWorld();
            SetStock(world, "steel", 100);
            SetStock(world, "cement", 100);
            SetStock(world, "machine", 3);
            int building = _definition.BuildingIndex("steel_factory");
            long money = world.Money[0];

            int slot = FacilityCommands.TryBuild(_definition, world, 0, 0, building);

            _check("kurma: slot döner", slot == 0);
            _check("kurma: para düşer", world.Money[0] == money - OrderCosts.BuildMoneyMilli(_definition, world, 0, building));
            _check("kurma: çelik düşer", Stock(world, "steel") == 40 * Unit);
            _check("kurma: çimento düşer", Stock(world, "cement") == 20 * Unit);
            _check("kurma: makine düşer", Stock(world, "machine") == 2 * Unit);
            _check("kurma: seviye 1 ve sıfır deneyim", world.FacilityLevel[slot] == 1 && world.FacilityExperience[slot] == 0);
            _check("kurma: varsayılan ürün", world.FacilityRecipe[slot] == _definition.RecipeIndex("steel"));
            _check("kurma: slot dolu sayılır", FacilityCommands.UsedSlots(world, 0) == 1);
        }

        private static void BuildNeedsTimeBeforeWorking()
        {
            WorldState world = EmptyWorld();
            SetStock(world, "steel", 100);
            SetStock(world, "cement", 100);
            SetStock(world, "machine", 10);
            int building = _definition.BuildingIndex("iron_mine");
            world.CityDeposits[0] = 1L << building;

            int slot = FacilityCommands.TryBuild(_definition, world, 0, 0, building);
            int days = _definition.Balance.BuildDays;

            for (int day = 0; day < days; day++)
            {
                EconomySimulator.AdvanceCountry(_definition, world, 0);
            }

            _check("inşaat: süre bitene kadar üretmez", Stock(world, "iron") == 0);
            _check("inşaat: süre biter", world.FacilityBuildDays[slot] == 0);

            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("inşaat: sonra üretir", Stock(world, "iron") == 3 * Unit);
            _check("inşaat: sonra deneyim kazanır", world.FacilityExperience[slot] > 0);
        }

        private static void BuildIsBlockedWithReasons()
        {
            WorldState world = EmptyWorld();
            int factory = _definition.BuildingIndex("steel_factory");

            _check("engel: kilitli tür", FacilityCommands.CheckBuild(_definition, world, 0, 0, _definition.BuildingIndex("radar")) == BuildBlock.Locked);
            _check("engel: malzeme yok", FacilityCommands.CheckBuild(_definition, world, 0, 0, factory) == BuildBlock.NoMaterials);

            SetStock(world, "steel", 1000);
            SetStock(world, "cement", 1000);
            SetStock(world, "machine", 10);
            world.Money[0] = 0;
            _check("engel: para yok", FacilityCommands.CheckBuild(_definition, world, 0, 0, factory) == BuildBlock.NoMoney);
            _check("engel: kurulamaz", FacilityCommands.TryBuild(_definition, world, 0, 0, factory) == -1);

            world.Money[0] = 1000000 * Unit;
            for (int i = 0; i < Slots; i++)
            {
                _check("engel: boş slota kurulur", FacilityCommands.TryBuild(_definition, world, 0, 0, factory) == i);
            }

            _check("engel: slot doldu", FacilityCommands.CheckBuild(_definition, world, 0, 0, factory) == BuildBlock.NoSlot);
        }

        private static void ExtractionNeedsDepositAndIsUniquePerCity()
        {
            WorldState world = EmptyWorld();
            SetStock(world, "steel", 1000);
            SetStock(world, "cement", 1000);
            SetStock(world, "machine", 10);
            int mine = _definition.BuildingIndex("iron_mine");

            _check("çıkarma: kaynak yoksa kurulmaz", FacilityCommands.CheckBuild(_definition, world, 0, 0, mine) == BuildBlock.NoDeposit);

            world.CityDeposits[0] = 1L << mine;
            _check("çıkarma: kaynak varsa kurulur", FacilityCommands.TryBuild(_definition, world, 0, 0, mine) >= 0);
            _check("çıkarma: her kaynağa tek tesis", FacilityCommands.CheckBuild(_definition, world, 0, 0, mine) == BuildBlock.AlreadyBuilt);
        }

        private static void PortNeedsCoast()
        {
            WorldState world = EmptyWorld();
            SetStock(world, "steel", 1000);
            SetStock(world, "cement", 1000);
            SetStock(world, "machine", 10);
            int port = _definition.BuildingIndex("port");

            _check("liman: kıyı ister", FacilityCommands.CheckBuild(_definition, world, 0, 0, port) == BuildBlock.NeedsCoast);
            world.CityCoastal[0] = true;
            _check("liman: kıyıda kurulur", FacilityCommands.CheckBuild(_definition, world, 0, 0, port) == BuildBlock.None);
            _check("liman: üretimsizdir", _definition.BuildingDefaultRecipe(port) == WorldState.NoRecipe);

            int slot = FacilityCommands.TryBuild(_definition, world, 0, 0, port);
            for (int day = 0; day < _definition.Balance.BuildDays + 2; day++)
            {
                EconomySimulator.AdvanceCountry(_definition, world, 0);
            }

            _check("liman: inşaatı biter, hata vermez", world.FacilityBuildDays[slot] == 0);
        }

        private static void KombinaFollowsFinishedFactories()
        {
            WorldState world = EmptyWorld();
            SetStock(world, "steel", 1000);
            SetStock(world, "cement", 1000);
            SetStock(world, "machine", 10);
            int steelFactory = _definition.BuildingIndex("steel_factory");
            int machineFactory = _definition.BuildingIndex("machine_factory");
            int linkPermille = _definition.Balance.KombinaPermillePerLink;

            _check("kombina: tablo reçetelerden çıkar", Linked("machine", "steel"));
            _check("kombina: girdiyi veren bonus almaz", !Linked("steel", "machine"));
            _check("kombina: ilgisiz fabrika bağlanmaz", !Linked("cement", "machine"));

            int a = FacilityCommands.TryBuild(_definition, world, 0, 0, steelFactory);
            int b = FacilityCommands.TryBuild(_definition, world, 0, 0, machineFactory);
            _check("kombina: inşaattayken bağlantı yok", world.FacilityKombinaPermille[a] == 0);

            for (int day = 0; day < _definition.Balance.BuildDays; day++)
            {
                EconomySimulator.AdvanceCountry(_definition, world, 0);
            }

            _check("kombina: inşaat bitince bağlanır", world.FacilityKombinaPermille[a] == 0 && world.FacilityKombinaPermille[b] == linkPermille);
            _check("kombina: önizleme sayar", FacilityCommands.LinkCount(_definition, world, 0, _definition.RecipeIndex("spare")) == 1);

            FacilityCommands.TryClose(_definition, world, a);
            _check("kombina: yıkım başlayınca bağlantı gider", world.FacilityKombinaPermille[b] == 0);
        }

        private static bool Linked(string recipe, string other)
        {
            return _definition.IsLinked(_definition.RecipeIndex(recipe), _definition.RecipeIndex(other));
        }

        // Yedek parçayı yalnızca tüfek kullanır; mühimmat yapan fabrika makine fabrikasına bağlanmaz.
        private static void KombinaFollowsTheChosenProduct()
        {
            _check("kombina: tüfek yedek parçaya bağlı, mühimmat değil", Linked("rifle", "spare") && !Linked("ammunition", "spare"));
            _check("kombina: tüfek makineye bağlı değil", !Linked("rifle", "machine"));
            _check("kombina: ürünü olmayan tesis bağlanmaz", !_definition.IsLinked(WorldState.NoRecipe, 0) && !_definition.IsLinked(0, WorldState.NoRecipe));

            WorldState world = WorldWith("weapon_equipment_factory", "machine_factory");
            int link = _definition.Balance.KombinaPermillePerLink;
            FacilityCommands.TrySetRecipe(_definition, world, 1, _definition.RecipeIndex("spare"));
            FacilityCommands.TrySetRecipe(_definition, world, 0, _definition.RecipeIndex("ammunition"));
            _check("kombina: mühimmat makine fabrikasından bonus almaz", world.FacilityKombinaPermille[0] == 0 && world.FacilityKombinaPermille[1] == 0);

            FacilityCommands.TrySetRecipe(_definition, world, 0, _definition.RecipeIndex("rifle"));
            _check("kombina: tüfeğe geçince yalnızca silah fabrikası bonus alır", world.FacilityKombinaPermille[0] == link && world.FacilityKombinaPermille[1] == 0);

            FacilityCommands.TrySetRecipe(_definition, world, 1, _definition.RecipeIndex("machine"));
            _check("kombina: diğer fabrikanın ürünü değişince de gider", world.FacilityKombinaPermille[0] == 0 && world.FacilityKombinaPermille[1] == 0);
        }

        // docs/MECHANICS.md, kombina bonusu
        private static void KombinaCountsEveryFeedingFacility()
        {
            int link = _definition.Balance.KombinaPermillePerLink;
            _check("kombina: 1 kimya", Bonus("rifle", "chemical") == 0 && Bonus("ammunition", "chemical") == link && Bonus("infantryKit", "chemical") == link);
            _check("kombina: 1 kimya ve 1 çelik", Bonus("rifle", "chemical", "steel") == link && Bonus("ammunition", "chemical", "steel") == 2 * link);
            _check("kombina: aynı girdinin ikinci tesisi de sayılır", Bonus("rifle", "chemical", "steel", "steel") == 2 * link && Bonus("ammunition", "chemical", "steel", "steel") == 3 * link);
            _check("kombina: yedek parça yapan makine fabrikası makine yapana bonus verir", Bonus("machine", "spare") == link && Bonus("spare", "machine") == 0);

            string[] many = new string[10];
            Array.Fill(many, "steel");
            _check("kombina: bonus üst sınırı aşmaz", _definition.Balance.KombinaMaxPermille == 150 && Bonus("rifle", many) == 150);
        }

        // Aynı şehirde diğer ürünleri yapan tesisler varken ilk ürünün fabrikasının bonusu.
        private static int Bonus(string recipe, params string[] others)
        {
            int count = others.Length + 1;
            var world = new WorldState(1, 1, count, _definition.ResourceCount);
            world.CitySlotStart[1] = count;
            for (int slot = 0; slot < count; slot++)
            {
                int made = _definition.RecipeIndex(slot == 0 ? recipe : others[slot - 1]);
                world.FacilityBuilding[slot] = _definition.RecipeBuilding[made];
                world.FacilityRecipe[slot] = made;
                world.FacilityLevel[slot] = 1;
            }

            FacilityCommands.RecomputeKombina(_definition, world, 0);
            return world.FacilityKombinaPermille[0];
        }

        private static void MinesBoostFactoriesInTheSameCity()
        {
            int well = _definition.BuildingIndex("oil_well");
            int refinery = _definition.BuildingIndex("refinery");
            int linkPermille = _definition.Balance.KombinaPermillePerLink;
            _check("kombina: kuyu, petrolünü kullanan fabrikalara bağlanır", Linked("fuel", "oil_well") && Linked("chemical", "oil_well"));
            _check("kombina: ilgisiz maden bağlanmaz", !Linked("fuel", "coal_mine"));
            _check("kombina: maden bonus almaz", !Linked("oil_well", "fuel"));
            _check("kombina: santral bonus almaz", !Linked("coal_plant", "coal_mine"));

            WorldState world = EmptyWorld();
            SetStock(world, "steel", 1000);
            SetStock(world, "cement", 1000);
            SetStock(world, "machine", 10);
            SetStock(world, "spare", 100);
            SetStock(world, "oil", 1000);
            world.CityDeposits[0] |= 1L << well;
            int factory = FacilityCommands.TryBuild(_definition, world, 0, 0, refinery);
            for (int day = 0; day < _definition.Balance.BuildDays; day++)
            {
                EconomySimulator.AdvanceCountry(_definition, world, 0);
            }

            _check("kombina: yatak tek başına bonus vermez", world.FacilityBuildDays[factory] == 0 && world.FacilityKombinaPermille[factory] == 0);

            int mine = FacilityCommands.TryBuild(_definition, world, 0, 0, well);
            _check("kombina: kuyu inşaattayken bonus yok", mine >= 0 && world.FacilityKombinaPermille[factory] == 0);
            for (int day = 0; day < _definition.Balance.BuildDays; day++)
            {
                EconomySimulator.AdvanceCountry(_definition, world, 0);
            }

            _check("kombina: kuyu bitince rafineri bonus alır", world.FacilityKombinaPermille[factory] == linkPermille);
            _check("kombina: kuyunun kendisi bonus almaz", world.FacilityKombinaPermille[mine] == 0);

            FacilityCommands.TryClose(_definition, world, mine);
            _check("kombina: kuyunun yıkımı başlayınca bonus gider", world.FacilityKombinaPermille[factory] == 0);
        }

        private static void ExperienceFollowsWorkAndWaitsWhenFull()
        {
            WorldState world = WorldWith("iron_mine");
            long full = FacilityCommands.ExperienceNeeded(_definition, 1);

            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("deneyim: tam hızda günde 1000", world.FacilityExperience[0] == EconomyDefinition.Permille);

            world.Satisfaction[0] = _definition.Balance.LowSatisfactionPermille * 6 / 10;
            world.FacilityExperience[0] = 0;
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("deneyim: %60 hızda %60 artar", world.FacilityExperience[0] == 600);

            world.Satisfaction[0] = _definition.Balance.BaseSatisfactionPermille;
            world.FacilityLevel[0] = 2;
            world.FacilityExperience[0] = 0;
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("deneyim: seviye hızı katlamaz", world.FacilityExperience[0] == EconomyDefinition.Permille);

            world.FacilityLevel[0] = 1;
            world.FacilityExperience[0] = full - 10;
            _check("deneyim: dolmadan hazır değil", !FacilityCommands.IsReadyToUpgrade(_definition, world, 0));
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("deneyim: dolunca durur", world.FacilityExperience[0] == full);
            _check("deneyim: dolunca hazır", FacilityCommands.IsReadyToUpgrade(_definition, world, 0));

            world.FacilityLevel[0] = _definition.Balance.MaxFacilityLevel;
            world.FacilityExperience[0] = 0;
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("deneyim: son seviyede kazanılmaz", world.FacilityExperience[0] == 0);
            _check("deneyim: son seviye hazır olmaz", !FacilityCommands.IsReadyToUpgrade(_definition, world, 0));
            _check("deneyim: seviye arttıkça uzar", FacilityCommands.ExperienceNeeded(_definition, 2) > FacilityCommands.ExperienceNeeded(_definition, 1));
        }

        private static void UpgradeCostsTakesTimeAndStopsProduction()
        {
            WorldState world = WorldWith("iron_mine");
            int building = world.FacilityBuilding[0];
            world.FacilityExperience[0] = FacilityCommands.ExperienceNeeded(_definition, 1);
            SetStock(world, "steel", 1000);
            SetStock(world, "cement", 1000);
            SetStock(world, "machine", 10);
            long money = world.Money[0];
            long cost = OrderCosts.UpgradeMoneyMilli(_definition, world, 0, building, 1);
            int days = OrderCosts.UpgradeDays(_definition, world, 0, building, 1);
            long steelCost = UpgradeMaterialCost(world, building, "steel", 1);
            long steel = Stock(world, "steel");

            _check("yükseltme: bedeli seviyeyle artar", OrderCosts.UpgradeMoneyMilli(_definition, world, 0, building, 2) > cost);
            _check("yükseltme: başlar", FacilityCommands.TryUpgrade(_definition, world, 0, 0));
            _check("yükseltme: para düşer", world.Money[0] == money - cost);
            _check("yükseltme: gösterilen malzeme düşer", steelCost > 0 && Stock(world, "steel") == steel - steelCost);
            _check("yükseltme: ikinci kez başlamaz", !FacilityCommands.TryUpgrade(_definition, world, 0, 0));

            long ironBefore = Stock(world, "iron");
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("yükseltme: sürerken üretmez", Stock(world, "iron") == ironBefore && world.FacilityAlarm[0] == WorldState.AlarmNone);
            _check("yükseltme: seviye hemen artmaz", world.FacilityLevel[0] == 1);

            for (int day = 1; day < days; day++)
            {
                EconomySimulator.AdvanceCountry(_definition, world, 0);
            }

            _check("yükseltme: süre sonunda seviye artar", world.FacilityLevel[0] == 2);
            _check("yükseltme: deneyim sıfırdan başlar", world.FacilityExperience[0] == 0);
            _check("yükseltme: bitene kadar üretmez", Stock(world, "iron") == ironBefore);

            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("yükseltme: ertesi gün üretim döner", Stock(world, "iron") > ironBefore && world.FacilityExperience[0] == EconomyDefinition.Permille);
        }

        private static void UpgradingFactoryUsesOnlyEnergy()
        {
            WorldState world = FedFactoryWorld();
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            long iron = Stock(world, "iron");
            long spare = Stock(world, "spare");
            int machineDays = world.FacilityMachineDays[0];

            world.FacilityUpgradeDays[0] = 2;
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("AR-GE: girdi, yedek parça ve makine ömrü harcanmaz", Stock(world, "iron") == iron && Stock(world, "spare") == spare
                && world.FacilityMachineDays[0] == machineDays);
            _check("AR-GE: fabrika enerji harcar", world.EnergyFactoryDemandMilli[0] == _definition.Balance.FactoryEnergyNeedMilli);

            WorldState building = FedFactoryWorld();
            building.FacilityBuildDays[0] = 2;
            EconomySimulator.AdvanceCountry(_definition, building, 0);
            _check("inşaat: fabrika enerji harcar", building.EnergyFactoryDemandMilli[0] == _definition.Balance.FactoryEnergyNeedMilli);

            WorldState demolishing = FedFactoryWorld();
            FacilityCommands.TryClose(_definition, demolishing, 0);
            EconomySimulator.AdvanceCountry(_definition, demolishing, 0);
            _check("yıkma: fabrika enerji harcar", demolishing.EnergyFactoryDemandMilli[0] == _definition.Balance.FactoryEnergyNeedMilli);

            world.FacilityUpgradeDays[0] = 2;
            FacilityCommands.TrySetPaused(world, 0, true);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("AR-GE: durdurulan fabrika enerji harcamaz", world.EnergyFactoryDemandMilli[0] == 0);
            FacilityCommands.TrySetPaused(world, 0, false);

            var rows = new List<CityProduction>();
            ProductionReport.CollectCities(_definition, world, 0, _definition.ResourceIndex("steel"), rows);
            _check("AR-GE: raporda ayrı sayılır", rows.Count == 1 && rows[0].Upgrading == 1 && rows[0].Working == 0 && rows[0].Stopped == 0 && rows[0].ProducedMilli == 0);
        }

        private static void UpgradingPlantMakesNoEnergy()
        {
            WorldState world = WorldWith("coal_plant");
            SetStock(world, "coal", 1000);
            world.FacilityUpgradeDays[0] = 1;
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("AR-GE: santral enerji üretmez, yakıt harcamaz", world.EnergyProducedMilli[0] == 0 && Stock(world, "coal") == 1000 * Unit);

            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("AR-GE: santral bitince yeni seviyeyle üretir", world.FacilityLevel[0] == 2 && world.EnergyProducedMilli[0] > 0);

            world.FacilityUpgradeDays[0] = 1;
            int[] buildings = EnergyReport.EnergyBuildings(_definition);
            var rows = new EnergyPlantRow[buildings.Length];
            EnergyReport.CollectPlants(_definition, world, 0, buildings, rows);
            EnergyPlantRow row = Array.Find(rows, item => item.Building == world.FacilityBuilding[0]);
            _check("AR-GE: santral raporda ayrı sayılır", row.Upgrading == 1 && row.Working == 0 && row.Stopped == 0 && row.ProducedMilli == 0);
        }

        private static void UpgradeClearsTheAlarm()
        {
            WorldState world = WorldWith("steel_factory", "dam");
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("AR-GE: girdisiz tesis önce alarm verir", world.FacilityAlarm[0] == WorldState.AlarmActive);

            world.FacilityExperience[0] = FacilityCommands.ExperienceNeeded(_definition, 1);
            foreach (string key in new[] { "steel", "cement", "machine" })
            {
                SetStock(world, key, 1000);
            }

            _check("AR-GE: duran tesiste de başlar, alarm kalkar", FacilityCommands.TryUpgrade(_definition, world, 0, 0) && world.FacilityAlarm[0] == WorldState.AlarmNone);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("AR-GE: sürerken alarm vermez", world.FacilityAlarm[0] == WorldState.AlarmNone);
        }

        private static long UpgradeMaterialCost(WorldState world, int building, string resource, int level)
        {
            int wanted = _definition.ResourceIndex(resource);
            for (int i = _definition.BuildingMaterialStart[building]; i < _definition.BuildingMaterialStart[building + 1]; i++)
            {
                if (_definition.BuildingMaterialResource[i] == wanted)
                {
                    return OrderCosts.UpgradeMaterialMilli(_definition, world, 0, i, level);
                }
            }

            return 0;
        }

        private static void BatchUpgradeStopsWhenMoneyRunsOut()
        {
            WorldState world = WorldWith("iron_mine", "iron_mine", "iron_mine", "coal_mine");
            long full = FacilityCommands.ExperienceNeeded(_definition, 1);
            for (int slot = 0; slot < Slots; slot++)
            {
                world.FacilityExperience[slot] = full;
            }

            world.FacilityExperience[2] = 0;
            SetStock(world, "steel", 1000);
            SetStock(world, "cement", 1000);
            SetStock(world, "machine", 10);
            int building = world.FacilityBuilding[0];

            var ready = new List<int>();
            var affordable = new List<int>();
            FacilityCommands.CollectReady(_definition, world, 0, building, ready);
            _check("toplu: sadece hazır ve aynı tür", ready.Count == 2 && ready[0] == 0 && ready[1] == 1);

            WorldState poor = WorldWith("iron_mine", "iron_mine", "iron_mine", "coal_mine");
            for (int slot = 0; slot < Slots; slot++)
            {
                poor.FacilityExperience[slot] = full;
            }

            SetStock(poor, "steel", 1000);
            SetStock(poor, "cement", 1000);
            SetStock(poor, "machine", 10);
            poor.Money[0] = OrderCosts.UpgradeMoneyMilli(_definition, poor, 0, building, 1);
            long steel = Stock(poor, "steel");
            FacilityCommands.CollectReady(_definition, poor, 0, building, ready);
            FacilityCommands.CollectAffordable(_definition, poor, 0, ready, affordable);
            _check("toplu: para yettiği kadar", ready.Count == 3 && affordable.Count == 1);
            _check("toplu: hesap bir şey harcamaz", poor.Money[0] > 0 && Stock(poor, "steel") == steel);
            _check("toplu: yeten tesis yükselir, para biter", FacilityCommands.TryUpgrade(_definition, poor, 0, affordable[0]) && poor.Money[0] == 0);

            // İlk tesis daha pahalıdır; para yalnızca sonrakilere yeter.
            poor.Money[0] = 2 * OrderCosts.UpgradeMoneyMilli(_definition, poor, 0, building, 1);
            poor.FacilityUpgradeDays[0] = 0;
            poor.FacilityLevel[0] = 3;
            poor.FacilityExperience[0] = FacilityCommands.ExperienceNeeded(_definition, 3);
            FacilityCommands.CollectReady(_definition, poor, 0, building, ready);
            FacilityCommands.CollectAffordable(_definition, poor, 0, ready, affordable);
            _check("toplu: yetmeyen atlanır", ready.Count == 3 && affordable.Count == 2 && affordable[0] == 1 && affordable[1] == 2);

            // Malzeme de para gibi sırayla ayrılır.
            poor.Money[0] = 1000000 * Unit;
            poor.FacilityLevel[0] = 1;
            SetStock(poor, "steel", 0);
            poor.Stock[_definition.ResourceIndex("steel")] = 2 * UpgradeMaterialCost(poor, building, "steel", 1);
            FacilityCommands.CollectReady(_definition, poor, 0, building, ready);
            FacilityCommands.CollectAffordable(_definition, poor, 0, ready, affordable);
            _check("toplu: malzeme yettiği kadar", ready.Count == 3 && affordable.Count == 2);
        }

        private static void BuildAndDemolishTimesAreTheSameForAll()
        {
            WorldState world = EmptyWorld();
            bool sameBuild = true;
            bool sameDemolish = true;
            for (int building = 0; building < _definition.BuildingCount; building++)
            {
                sameBuild &= OrderCosts.BuildDays(_definition, world, 0, building) == 120;
                sameDemolish &= OrderCosts.DemolishDays(_definition, world, 0, building) == 30;
            }

            _check("süre: her tesis 120 günde kurulur", sameBuild);
            _check("süre: her tesis 30 günde yıkılır", sameDemolish);

            int steelFactory = _definition.BuildingIndex("steel_factory");
            _check("süre: yükseltme kurulum süresine bağlı değildir", OrderCosts.UpgradeDays(_definition, world, 0, steelFactory, 2) == 15);
        }

        private static void DemolishingEmptiesTheSlotWhenTimeIsUp()
        {
            WorldState world = WorldWith("iron_mine");
            world.FacilityLevel[0] = 3;
            world.FacilityExperience[0] = 500;
            _check("yıkma: başlar", FacilityCommands.TryClose(_definition, world, 0));
            _check("yıkma: süren yıkım ikinci kez başlamaz", !FacilityCommands.TryClose(_definition, world, 0));

            int days = OrderCosts.DemolishDays(_definition, world, 0, _definition.BuildingIndex("iron_mine"));
            Advance(world, days - 1);
            _check("yıkma: süre dolmadan slot dolu kalır", world.FacilityBuilding[0] != WorldState.NoBuilding && FacilityCommands.UsedSlots(world, 0) == 1);

            Advance(world, 1);
            _check("yıkma: süre dolunca slot boşalır", world.FacilityBuilding[0] == WorldState.NoBuilding && FacilityCommands.UsedSlots(world, 0) == 0);
            _check("yıkma: seviye ve deneyim gider", world.FacilityLevel[0] == 0 && world.FacilityExperience[0] == 0);
            _check("yıkma: boş slot yıkılmaz", !FacilityCommands.TryClose(_definition, world, 0));
        }

        private static void DemolishedFacilityLeavesServiceAtOnce()
        {
            WorldState world = WorldWith("iron_mine");
            world.FacilityUpgradeDays[0] = 1;
            world.FacilityAlarm[0] = WorldState.AlarmActive;
            FacilityCommands.TryClose(_definition, world, 0);
            Advance(world, 1);

            _check("yıkma: süren yıkımda üretmez", Stock(world, "iron") == 0);
            _check("yıkma: süren yükseltme iptal olur", world.FacilityLevel[0] == 1 && world.FacilityUpgradeDays[0] == 0);
            _check("yıkma: alarm vermez", world.FacilityAlarm[0] == WorldState.AlarmNone);
            _check("yıkma: durdurulamaz", !FacilityCommands.TrySetPaused(world, 0, true));

            world.FacilityExperience[0] = FacilityCommands.ExperienceNeeded(_definition, 1);
            _check("yıkma: yükseltilemez", !FacilityCommands.IsReadyToUpgrade(_definition, world, 0));

            WorldState powered = WorldWith("dam");
            FacilityCommands.TryClose(_definition, powered, 0);
            Advance(powered, 1);
            _check("yıkma: santral enerji üretmez", powered.EnergyProducedMilli[0] == 0);
        }

        private static void DemolishingUnfinishedFacilityTakesFullTime()
        {
            WorldState world = WorldWith("iron_mine");
            world.FacilityBuildDays[0] = 1;
            int days = OrderCosts.DemolishDays(_definition, world, 0, _definition.BuildingIndex("iron_mine"));

            _check("yıkma: inşaattaki tesis yıkılır", FacilityCommands.TryClose(_definition, world, 0));
            Advance(world, days - 1);
            _check("yıkma: yıkılırken inşaat ilerlemez", world.FacilityBuildDays[0] == 1 && Stock(world, "iron") == 0);
            Advance(world, 1);
            _check("yıkma: inşaattaki de tam sürede yıkılır", world.FacilityBuilding[0] == WorldState.NoBuilding && world.FacilityBuildDays[0] == 0);
        }

        private static void HandoverCancelsDemolition()
        {
            var world = new WorldState(2, 1, Slots, _definition.ResourceCount);
            world.CitySlotStart[1] = Slots;
            string[] buildings = { "steel_factory", "machine_factory" };
            for (int slot = 0; slot < buildings.Length; slot++)
            {
                int building = _definition.BuildingIndex(buildings[slot]);
                world.FacilityBuilding[slot] = building;
                world.FacilityRecipe[slot] = _definition.BuildingDefaultRecipe(building);
                world.FacilityLevel[slot] = 2;
            }

            FacilityCommands.TryClose(_definition, world, 0);
            _check("yıkma: başlayınca kombina bağlantısı gider", world.FacilityKombinaPermille[1] == 0);

            CityHandover.Move(_definition, world, 0, 1);
            _check("yıkma: şehir el değiştirince iptal olur", world.FacilityDemolishDays[0] == 0 && world.FacilityLevel[0] == 2);
            _check("yıkma: iptal olunca kombina bağlantısı döner", world.FacilityKombinaPermille[1] == _definition.Balance.KombinaPermillePerLink);
        }

        private static void Advance(WorldState world, int days)
        {
            for (int day = 0; day < days; day++)
            {
                EconomySimulator.AdvanceCountry(_definition, world, 0);
            }
        }

        private static void PausedFactoryUsesNothing()
        {
            WorldState world = FedFactoryWorld();
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            long firstDay = Stock(world, "steel");
            _check("durdurma: önce çalışır", firstDay > 0 && world.EnergyFactoryDemandMilli[0] == _definition.Balance.FactoryEnergyNeedMilli);

            ulong before = world.Checksum();
            long experience = world.FacilityExperience[0];
            int machineDays = world.FacilityMachineDays[0];
            long iron = Stock(world, "iron");
            long spare = Stock(world, "spare");
            _check("durdurma: olur", FacilityCommands.TrySetPaused(world, 0, true));
            _check("durdurma: ikinci kez olmaz", !FacilityCommands.TrySetPaused(world, 0, true));
            _check("durdurma: durum özetine girer", world.Checksum() != before);

            for (int day = 0; day < 3; day++)
            {
                EconomySimulator.AdvanceCountry(_definition, world, 0);
            }

            _check("durdurma: günler geçse de sürer", world.FacilityPaused[0]);
            _check("durdurma: üretmez", Stock(world, "steel") == firstDay && world.FacilityOutputSpeedPermille[0] == 0);
            _check("durdurma: girdi harcamaz", Stock(world, "iron") == iron);
            _check("durdurma: bakım malzemesi harcamaz", Stock(world, "spare") == spare && world.FacilityMachineDays[0] == machineDays);
            _check("durdurma: enerji istemez", world.EnergyFactoryDemandMilli[0] == 0);
            _check("durdurma: deneyim kazanmaz ve kaybetmez", world.FacilityExperience[0] == experience);

            var rows = new List<CityProduction>();
            ProductionReport.CollectCities(_definition, world, 0, _definition.ResourceIndex("steel"), rows);
            _check("durdurma: raporda çalışan sayılmaz", rows.Count == 1 && rows[0].Working == 0 && rows[0].Stopped == 1);

            _check("başlatma: olur", FacilityCommands.TrySetPaused(world, 0, false));
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("başlatma: üretim döner", Stock(world, "steel") == firstDay * 2 && Stock(world, "iron") < iron && world.FacilityExperience[0] > experience);
        }

        private static void PausedFacilityGivesNoAlarm()
        {
            WorldState world = WorldWith("steel_factory", "dam");
            int iron = _definition.ResourceIndex("iron");
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("durdurma: girdisiz tesis önce alarm verir", world.FacilityAlarm[0] == WorldState.AlarmActive && world.DailyShortage[iron] > 0);

            FacilityCommands.TrySetPaused(world, 0, true);
            _check("durdurma: alarm hemen kalkar", world.FacilityAlarm[0] == WorldState.AlarmNone);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("durdurma: alarm ve eksik yazılmaz", world.FacilityAlarm[0] == WorldState.AlarmNone && world.DailyShortage[iron] == 0);

            // İsyan ve el değiştirme şehrin üretimini durdurur; durdurulan tesis bundan da alarm vermez.
            world.CityStopDays[0] = 2;
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("durdurma: şehrin üretimi dururken de alarm yok", world.FacilityAlarm[0] == WorldState.AlarmNone);
            world.CityStopDays[0] = 0;

            FacilityCommands.TrySetPaused(world, 0, false);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("başlatma: eksik girdi yeniden alarm verir", world.FacilityAlarm[0] == WorldState.AlarmActive);
        }

        private static void PausedPlantMakesNoEnergy()
        {
            WorldState world = WorldWith("coal_plant");
            SetStock(world, "coal", 1000);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("durdurma: santral önce çalışır", world.EnergyProducedMilli[0] > 0);

            long coal = Stock(world, "coal");
            FacilityCommands.TrySetPaused(world, 0, true);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("durdurma: santral enerji üretmez, yakıt harcamaz", world.EnergyProducedMilli[0] == 0 && Stock(world, "coal") == coal);

            int[] buildings = EnergyReport.EnergyBuildings(_definition);
            var rows = new EnergyPlantRow[buildings.Length];
            EnergyReport.CollectPlants(_definition, world, 0, buildings, rows);
            EnergyPlantRow row = Array.Find(rows, item => item.Building == world.FacilityBuilding[0]);
            _check("durdurma: santral raporda duran sayılır", row.Stopped == 1 && row.Working == 0 && row.ProducedMilli == 0);
        }

        private static void PauseIsOnlyForWorkingFacilities()
        {
            WorldState world = WorldWith("iron_mine", "coal_mine", "port");
            world.FacilityBuildDays[1] = 5;

            _check("durdurma: inşaattaki durmaz", !FacilityCommands.TrySetPaused(world, 1, true));
            _check("durdurma: üretimi olmayan durmaz", !FacilityCommands.TrySetPaused(world, 2, true));
            _check("durdurma: boş slot durmaz", !FacilityCommands.TrySetPaused(world, 3, true));
            _check("durdurma: reddedilen iz bırakmaz", Array.TrueForAll(world.FacilityPaused, paused => !paused));
        }

        private static void PausedFacilityStillUpgrades()
        {
            WorldState world = WorldWith("iron_mine");
            world.FacilityUpgradeDays[0] = 2;
            FacilityCommands.TrySetPaused(world, 0, true);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("durdurma: süren yükseltme biter", world.FacilityLevel[0] == 2 && world.FacilityPaused[0] && Stock(world, "iron") == 0);
        }

        private static void PauseEndsWithTheFacilityAndTheOwner()
        {
            WorldState world = WorldWith("iron_mine");
            FacilityCommands.TrySetPaused(world, 0, true);
            FacilityCommands.TryClose(_definition, world, 0);
            _check("durdurma: yıkım başlayınca biter", !world.FacilityPaused[0]);

            var taken = new WorldState(2, 1, Slots, _definition.ResourceCount);
            taken.CitySlotStart[1] = Slots;
            taken.FacilityBuilding[0] = _definition.BuildingIndex("iron_mine");
            taken.FacilityRecipe[0] = _definition.RecipeIndex("iron_mine");
            taken.FacilityLevel[0] = 1;
            FacilityCommands.TrySetPaused(taken, 0, true);
            CityHandover.Move(_definition, taken, 0, 1);
            _check("durdurma: şehir el değiştirince biter", taken.CityOwner[0] == 1 && !taken.FacilityPaused[0]);
        }

        private static WorldState FedFactoryWorld()
        {
            WorldState world = WorldWith("steel_factory", "dam");
            foreach (string key in new[] { "iron", "coal", "chrome", "spare", "machine" })
            {
                SetStock(world, key, 100000);
            }

            return world;
        }

        private static void ProductIsChosenWhenBuilding()
        {
            WorldState world = EmptyWorld();
            SetStock(world, "steel", 1000);
            SetStock(world, "cement", 1000);
            SetStock(world, "machine", 10);
            int factory = _definition.BuildingIndex("weapon_equipment_factory");
            int kit = _definition.RecipeIndex("infantryKit");
            long money = world.Money[0];

            _check("ürün: başka tesisin ürünü seçilemez", FacilityCommands.TryBuild(_definition, world, 0, 0, factory, _definition.RecipeIndex("tank")) == -1);
            _check("ürün: reddedilen kurulum para harcamaz", world.Money[0] == money);

            int slot = FacilityCommands.TryBuild(_definition, world, 0, 0, factory, kit);
            _check("ürün: seçilen ürünle kurulur", slot == 0 && world.FacilityRecipe[slot] == kit);

            int second = FacilityCommands.TryBuild(_definition, world, 0, 0, factory);
            _check("ürün: seçilmezse ilk ürün", world.FacilityRecipe[second] == _definition.RecipeIndex("rifle"));
            _check("ürün: seçenek yalnızca çok ürünlü tesiste", _definition.HasProductChoice(factory)
                && !_definition.HasProductChoice(_definition.BuildingIndex("tracked_vehicle_factory"))
                && !_definition.HasProductChoice(_definition.BuildingIndex("port")));
        }

        private static void ProductCanBeChangedLater()
        {
            WorldState world = WorldWith("weapon_equipment_factory", "dam");
            int ammunition = _definition.RecipeIndex("ammunition");
            SetStock(world, "steel", 100);
            SetStock(world, "spare", 100);
            world.FacilityLevel[0] = 2;
            world.FacilityExperience[0] = 500;
            ulong before = world.Checksum();

            _check("ürün değiştirme: olur", FacilityCommands.TrySetRecipe(_definition, world, 0, ammunition));
            _check("ürün değiştirme: yeni ürün yazılır", world.FacilityRecipe[0] == ammunition);
            _check("ürün değiştirme: seviye ve deneyim kalır", world.FacilityLevel[0] == 2 && world.FacilityExperience[0] == 500);
            _check("ürün değiştirme: durum özetine girer", world.Checksum() != before);
            _check("ürün değiştirme: başka tesisin ürünü olmaz", !FacilityCommands.TrySetRecipe(_definition, world, 0, _definition.RecipeIndex("steel"))
                && world.FacilityRecipe[0] == ammunition);
            _check("ürün değiştirme: boş slotta olmaz", !FacilityCommands.TrySetRecipe(_definition, world, 2, ammunition));

            // Kimyasal yok: mühimmat alarm verir, yalnızca çelik isteyen tüfeğe geçince alarm kalkar.
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("ürün değiştirme: eksik girdi alarm verir", world.FacilityAlarm[0] == WorldState.AlarmActive && Stock(world, "ammunition") == 0);
            FacilityCommands.TrySetRecipe(_definition, world, 0, _definition.RecipeIndex("rifle"));
            _check("ürün değiştirme: eski alarm kalkar", world.FacilityAlarm[0] == WorldState.AlarmNone);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            _check("ürün değiştirme: yeni ürün stoğa girer", Stock(world, "rifle") > 0);
        }

        // Her savunma fabrikası her ürününü gerçekten stoğa koyar ve girdisini harcar.
        private static void DefenseFactoriesMakeMilitaryProducts()
        {
            string[] factories = { "weapon_equipment_factory", "tracked_vehicle_factory", "wheeled_vehicle_factory" };
            foreach (string key in factories)
            {
                int building = _definition.BuildingIndex(key);
                _check("savunma: " + key + " kurulabilir", !_definition.BuildingLocked[building] && _definition.BuildingMoneyMilli[building] > 0);
                for (int i = _definition.BuildingRecipeStart[building]; i < _definition.BuildingRecipeStart[building + 1]; i++)
                {
                    int recipe = _definition.BuildingRecipes[i];
                    WorldState world = WorldWith(key, "dam");
                    FacilityCommands.TrySetRecipe(_definition, world, 0, recipe);
                    foreach (string input in new[] { "steel", "chemical", "spare", "machine", "titanium" })
                    {
                        SetStock(world, input, 1000);
                    }

                    EconomySimulator.AdvanceCountry(_definition, world, 0);
                    int output = _definition.OutputStart[recipe];
                    string product = _definition.ResourceKeys[_definition.OutputResource[output]];
                    _check("savunma: " + product + " stoğa girer", Stock(world, product) == _definition.OutputMilliPerDay[output]);
                    _check("savunma: " + product + " çelik harcar", Stock(world, "steel") < 1000 * Unit);
                }
            }
        }

        private static void MilitaryProductsStartEmptyAndDefenseIsNotPlaced()
        {
            var settings = new WorldGeneratorSettings { CountryCount = 20, CityCount = 300, FacilitiesPerCity = 3, Seed = 11 };
            WorldState world = WorldGenerator.Create(_definition, settings);
            bool isEmpty = true;
            for (int index = 0; index < world.Stock.Length; index++)
            {
                isEmpty &= !_definition.IsDefenseProduct(index % world.ResourceCount) || world.Stock[index] == 0;
            }

            bool noDefense = true;
            for (int slot = 0; slot < world.FacilityCount; slot++)
            {
                int building = world.FacilityBuilding[slot];
                noDefense &= building == WorldState.NoBuilding || !_definition.BuildingIsDefense[building];
            }

            _check("savunma: askeri ürün stoğu sıfırdan başlar", _definition.IsDefenseProduct(_definition.ResourceIndex("tank")) && isEmpty);
            _check("savunma: diğer stoklar değişmez", Stock(world, "steel") == settings.StartingStockUnits * Unit);
            _check("savunma: askeri fabrika rastgele dağıtılmaz", noDefense);
        }

        private static void GeneratedWorldRespectsRules()
        {
            var settings = new WorldGeneratorSettings { CountryCount = 20, CityCount = 300, FacilitiesPerCity = 3, Seed = 11 };
            WorldState world = WorldGenerator.Create(_definition, settings);

            bool slotsContiguous = world.CitySlotStart[world.CityCount] == world.FacilityCount;
            bool slotCityMatches = true;
            bool extractionHasDeposit = true;
            bool extractionUnique = true;

            for (int city = 0; city < world.CityCount; city++)
            {
                long seen = 0;
                for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
                {
                    slotCityMatches &= world.FacilityCity[slot] == city;
                    int building = world.FacilityBuilding[slot];
                    if (building == WorldState.NoBuilding || !_definition.BuildingNeedsDeposit[building])
                    {
                        continue;
                    }

                    extractionHasDeposit &= FacilityCommands.HasDeposit(world, city, building);
                    extractionUnique &= (seen & (1L << building)) == 0;
                    seen |= 1L << building;
                }
            }

            _check("dünya: slotlar art arda", slotsContiguous);
            _check("dünya: slot şehri doğru", slotCityMatches);
            _check("dünya: çıkarma tesisi kaynağın üstünde", extractionHasDeposit);
            _check("dünya: her kaynağa tek tesis", extractionUnique);
            _check("dünya: kurulu tesis sayılır", world.CountBuiltFacilities() == 900);
            _check("dünya: boş slot da var", world.FacilityCount > world.CountBuiltFacilities());
        }

        private static void EmptySlotsCostNothingAndDoNotAllocate()
        {
            WorldState world = EmptyWorld();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int day = 0; day < 10; day++)
            {
                EconomySimulator.AdvanceDay(_definition, world);
            }

            _check("boş slot: bellek ayırmaz", GC.GetAllocatedBytesForCurrentThread() - before == 0);
            _check("boş slot: üretim yok", Stock(world, "iron") == 0);
        }

        private static WorldState EmptyWorld()
        {
            var world = new WorldState(1, 1, Slots, _definition.ResourceCount);
            world.CountryCityStart[1] = 1;
            world.CountryFacilityStart[1] = Slots;
            world.CitySlotStart[1] = Slots;
            world.Money[0] = 1000000 * Unit;
            world.Satisfaction[0] = _definition.Balance.BaseSatisfactionPermille;
            world.GridCapacityMilli[0] = 1000 * Unit;
            world.EnergyRatioPermille[0] = EconomyDefinition.Permille;
            world.RandomState[0] = 1;

            // Bu testler oyuncunun komutlarını sınar; AI'ın tesis kararları karışmaz.
            world.CountryPlayerControlled[0] = true;
            for (int resource = 0; resource < _definition.ResourceCount; resource++)
            {
                world.PriceMilli[resource] = _definition.BasePriceMilli[resource];
            }

            return world;
        }

        private static WorldState WorldWith(params string[] buildings)
        {
            WorldState world = EmptyWorld();
            for (int slot = 0; slot < buildings.Length; slot++)
            {
                int building = _definition.BuildingIndex(buildings[slot]);
                world.FacilityBuilding[slot] = building;
                world.FacilityRecipe[slot] = _definition.BuildingDefaultRecipe(building);
                world.FacilityLevel[slot] = 1;
                world.FacilityMachineDays[slot] = _definition.Balance.MachineLifeDays;
            }

            return world;
        }

        private static void SetStock(WorldState world, string resource, long units)
        {
            world.Stock[_definition.ResourceIndex(resource)] = units * Unit;
        }

        private static long Stock(WorldState world, string resource)
        {
            return world.Stock[_definition.ResourceIndex(resource)];
        }
    }
}
