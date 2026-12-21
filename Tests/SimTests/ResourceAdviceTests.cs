using System;
using System.Collections.Generic;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Kaynak penceresinin "Nereye gidiyor" ve "Ne yapabilirsin" bölümleri: docs/TECH_PLAN.md 5.3.6.
    public static class ResourceAdviceTests
    {
        private const long Unit = EconomyDefinition.MilliPerUnit;
        private const int Permille = EconomyDefinition.Permille;
        private const int SlotsPerCity = 3;
        private const int HalfEnergy = 500;
        private const int DoubleDensity = 2000;
        private const long ShortUnits = 10;

        private static readonly double[] CapitalLat = { 0, 0, 0, 0 };
        private static readonly double[] CapitalLon = { 0, 5, 15, 30 };

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;

            AdviceAlsoForGrowingResource();
            EnergyCountsTheNetGain();
            StoppedFacilitiesNameWhatIsMissing();
            ReadyUpgradeIsOffered();
            BuildPicksTheRichestFreeCity();
            BuildNeedsInputsInStock();
            FixesComeFirstAndAreCapped();
            MarketPicksTheCheapestReachableSeller();
            UsesAddUpToConsumption();
        }

        private static void AdviceAlsoForGrowingResource()
        {
            WorldState world = MakeWorld(1);
            Place(world, 0, 0, "refinery", 1);
            world.EnergyFactoryPermille[0] = HalfEnergy;
            world.DailyProduced[Resource("fuel")] = ShortUnits * Unit;

            _check("öneri: azalmayan kaynakta da öneri var", Advise(world, "fuel").Exists(item => item.Kind == AdviceKind.Energy));
        }

        private static void EnergyCountsTheNetGain()
        {
            WorldState world = MakeWorld(1);
            int refinery = Place(world, 0, 0, "refinery", 1);
            world.EnergyFactoryPermille[0] = HalfEnergy;
            MakeShort(world, "fuel");
            MakeShort(world, "oil");

            int recipe = world.FacilityRecipe[refinery];
            long fullOutput = _definition.OutputMilliPerDay[_definition.OutputStart[recipe]];
            List<Advice> fuel = Advise(world, "fuel");
            _check("öneri: enerji eksiği fabrikanın ürününü azaltır", fuel[0].Kind == AdviceKind.Energy && fuel[0].Count == 1);
            _check("öneri: enerjinin kazancı yarım hızdan tam hıza fark", fuel[0].GainMilli == fullOutput - fullOutput * HalfEnergy / Permille);
            _check("öneri: enerji girdiyi de artırırsa önerilmez", !Advise(world, "oil").Exists(item => item.Kind == AdviceKind.Energy));

            world.EnergyFactoryPermille[0] = Permille;
            _check("öneri: tam enerjide enerji önerilmez", !Advise(world, "fuel").Exists(item => item.Kind == AdviceKind.Energy));
        }

        private static void StoppedFacilitiesNameWhatIsMissing()
        {
            WorldState world = MakeWorld(2);
            Stop(Place(world, 0, 0, "refinery", 1), world, Resource("oil"));
            Stop(Place(world, 1, 0, "refinery", 1), world, Resource("oil"));
            int recipe = _definition.BuildingDefaultRecipe(_definition.BuildingIndex("refinery"));
            MakeShort(world, "fuel");

            List<Advice> advice = Advise(world, "fuel");
            Advice stopped = advice.Find(item => item.Kind == AdviceKind.Stopped);
            _check("öneri: duran tesisler eksik girdiyle birlikte yazılır", stopped != null && stopped.Missing == Resource("oil") && stopped.Count == 2);
            _check("öneri: duran tesislerin kazancı tam üretimleri", stopped != null && stopped.GainMilli == 2 * _definition.OutputMilliPerDay[_definition.OutputStart[recipe]]);

            SetStock(world, "oil", 1000);
            stopped = Advise(world, "fuel").Find(item => item.Kind == AdviceKind.Stopped);
            _check("öneri: sonradan gelen girdi sebebi değiştirmez", stopped != null && stopped.Missing == Resource("oil"));
        }

        private static void ReadyUpgradeIsOffered()
        {
            WorldState world = MakeWorld(2);
            Place(world, 0, 0, "iron_mine", 1);
            int ready = Place(world, 1, 0, "iron_mine", 1);
            world.FacilityExperience[ready] = FacilityCommands.ExperienceNeeded(_definition, 1);
            MakeShort(world, "iron");

            Advice upgrade = Advise(world, "iron").Find(item => item.Kind == AdviceKind.Upgrade);
            int recipe = world.FacilityRecipe[ready];
            long output = _definition.OutputMilliPerDay[_definition.OutputStart[recipe]];
            long gain = output * EconomySimulator.LevelSpeedPermille(_definition.Balance, 2) / Permille - output;
            _check("öneri: yükseltmeye hazır tesis gösterilir", upgrade != null && upgrade.Slot == ready && upgrade.City == 1 && upgrade.Count == 1);
            _check("öneri: yükseltmenin kazancı ve bedeli", upgrade != null && upgrade.GainMilli == gain
                && upgrade.CostMilli == OrderCosts.UpgradeMoneyMilli(_definition, world, 1, world.FacilityBuilding[ready], 1));
        }

        private static void BuildPicksTheRichestFreeCity()
        {
            WorldState world = MakeWorld(3);
            int well = _definition.BuildingIndex("oil_well");
            world.DepositStride = _definition.BuildingCount;
            world.CityDepositPermille = new int[3 * _definition.BuildingCount];
            for (int city = 0; city < 3; city++)
            {
                world.CityDeposits[city] = 1L << well;
                world.CityDepositPermille[city * _definition.BuildingCount + well] = city == 0 ? Permille : DoubleDensity;
            }

            // Üçüncü şehrin slotları dolu.
            for (int slot = 0; slot < SlotsPerCity; slot++)
            {
                Place(world, 2, slot, "wind_plant", 1);
            }

            MakeShort(world, "oil");
            Advice build = Advise(world, "oil").Find(item => item.Kind == AdviceKind.Build);
            int recipe = _definition.BuildingDefaultRecipe(well);
            long expected = _definition.OutputMilliPerDay[_definition.OutputStart[recipe]] * DoubleDensity / Permille;
            _check("öneri: en yoğun yatağı olan boş şehir seçilir", build != null && build.City == 1 && build.Building == well && build.Recipe == recipe);
            _check("öneri: kurulumun kazancı ve bedeli", build != null && build.GainMilli == expected
                && build.CostMilli == OrderCosts.BuildMoneyMilli(_definition, world, 1, well));
        }

        private static void BuildNeedsInputsInStock()
        {
            WorldState world = MakeWorld(1);
            MakeShort(world, "fuel");
            _check("öneri: girdisi stokta olmayan fabrika önerilmez", !Advise(world, "fuel").Exists(item => item.Kind == AdviceKind.Build));

            SetStock(world, "oil", 100);
            Advice build = Advise(world, "fuel").Find(item => item.Kind == AdviceKind.Build);
            _check("öneri: girdisi olan fabrika önerilir", build != null && build.Building == _definition.BuildingIndex("refinery"));
        }

        private static void FixesComeFirstAndAreCapped()
        {
            WorldState world = MakeWorld(3);
            Place(world, 0, 0, "steel_factory", 1);
            int noMachine = Place(world, 1, 0, "steel_factory", 1);
            int noSpare = Place(world, 2, 0, "steel_factory", 1);
            Stop(noMachine, world, _definition.Machine);
            Stop(noSpare, world, _definition.Spare);
            world.EnergyFactoryPermille[0] = HalfEnergy;
            SetStock(world, "iron", 1000);
            SetStock(world, "coal", 1000);
            SetStock(world, "chrome", 1000);
            MakeShort(world, "steel");

            List<Advice> advice = Advise(world, "steel");
            _check("öneri: en fazla üç düzeltme", advice.Count == ResourceAdvice.MaxFixes);
            _check("öneri: önce enerji, sonra duran tesisler", advice[0].Kind == AdviceKind.Energy
                && advice[1].Kind == AdviceKind.Stopped && advice[2].Kind == AdviceKind.Stopped);
            _check("öneri: makine ve yedek parça ayrı satırdır", advice.Exists(item => item.Missing == _definition.Machine) && advice.Exists(item => item.Missing == _definition.Spare));
        }

        private static void MarketPicksTheCheapestReachableSeller()
        {
            int oil = Resource("oil");
            var world = new WorldState(4, 4, 0, _definition.ResourceCount);
            for (int country = 0; country < 4; country++)
            {
                world.CountryCityStart[country + 1] = country + 1;
                world.OfferMilli[country * world.ResourceCount + oil] = 100 * Unit;
            }

            for (int resource = 0; resource < _definition.ResourceCount; resource++)
            {
                world.PriceMilli[resource] = _definition.BasePriceMilli[resource];
            }

            CountryDistances.SetFromCapitals(world, CapitalLat, CapitalLon);
            CountryRoutes.SetLandNeighbors(world, 0, 1);
            CountryRoutes.SetLandNeighbors(world, 0, 2);
            world.DailyConsumed[oil] = ShortUnits * Unit;

            Advice market = Advise(world, "oil").Find(item => item.Kind == AdviceKind.Market);
            _check("öneri: pazarda yolu açık en ucuz satıcı", market != null && market.Seller == 1
                && market.CostMilli == MarketCommands.UnitCostMilli(_definition, world, 0, 1, oil));
            _check("öneri: pazarın miktarı başkalarının teklifi", market != null && market.GainMilli == 300 * Unit && market.Days > 0);

            world.OfferMilli[1 * world.ResourceCount + oil] = 0;
            world.OfferMilli[2 * world.ResourceCount + oil] = 0;
            _check("öneri: yolu kapalı satıcı önerilmez", Advise(world, "oil").Count == 0);
        }

        private static void UsesAddUpToConsumption()
        {
            WorldState world = MakeWorld(1);
            Place(world, 0, 0, "refinery", 1);
            Place(world, 0, 1, "wind_plant", 1);
            Place(world, 0, 2, "wind_plant", 1);
            world.Population[0] = EconomyDefinition.Million;
            SetStock(world, "oil", 1000);
            SetStock(world, "food", 1000);
            SetStock(world, "medicine", 1000);
            SetStock(world, "fuel", 1000);
            SetStock(world, "spare", 1000);
            EconomySimulator.AdvanceCountry(_definition, world, 0);

            var uses = new List<ResourceUse>();
            bool sums = true;
            for (int resource = 0; resource < _definition.ResourceCount; resource++)
            {
                ResourceUses.Collect(world, 0, resource, uses);
                long total = 0;
                foreach (ResourceUse use in uses)
                {
                    total += use.AmountMilli;
                }

                sums &= total == world.DailyConsumed[resource];
            }

            _check("kullanım: kullanımların toplamı tüketime eşit", sums);
            ResourceUses.Collect(world, 0, Resource("oil"), uses);
            _check("kullanım: petrol yakıt üretimine gider", uses.Count == 1 && uses[0].Use == Resource("fuel"));
            ResourceUses.Collect(world, 0, Resource("food"), uses);
            _check("kullanım: gıda halka gider", uses.Count == 1 && uses[0].Use == ResourceUses.Special(world, ResourceUses.People));
            ResourceUses.Collect(world, 0, Resource("fuel"), uses);
            _check("kullanım: yakıt halka gider", uses.Count == 1 && uses[0].Use == ResourceUses.Special(world, ResourceUses.People));
            ResourceUses.Collect(world, 0, _definition.Spare, uses);
            _check("kullanım: yedek parça fabrika bakımına gider", uses.Count == 1 && uses[0].Use == ResourceUses.Special(world, ResourceUses.Upkeep));

            EconomySimulator.AdvanceCountry(_definition, world, 0);
            ResourceUses.Collect(world, 0, Resource("oil"), uses);
            _check("kullanım: her gün yeniden sayılır", uses.Count == 1 && uses[0].AmountMilli == world.DailyConsumed[Resource("oil")]);
        }

        private static List<Advice> Advise(WorldState world, string resource)
        {
            var advice = new List<Advice>();
            ResourceAdvice.Collect(_definition, world, 0, Resource(resource), advice);
            return advice;
        }

        private static int Resource(string key)
        {
            return _definition.ResourceIndex(key);
        }

        private static void MakeShort(WorldState world, string resource)
        {
            world.DailyConsumed[Resource(resource)] = ShortUnits * Unit;
        }

        private static void Stop(int slot, WorldState world, int missing)
        {
            world.FacilityAlarm[slot] = WorldState.AlarmActive;
            world.FacilityMissing[slot] = missing;
        }

        private static WorldState MakeWorld(int cities)
        {
            int slots = cities * SlotsPerCity;
            var world = new WorldState(1, cities, slots, _definition.ResourceCount);
            world.CountryCityStart[1] = cities;
            world.CountryFacilityStart[1] = slots;
            world.Money[0] = 1000000 * Unit;
            world.GridCapacityMilli[0] = 1000 * Unit;
            world.EnergyRatioPermille[0] = Permille;
            world.EnergyFactoryPermille[0] = Permille;
            world.RandomState[0] = 1;

            for (int city = 0; city < cities; city++)
            {
                world.CountryCities[city] = city;
                world.CitySlotStart[city] = city * SlotsPerCity;
                world.Satisfaction[city] = _definition.Balance.BaseSatisfactionPermille;
                for (int slot = 0; slot < SlotsPerCity; slot++)
                {
                    world.FacilityCity[city * SlotsPerCity + slot] = city;
                    world.CountrySlots[city * SlotsPerCity + slot] = city * SlotsPerCity + slot;
                }
            }

            world.CitySlotStart[cities] = slots;
            for (int resource = 0; resource < _definition.ResourceCount; resource++)
            {
                world.PriceMilli[resource] = _definition.BasePriceMilli[resource];
            }

            return world;
        }

        private static int Place(WorldState world, int city, int index, string building, int level)
        {
            int slot = world.CitySlotStart[city] + index;
            int buildingIndex = _definition.BuildingIndex(building);
            world.FacilityBuilding[slot] = buildingIndex;
            world.FacilityRecipe[slot] = _definition.BuildingDefaultRecipe(buildingIndex);
            world.FacilityLevel[slot] = level;
            world.FacilityMachineDays[slot] = _definition.Balance.MachineLifeDays;
            return slot;
        }

        private static void SetStock(WorldState world, string resource, long units)
        {
            world.Stock[Resource(resource)] = units * Unit;
        }
    }
}
