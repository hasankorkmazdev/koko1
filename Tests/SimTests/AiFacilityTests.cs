using System;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // AI ülkesinin tesis kararları: docs/AI.md 2.
    public static class AiFacilityTests
    {
        private const long Unit = EconomyDefinition.MilliPerUnit;
        private const int Ai = 0;
        private const int Seller = 1;
        private const int SlotsPerCity = 4;
        private const int AiCities = 2;
        private const int Cities = AiCities + 1;
        private const int SellerCity = AiCities;

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;

            BuildsForPeoplesShortage();
            CountsFacilitiesUnderConstruction();
            KeepsTheReserve();
            BuysMissingMaterialsFirst();
            BuildsTheInputChainWhenNothingIsSold();
            EnergyComesFirst();
            FactoryWaitsForEnergy();
            FullGridIsUpgraded();
            PausesUnsoldProductAndResumes();
            PausesTheLowestLevelFirst();
            SwitchesALosingProduct();
            BuildsForUnmetDemand();
            LeavesThePlayerAndOffDaysAlone();
        }

        private static void BuildsForPeoplesShortage()
        {
            WorldState world = MakeWorld();
            AddDeposit(world, 0, "farm");
            AddDeposit(world, 1, "farm");
            SetShortage(world, "food", 10);

            AiFacilities.Plan(_definition, null, world, Ai);

            _check("ai tesis: gıda eksiğine çiftlik kurar", world.FacilityBuilding[0] == Building("farm") && world.FacilityBuildDays[0] > 0);
            _check("ai tesis: bir kararda tek tesis", world.CountBuiltFacilities() == 1);
        }

        private static void CountsFacilitiesUnderConstruction()
        {
            WorldState world = MakeWorld();
            AddDeposit(world, 0, "farm");
            AddDeposit(world, 1, "farm");
            SetShortage(world, "food", 10);
            AiFacilities.Plan(_definition, null, world, Ai);

            // Günlük hesap inşaattaki tesisin üretimini yazar.
            world.PlannedOutputMilli[Resource("food")] = FarmOutput();
            NextPlanningDay(world);
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: inşaattaki tesisin karşıladığı eksiğe ikinci tesis kurmaz", world.CountBuiltFacilities() == 1);

            SetShortage(world, "food", 30);
            NextPlanningDay(world);
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: karşılanmayan eksiğe ikinci tesis kurar", world.CountBuiltFacilities() == 2 && world.FacilityBuilding[SlotsPerCity] == Building("farm"));
        }

        private static void KeepsTheReserve()
        {
            WorldState world = MakeWorld();
            AddDeposit(world, 0, "farm");
            SetShortage(world, "food", 10);
            long cost = OrderCosts.BuildMoneyMilli(_definition, world, 0, Building("farm"));
            world.CountryTaxIncomeMilli[Ai] = 1000 * Unit;
            long reserve = _definition.Balance.AiReserveIncomeDays * world.CountryTaxIncomeMilli[Ai];
            world.Money[Ai] = reserve + cost - 1;

            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: hazinede yedek kalmayacaksa kurmaz", world.CountBuiltFacilities() == 0 && world.Money[Ai] == reserve + cost - 1);

            world.Money[Ai] = reserve + cost;
            NextPlanningDay(world);
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: yedek kalıyorsa kurar", world.CountBuiltFacilities() == 1 && world.Money[Ai] == reserve);
        }

        private static void BuysMissingMaterialsFirst()
        {
            WorldState world = MakeWorld();
            AddDeposit(world, 0, "farm");
            SetShortage(world, "food", 10);
            int cement = Resource("cement");
            world.Stock[cement] = 0;
            world.OfferMilli[Seller * world.ResourceCount + cement] = 1000 * Unit;
            world.MarketOfferTotal[cement] = 1000 * Unit;
            long money = world.Money[Ai];

            AiFacilities.Plan(_definition, null, world, Ai);

            _check("ai tesis: eksik malzemeyi pazardan alır", world.InTransitMilli[cement] > 0 && world.Money[Ai] < money);
            _check("ai tesis: malzeme gelmeden kurmaz", world.CountBuiltFacilities() == 0);
        }

        // İlaç fabrikası kimyasal ister, kimya tesisi petrol ister; hiçbiri ne stokta ne pazarda: önce petrol kuyusu kurulur.
        private static void BuildsTheInputChainWhenNothingIsSold()
        {
            WorldState world = MakeWorld();
            AddDeposit(world, 1, "oil_well");
            SetShortage(world, "medicine", 10);
            SetStock(world, Ai, "chemical", 0);
            SetStock(world, Ai, "oil", 0);
            SetStock(world, Ai, "gas", 0);

            AiFacilities.Plan(_definition, null, world, Ai);

            _check("ai tesis: girdisi hiçbir yerde olmayan zincirde önce hammadde kurulur", world.FacilityBuilding[SlotsPerCity] == Building("oil_well") && world.CountBuiltFacilities() == 1);
        }

        private static void EnergyComesFirst()
        {
            WorldState world = MakeWorld();
            AddDeposit(world, 0, "farm");
            SetShortage(world, "food", 10);
            world.EnergyPeopleDemandMilli[Ai] = 100 * Unit;

            AiFacilities.Plan(_definition, null, world, Ai);

            _check("ai tesis: enerji eksiği gıdadan önce gelir", world.CountBuiltFacilities() == 1 && world.FacilityBuilding[0] == Building("wind_plant"));
        }

        private static void FactoryWaitsForEnergy()
        {
            WorldState world = MakeWorld();
            SetShortage(world, "spare", 10);
            world.EnergyPeopleDemandMilli[Ai] = 10 * Unit;
            world.EnergyProducedMilli[Ai] = 10 * Unit;

            AiFacilities.Plan(_definition, null, world, Ai);

            _check("ai tesis: enerji yeni fabrikaya yetmiyorsa önce santral kurar", world.CountBuiltFacilities() == 1 && world.FacilityBuilding[0] == Building("wind_plant"));

            world.PlannedEnergyMilli[Ai] = 2 * _definition.EnergyMilliPerDay[_definition.RecipeIndex("wind_plant")];
            NextPlanningDay(world);
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: santral yolda iken fabrikayı kurar", world.CountBuiltFacilities() == 2 && world.FacilityBuilding[1] == Building("machine_factory")
                && world.FacilityRecipe[1] == _definition.RecipeIndex("spare"));
        }

        private static void FullGridIsUpgraded()
        {
            WorldState world = MakeWorld();
            EnergyCommands.SetGridLevel(_definition, world, Ai, 1);
            world.EnergyProducedMilli[Ai] = world.GridCapacityMilli[Ai];
            world.EnergyPeopleDemandMilli[Ai] = world.GridCapacityMilli[Ai];

            SetStock(world, Ai, "iron", 10000);

            AiFacilities.Plan(_definition, null, world, Ai);

            _check("ai tesis: şebeke doluysa santral yerine şebeke gelişir", GridUpgrades.IsRunning(world, Ai) && world.CountBuiltFacilities() == 0);
            _check("ai tesis: sıradaki şehirlerin malzemesini satmaz",
                MarketReserves.HoldMilli(_definition, null, world, Ai, Resource("iron"), false) >= GridUpgrades.CityNeedMilli(_definition, world, Ai, Resource("iron")));

            WorldState early = MakeWorld();
            EnergyCommands.SetGridLevel(_definition, early, Ai, 1);
            SetStock(early, Ai, "iron", 10000);
            early.EnergyProducedMilli[Ai] = early.GridCapacityMilli[Ai] * _definition.Balance.AiGridStartPermille / EconomyDefinition.Permille - 1;
            AiFacilities.Plan(_definition, null, early, Ai);
            _check("ai tesis: şebeke boşken geliştirmez", !GridUpgrades.IsRunning(early, Ai));
            early.EnergyProducedMilli[Ai]++;
            AiFacilities.Plan(_definition, null, early, Ai);
            _check("ai tesis: şebeke dolmadan geliştirmeye başlar", GridUpgrades.IsRunning(early, Ai));
        }

        private static void PausesUnsoldProductAndResumes()
        {
            WorldState world = MakeWorld();
            int slot = Place(world, 0, "iron_mine", 1);
            int iron = Resource("iron");
            long limit = MineOutput(1) * _definition.Balance.AiPauseOfferDays;

            world.OfferMilli[iron] = limit - 1;
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: satılmayan mal sınırın altındaysa durdurmaz", !world.FacilityPaused[slot]);

            world.OfferMilli[iron] = limit;
            NextPlanningDay(world);
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: satılmayan mal 30 günlük üretimi geçince durdurur", world.FacilityPaused[slot]);

            world.OfferMilli[iron] = limit / 2;
            NextPlanningDay(world);
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: yarısına inmeden başlatmaz", world.FacilityPaused[slot]);

            world.OfferMilli[iron] = limit / 2 - 1;
            NextPlanningDay(world);
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: satılmayan mal yarısının altına inince yeniden başlatır", !world.FacilityPaused[slot]);
        }

        private static void PausesTheLowestLevelFirst()
        {
            WorldState world = MakeWorld();
            int high = Place(world, 0, "iron_mine", 2);
            int low = Place(world, 1, "iron_mine", 1);
            world.OfferMilli[Resource("iron")] = (MineOutput(1) + MineOutput(2)) * _definition.Balance.AiPauseOfferDays;

            AiFacilities.Plan(_definition, null, world, Ai);

            _check("ai tesis: önce seviyesi düşük olan durur", world.FacilityPaused[low] && !world.FacilityPaused[high]);
        }

        private static void SwitchesALosingProduct()
        {
            WorldState world = MakeWorld();
            int slot = Place(world, 0, "weapon_equipment_factory", 1);
            world.FacilityRecipe[slot] = _definition.RecipeIndex("rifle");
            world.PriceMilli[Resource("rifle")] = 1;
            world.PriceMilli[Resource("infantryKit")] = 1;

            AiFacilities.Plan(_definition, null, world, Ai);

            _check("ai tesis: zarar eden ürün kâr edene geçer", world.FacilityRecipe[slot] == _definition.RecipeIndex("ammunition"));
        }

        private static void BuildsForUnmetDemand()
        {
            WorldState world = MakeWorld();
            AddDeposit(world, 0, "iron_mine");
            int iron = Resource("iron");

            world.MarketUnmetMilli[iron] = MineOutput(1) - 1;
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: talep bir günlük üretimi karşılamıyorsa pazar için kurmaz", world.CountBuiltFacilities() == 0);

            world.MarketUnmetMilli[iron] = 2 * MineOutput(1);
            world.PlannedOutputMilli[Seller * world.ResourceCount + iron] = MineOutput(1) + 1;
            NextPlanningDay(world);
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: talebi dünyada inşaatı süren tesisler karşılıyorsa kurmaz", world.CountBuiltFacilities() == 0);

            world.PlannedOutputMilli[Seller * world.ResourceCount + iron] = 0;
            NextPlanningDay(world);
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: karşılanmayan talebe pazar için kurar", world.FacilityBuilding[0] == Building("iron_mine") && world.CountBuiltFacilities() == 1);
        }

        private static void LeavesThePlayerAndOffDaysAlone()
        {
            WorldState world = MakeWorld();
            AddDeposit(world, 0, "farm");
            SetShortage(world, "food", 10);

            world.Day = 1;
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: karar günü değilse bir şey yapmaz", world.CountBuiltFacilities() == 0);

            world.Day = 0;
            world.CountryPlayerControlled[Ai] = true;
            AiFacilities.Plan(_definition, null, world, Ai);
            _check("ai tesis: oyuncunun ülkesine dokunmaz", world.CountBuiltFacilities() == 0);
        }

        // AI'ın iki şehri ve bir komşu satıcı ülke. Gün 0, AI ülkesinin karar günüdür.
        private static WorldState MakeWorld()
        {
            var world = new WorldState(2, Cities, Cities * SlotsPerCity, _definition.ResourceCount);
            world.CountryCityStart[1] = AiCities;
            world.CountryCityStart[2] = Cities;
            world.CountryFacilityStart[1] = AiCities * SlotsPerCity;
            world.CountryFacilityStart[2] = Cities * SlotsPerCity;
            for (int city = 0; city < Cities; city++)
            {
                world.CitySlotStart[city + 1] = (city + 1) * SlotsPerCity;
                world.CityOwner[city] = city < AiCities ? Ai : Seller;
                world.CityLegalOwner[city] = world.CityOwner[city];
                world.Satisfaction[city] = _definition.Balance.BaseSatisfactionPermille;
                for (int slot = city * SlotsPerCity; slot < (city + 1) * SlotsPerCity; slot++)
                {
                    world.FacilityCity[slot] = city;
                }
            }

            for (int country = 0; country < world.CountryCount; country++)
            {
                world.Money[country] = 1000000 * Unit;
                world.GridCapacityMilli[country] = 100000 * Unit;
                world.EnergyRatioPermille[country] = EconomyDefinition.Permille;
                world.EnergyFactoryPermille[country] = EconomyDefinition.Permille;
                world.RandomState[country] = 1;
            }

            for (int resource = 0; resource < _definition.ResourceCount; resource++)
            {
                world.PriceMilli[resource] = _definition.BasePriceMilli[resource];
            }

            foreach (string material in new[] { "steel", "cement", "machine", "spare", "chemical", "chrome" })
            {
                SetStock(world, Ai, material, 10000);
            }

            CountryDistances.SetFromCapitals(world, new double[2], new double[] { 0, 1 });
            CountryRoutes.SetLandNeighbors(world, Ai, Seller);
            return world;
        }

        private static int Place(WorldState world, int city, string building, int level)
        {
            int index = Building(building);
            AddDeposit(world, city, building);
            _check("ai tesis: deneme tesisi yerleşir", FacilityCommands.PlaceReady(_definition, world, city, index, _definition.BuildingDefaultRecipe(index), level, 0) == BuildBlock.None);
            for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
            {
                if (world.FacilityBuilding[slot] == index)
                {
                    return slot;
                }
            }

            return -1;
        }

        private static void NextPlanningDay(WorldState world)
        {
            world.Day += _definition.Balance.AiPlanningIntervalDays;
        }

        private static void SetShortage(WorldState world, string resource, long units)
        {
            int index = Resource(resource);
            world.DailyShortage[index] = units * Unit;
            world.Stock[index] = 0;
        }

        private static void SetStock(WorldState world, int country, string resource, long units)
        {
            world.Stock[country * world.ResourceCount + Resource(resource)] = units * Unit;
        }

        private static void AddDeposit(WorldState world, int city, string building)
        {
            world.CityDeposits[city] |= 1L << Building(building);
        }

        private static long FarmOutput()
        {
            int farm = _definition.RecipeIndex("farm");
            return _definition.OutputMilliPerDay[_definition.OutputStart[farm]];
        }

        private static long MineOutput(int level)
        {
            int mine = _definition.RecipeIndex("iron_mine");
            return _definition.OutputMilliPerDay[_definition.OutputStart[mine]] * EconomySimulator.LevelSpeedPermille(_definition.Balance, level) / EconomyDefinition.Permille;
        }

        private static int Building(string key)
        {
            return _definition.BuildingIndex(key);
        }

        private static int Resource(string key)
        {
            return _definition.ResourceIndex(key);
        }
    }
}
