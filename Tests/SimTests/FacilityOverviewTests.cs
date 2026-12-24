using System;
using System.Collections.Generic;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Fabrikalar ekranının tür tür özeti.
    public static class FacilityOverviewTests
    {
        private const long Unit = EconomyDefinition.MilliPerUnit;
        private const int Permille = EconomyDefinition.Permille;
        private const int Cities = 3;
        private const int SlotsPerCity = 4;

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;

            GroupsFacilitiesByType();
            NamesWhatIsMissing();
            SectionsComeInOrder();
            SlotsPutProblemsFirst();
            StoppedCityIsNotAProblem();
        }

        private static void GroupsFacilitiesByType()
        {
            WorldState world = MakeWorld();
            Place(world, 0, "iron_mine");
            Place(world, 4, "iron_mine");
            Place(world, 8, "coal_mine");
            MakeReady(world, 0);
            world.FacilityUpgradeDays[4] = 3;
            world.FacilityPaused[4] = true;
            world.FacilityBuildDays[8] = 5;

            List<FacilityGroup> groups = Collect(world);
            FacilityGroup iron = Find(groups, "iron_mine");
            FacilityGroup coal = Find(groups, "coal_mine");
            _check("özet: yalnızca kurulu türler", groups.Count == 2);
            _check("özet: tür tür sayılır", iron.Total == 2 && coal.Total == 1);
            _check("özet: hazır, AR-GE ve durdurulan", iron.Ready == 1 && iron.Upgrading == 1 && iron.Paused == 1);
            _check("özet: inşaat", coal.Constructing == 1 && coal.Ready == 0 && coal.Section == FacilitySection.Working);

            FacilityCommands.TryClose(_definition, world, 8);
            coal = Find(Collect(world), "coal_mine");
            _check("özet: yıkılan inşaatta sayılmaz", coal.Total == 1 && coal.Demolishing == 1 && coal.Constructing == 0);
        }

        private static void NamesWhatIsMissing()
        {
            // Çelik fabrikası demir, kömür ve krom ister; üçüncüsünün makinesi bitmiştir.
            WorldState world = MakeWorld();
            Place(world, 0, "steel_factory");
            Place(world, 4, "steel_factory");
            Place(world, 8, "steel_factory");
            Place(world, 9, "iron_mine");

            // Enerjisiz fabrika girdi istemez; santral yoksa kimse durmuş sayılmaz.
            Place(world, 10, "coal_plant");
            SetStock(world, "iron", 1000);
            SetStock(world, "coal", 1000);
            SetStock(world, "spare", 1000);
            EconomySimulator.AdvanceCountry(_definition, world, 0);

            FacilityGroup steel = Find(Collect(world), "steel_factory");
            _check("özet: duran sayılır", steel.Stopped == 3 && steel.Section == FacilitySection.Stopped);
            _check("özet: eksik kaynak bir kez yazılır", steel.Missing.Count == 1 && steel.Missing[0].Resource == _definition.ResourceIndex("chrome"));
            _check("özet: çalışan türde eksik yok", Find(Collect(world), "iron_mine").Missing.Count == 0);

            SetStock(world, "chrome", 1000);
            world.FacilityMachineDays[4] = 0;
            world.FacilityMachineDays[8] = 0;
            SetStock(world, "machine", 0);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            steel = Find(Collect(world), "steel_factory");
            _check("özet: makinesi biten de duran sayılır", steel.Stopped == 2 && steel.Missing.Count == 1 && steel.Missing[0].Resource == _definition.Machine);

            // Makinesi de girdisi de olmayan fabrikada önce girdi yazılır.
            SetStock(world, "iron", 0);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            steel = Find(Collect(world), "steel_factory");
            _check("özet: önce girdi yazılır", steel.Stopped == 3 && steel.Missing.Count == 1 && steel.Missing[0].Resource == _definition.ResourceIndex("iron"));

            // Demir, fabrikalar durduktan sonra madenden gelmiştir; sebep yine demirdir.
            _check("özet: gün içinde gelen girdi sebebi değiştirmez", world.Stock[_definition.ResourceIndex("iron")] > 0);

            // En çok tesisi durduran kaynak önce gelir: ikisinin yedek parçası, birinin makinesi yoktur.
            Place(world, 1, "machine_factory");
            Place(world, 2, "machine_factory");
            Place(world, 3, "machine_factory");
            world.FacilityRecipe[1] = _definition.RecipeIndex("spare");
            world.FacilityRecipe[2] = _definition.RecipeIndex("machine");
            world.FacilityRecipe[3] = _definition.RecipeIndex("machine");
            world.FacilityMachineDays[1] = 0;
            SetStock(world, "steel", 1000);
            SetStock(world, "spare", 0);
            EconomySimulator.AdvanceCountry(_definition, world, 0);
            FacilityGroup machines = Find(Collect(world), "machine_factory");
            _check("özet: en çok durduran kaynak önce", machines.Missing.Count == 2
                && machines.Missing[0].Resource == _definition.Spare && machines.Missing[0].Facilities == 2
                && machines.Missing[1].Resource == _definition.Machine && machines.Missing[1].Facilities == 1);
        }

        private static void SectionsComeInOrder()
        {
            WorldState world = MakeWorld();
            Place(world, 0, "farm");
            Place(world, 4, "farm");
            Place(world, 8, "farm");
            Place(world, 1, "coal_mine");
            Place(world, 5, "iron_mine");
            Place(world, 9, "iron_mine");
            Place(world, 2, "refinery");
            MakeReady(world, 1);
            MakeReady(world, 5);
            MakeReady(world, 9);
            MakeReady(world, 2);
            world.FacilityAlarm[2] = WorldState.AlarmActive;

            List<FacilityGroup> groups = Collect(world);
            _check("özet: önce duran tür", groups[0].Building == _definition.BuildingIndex("refinery") && groups[0].Ready == 1);
            _check("özet: hazırlar sayıya göre", groups[1].Building == _definition.BuildingIndex("iron_mine") && groups[2].Building == _definition.BuildingIndex("coal_mine"));
            _check("özet: sorunsuz tür sonda", groups[3].Building == _definition.BuildingIndex("farm") && groups.Count == 4);
        }

        private static void SlotsPutProblemsFirst()
        {
            WorldState world = MakeWorld();
            Place(world, 0, "refinery");
            Place(world, 4, "refinery");
            Place(world, 8, "refinery");
            Place(world, 9, "refinery");
            Place(world, 1, "farm");
            MakeReady(world, 4);
            world.FacilityAlarm[8] = WorldState.AlarmActive;

            var slots = new List<int>();
            FacilityOverview.CollectSlots(_definition, world, 0, _definition.BuildingIndex("refinery"), slots);
            _check("şehir sırası: duran, hazır, diğerleri", slots.Count == 4 && slots[0] == 8 && slots[1] == 4 && slots[2] == 0 && slots[3] == 9);
        }

        private static void StoppedCityIsNotAProblem()
        {
            WorldState world = MakeWorld();
            Place(world, 0, "iron_mine");
            world.FacilityAlarm[0] = WorldState.AlarmStopped;
            FacilityGroup iron = Find(Collect(world), "iron_mine");
            _check("özet: şehri duran tesis bekler", iron.Waiting == 1 && iron.Stopped == 0 && iron.Section == FacilitySection.Working);
        }

        private static List<FacilityGroup> Collect(WorldState world)
        {
            var groups = new List<FacilityGroup>();
            FacilityOverview.Collect(_definition, world, 0, groups);
            return groups;
        }

        private static FacilityGroup Find(List<FacilityGroup> groups, string building)
        {
            return groups.Find(group => group.Building == _definition.BuildingIndex(building));
        }

        private static void MakeReady(WorldState world, int slot)
        {
            world.FacilityExperience[slot] = FacilityCommands.ExperienceNeeded(_definition, world.FacilityLevel[slot]);
        }

        private static void SetStock(WorldState world, string resource, long units)
        {
            world.Stock[_definition.ResourceIndex(resource)] = units * Unit;
        }

        private static void Place(WorldState world, int slot, string building)
        {
            int index = _definition.BuildingIndex(building);
            world.FacilityBuilding[slot] = index;
            world.FacilityRecipe[slot] = _definition.BuildingDefaultRecipe(index);
            world.FacilityLevel[slot] = 1;
            world.FacilityMachineDays[slot] = _definition.Balance.MachineLifeDays;
        }

        private static WorldState MakeWorld()
        {
            int slots = Cities * SlotsPerCity;
            var world = new WorldState(1, Cities, slots, _definition.ResourceCount);
            world.CountryCityStart[1] = Cities;
            world.CountryFacilityStart[1] = slots;
            world.GridCapacityMilli[0] = 1000 * Unit;
            world.EnergyRatioPermille[0] = Permille;
            world.EnergyFactoryPermille[0] = Permille;
            world.RandomState[0] = 1;
            for (int slot = 0; slot < slots; slot++)
            {
                world.FacilityCity[slot] = slot / SlotsPerCity;
                world.CountrySlots[slot] = slot;
            }

            for (int city = 0; city < Cities; city++)
            {
                world.CountryCities[city] = city;
                world.CitySlotStart[city] = city * SlotsPerCity;
                world.Satisfaction[city] = _definition.Balance.BaseSatisfactionPermille;
            }

            world.CitySlotStart[Cities] = slots;
            for (int resource = 0; resource < _definition.ResourceCount; resource++)
            {
                world.PriceMilli[resource] = _definition.BasePriceMilli[resource];
            }

            return world;
        }
    }
}
