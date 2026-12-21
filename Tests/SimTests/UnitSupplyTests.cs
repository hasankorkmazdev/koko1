using System;
using System.Collections.Generic;
using System.Linq;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Ordunun günlük gıda ve yakıt sarfı: docs/MILITARY.md 5.
    public static class UnitSupplyTests
    {
        private const int Player = 0;
        private const int Other = 1;
        private const int Capital = 0;
        private const int SecondCity = 1;
        private const int ForeignCity = 2;
        private const int Armored = 1;
        private const int Tank = 2;
        private const int Soldiers = 100;
        private const int Tanks = 10;
        private const int GarrisonSoldiers = 300;
        private const int FoodCivilians = 10;
        private const int TankFuelMilli = 400;
        private const long Unit = EconomyDefinition.MilliPerUnit;
        private const long CityPeople = 1000000;

        private static EconomyDefinition _economy;
        private static MilitaryDefinition _military;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition economy)
        {
            _check = check;
            _economy = economy;
            _military = UnitTests.SmallDefinition(economy);

            SoldiersAndGarrisonsEat();
            OnlyVehiclesOnHandBurnFuel();
            ArmyTakesFromTheStock();
            ArmyTakesBeforeThePeople();
            AmmunitionIsKeptInPeace();
            WithoutMilitaryDataNothingIsTaken();
            SupplyDoesNotAllocate();
            DataIsComplete();
        }

        private static void SoldiersAndGarrisonsEat()
        {
            WorldState world = NewWorld();
            _check("sarf: garnizon her şehirde yer", Needs(world).FoodMilli == FoodOf(GarrisonSoldiers * 2) && Needs(world).FoodMilli > 0);
            _check("sarf: garnizon yakıt harcamaz", Needs(world).FuelMilli == 0);

            UnitCommands.TryRaise(_military, world, Player, Armored, Capital, 2);
            _check("sarf: eğitimdeki birlik de yer", Needs(world).FoodMilli == FoodOf(GarrisonSoldiers * 2) + 2 * FoodOf(Soldiers));
            ArmyNeeds foreign = UnitSupply.DailyNeeds(_military, world, Other);
            _check("sarf: şeması ve birliği olmayan ülke harcamaz", foreign.FoodMilli == 0 && foreign.FuelMilli == 0);

            world.CityOwner[SecondCity] = Other;
            CityOwnership.RebuildCountryLists(world);
            _check("sarf: elden çıkan şehrin garnizonu yemez", Needs(world).FoodMilli == FoodOf(GarrisonSoldiers) + 2 * FoodOf(Soldiers));
        }

        private static void OnlyVehiclesOnHandBurnFuel()
        {
            WorldState world = NewWorld();
            MilitaryUnit unit = Ready(world);
            _check("sarf: duran birlik yakıtın %25'ini harcar", Needs(world).FuelMilli == Tanks * TankFuelMilli / 4);

            unit.March = new UnitMarch { Route = new[] { Capital, SecondCity }, KmPerDay = 30 };
            _check("sarf: yürüyen birlik yakıtın tamamını harcar", Needs(world).FuelMilli == Tanks * TankFuelMilli);

            unit.Equipment[Tank] = 4;
            _check("sarf: elinde olmayan tank yakıt harcamaz", Needs(world).FuelMilli == 4 * TankFuelMilli);
        }

        private static void ArmyTakesFromTheStock()
        {
            WorldState world = NewWorld();
            Ready(world);
            SetStock(world, _economy.Food, 100 * Unit);
            SetStock(world, _economy.Fuel, 100 * Unit);
            WorldState peace = NewWorld();
            SetStock(peace, _economy.Food, 100 * Unit);
            SetStock(peace, _economy.Fuel, 100 * Unit);
            ArmyNeeds needs = Needs(world);

            EconomySimulator.AdvanceCountry(_economy, world, Player, _military);
            EconomySimulator.AdvanceCountry(_economy, peace, Player);
            _check("sarf: gıda stoktan düşer", Stock(peace, _economy.Food) - Stock(world, _economy.Food) == needs.FoodMilli);
            _check("sarf: yakıt stoktan düşer", Stock(peace, _economy.Fuel) - Stock(world, _economy.Fuel) == needs.FuelMilli);
            _check("sarf: günlük tüketime yazılır", world.DailyConsumed[_economy.Food] - peace.DailyConsumed[_economy.Food] == needs.FoodMilli
                && world.DailyConsumed[_economy.Fuel] - peace.DailyConsumed[_economy.Fuel] == needs.FuelMilli);
        }

        private static void ArmyTakesBeforeThePeople()
        {
            WorldState world = NewWorld();
            Ready(world);
            ArmyNeeds needs = Needs(world);
            SetStock(world, _economy.Food, needs.FoodMilli);
            long peopleNeed = 2 * CityPeople * _economy.Balance.FoodMilliPerMillion / EconomyDefinition.Million;
            EconomySimulator.AdvanceCountry(_economy, world, Player, _military);
            _check("sarf: stok yetmezse önce ordu alır", Stock(world, _economy.Food) == 0 && world.DailyShortage[_economy.Food] == peopleNeed);
            _check("sarf: halkın payı azalınca nüfus düşer", world.Population[Capital] < CityPeople);

            SetStock(world, _economy.Food, needs.FoodMilli / 2);
            EconomySimulator.AdvanceCountry(_economy, world, Player, _military);
            _check("sarf: ordunun eksiği de yazılır", world.DailyShortage[_economy.Food] > needs.FoodMilli / 2 && Stock(world, _economy.Food) == 0);
        }

        private static void AmmunitionIsKeptInPeace()
        {
            WorldState world = NewWorld();
            Ready(world);
            SetStock(world, _economy.Ammunition, 50 * Unit);
            EconomySimulator.AdvanceCountry(_economy, world, Player, _military);
            _check("sarf: barışta mühimmat harcanmaz", Stock(world, _economy.Ammunition) == 50 * Unit && world.DailyShortage[_economy.Ammunition] == 0);
        }

        private static void WithoutMilitaryDataNothingIsTaken()
        {
            WorldState world = NewWorld();
            WorldState armed = NewWorld();
            Ready(armed);
            SetStock(world, _economy.Food, 100 * Unit);
            SetStock(armed, _economy.Food, 100 * Unit);
            EconomySimulator.AdvanceCountry(_economy, world, Player);
            EconomySimulator.AdvanceCountry(_economy, armed, Player);
            _check("sarf: askeri veri verilmezse ordu işlenmez", Stock(world, _economy.Food) == Stock(armed, _economy.Food));
        }

        private static void SupplyDoesNotAllocate()
        {
            WorldState world = NewWorld();
            Ready(world);
            EconomySimulator.AdvanceCountry(_economy, world, Player, _military);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int day = 0; day < 30; day++)
            {
                EconomySimulator.AdvanceCountry(_economy, world, Player, _military);
            }

            _check("sarf: günlük hesap bellek ayırmaz", GC.GetAllocatedBytesForCurrentThread() == before);
        }

        private static void DataIsComplete()
        {
            _check("sarf: gıda, yakıt ve mühimmat ordunun da ihtiyacıdır", Enumerable.Range(0, _economy.ResourceCount).Where(resource => ProductionReport.IsArmyNeed(_economy, resource))
                .OrderBy(resource => resource).SequenceEqual(new[] { _economy.Food, _economy.Fuel, _economy.Ammunition }.OrderBy(resource => resource)));
        }

        private static long FoodOf(int soldiers)
        {
            return soldiers * FoodCivilians * _economy.Balance.FoodMilliPerMillion / EconomyDefinition.Million;
        }

        private static ArmyNeeds Needs(WorldState world)
        {
            return UnitSupply.DailyNeeds(_military, world, Player);
        }

        private static MilitaryUnit Ready(WorldState world)
        {
            UnitCommands.AddReady(_military, world, Player, Armored, Capital);
            return world.CountryUnits[Player][0];
        }

        private static void SetStock(WorldState world, int resource, long milli)
        {
            world.Stock[Player * world.ResourceCount + resource] = milli;
        }

        private static long Stock(WorldState world, int resource)
        {
            return world.Stock[Player * world.ResourceCount + resource];
        }

        // Oyuncunun iki şehri, bir garnizon ve bir zırhlı şeması var; üçüncü şehir yabancıdır. Tesis yoktur.
        private static WorldState NewWorld()
        {
            var world = new WorldState(2, 3, 3, _economy.ResourceCount);
            world.CityOwner[ForeignCity] = Other;
            for (int city = 0; city < world.CityCount; city++)
            {
                world.Population[city] = CityPeople;
            }

            world.CountryCapital[Player] = Capital;
            world.CountryCapital[Other] = ForeignCity;
            CityOwnership.RebuildCountryLists(world);
            UnitTemplateCommands.AddStarting(_military, world, Player, new List<UnitTemplateData>
            {
                new UnitTemplateData { Name = "Garnizon", Type = "brigade", Icon = "garrison", Color = "#6F7A45", IsGarrison = true, Parts = new List<UnitPartAmount> { new UnitPartAmount { Key = "soldier", Amount = GarrisonSoldiers } } },
                new UnitTemplateData
                {
                    Name = "Zırhlı", Type = "brigade", Icon = "infantry", Color = "#6F7A45",
                    Parts = new List<UnitPartAmount> { new UnitPartAmount { Key = "soldier", Amount = Soldiers }, new UnitPartAmount { Key = "tank", Amount = Tanks } }
                }
            });
            return world;
        }
    }
}
