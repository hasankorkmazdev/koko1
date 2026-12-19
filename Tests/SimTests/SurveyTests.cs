using System;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Kaynak arama: docs/RESOURCES.md 2 ve 6.
    public static class SurveyTests
    {
        private const int Player = 0;
        private const int Other = 1;
        private const int City = 0;
        private const int SecondCity = 1;
        private const int ForeignCity = 2;

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;

            StartTakesMoneyAndRunsForDays();
            BadOrdersAreRejected();
            FullCityIsRejected();
        }

        private static void StartTakesMoneyAndRunsForDays()
        {
            WorldState world = NewWorld();
            long money = world.Money[Player];
            int days = OrderCosts.SurveyDays(_definition, world, City);
            _check("arama: bedeli ve süresi var", OrderCosts.SurveyMoneyMilli(_definition, world, City) > 0 && days > 0);

            ulong before = world.Checksum();
            _check("arama: başlar", SurveyCommands.TryStart(_definition, world, Player, City));
            _check("arama: parası baştan düşer", world.Money[Player] == money - OrderCosts.SurveyMoneyMilli(_definition, world, City));
            _check("arama: özet değişir", world.Checksum() != before);
            _check("arama: sürerken yeniden başlamaz", SurveyCommands.CheckStart(_definition, world, Player, City) == SurveyBlock.InProgress);
            _check("arama: başka şehirde başlar", SurveyCommands.CheckStart(_definition, world, Player, SecondCity) == SurveyBlock.None);

            for (int day = 1; day < days; day++)
            {
                EconomySimulator.FinishDay(_definition, world);
            }

            _check("arama: süre gün gün işler", world.CitySurveyDays[City] == 1);
            EconomySimulator.FinishDay(_definition, world);
            _check("arama: süresi bitince yeniden aranabilir", SurveyCommands.CheckStart(_definition, world, Player, City) == SurveyBlock.None);
        }

        private static void BadOrdersAreRejected()
        {
            WorldState world = NewWorld();
            _check("arama: yabancı şehirde olmaz", SurveyCommands.CheckStart(_definition, world, Player, ForeignCity) == SurveyBlock.NotOwnCity
                && SurveyCommands.CheckStart(_definition, world, Player, -1) == SurveyBlock.NotOwnCity);

            world.Money[Player] = OrderCosts.SurveyMoneyMilli(_definition, world, City) - 1;
            _check("arama: para yetmezse başlamaz", SurveyCommands.CheckStart(_definition, world, Player, City) == SurveyBlock.NoMoney
                && !SurveyCommands.TryStart(_definition, world, Player, City)
                && world.CitySurveyDays[City] == 0
                && world.Money[Player] == OrderCosts.SurveyMoneyMilli(_definition, world, City) - 1);
        }

        private static void FullCityIsRejected()
        {
            WorldState world = NewWorld();
            int max = _definition.Balance.MaxCityDeposits;
            world.CityDeposits[City] |= 1L << _definition.BuildingIndex("farm");
            int added = 0;
            for (int building = 0; building < _definition.BuildingCount && added < max; building++)
            {
                if (FacilityCommands.IsExtraction(_definition, building) && !_definition.BuildingEveryCity[building])
                {
                    _check("arama: " + added + " kaynaklı şehirde olur", SurveyCommands.CheckStart(_definition, world, Player, City) == SurveyBlock.None);
                    world.CityDeposits[City] |= 1L << building;
                    added++;
                }
            }

            _check("arama: kaynak sınırı dolu şehirde olmaz", added == max && SurveyCommands.CheckStart(_definition, world, Player, City) == SurveyBlock.CityFull);
        }

        private static WorldState NewWorld()
        {
            var world = new WorldState(2, 3, 3, _definition.ResourceCount);
            world.CityOwner[ForeignCity] = Other;
            world.Money[Player] = OrderCosts.SurveyMoneyMilli(_definition, world, City) * 3;
            CityOwnership.RebuildCountryLists(world);
            return world;
        }
    }
}
