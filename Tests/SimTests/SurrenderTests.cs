using System;
using System.Collections.Generic;
using System.Linq;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Koşulsuz teslimiyet: docs/DIPLOMACY.md 4.3.
    public static class SurrenderTests
    {
        private const int Player = 0;
        private const int Enemy = 1;

        // Komşuluk: Home - Border - Middle - Back; Side yalnızca Border'a komşudur, Island'a karadan ulaşılmaz.
        // Border düşmanın başkentidir ve nüfusunun %60'ını taşır.
        private const int Home = 0;
        private const int Border = 1;
        private const int Middle = 2;
        private const int Back = 3;
        private const int Side = 4;
        private const int Island = 5;
        private const int OtherCity = 6;
        private const long Million = EconomyDefinition.Million;
        private const long Unit = EconomyDefinition.MilliPerUnit;

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;

            SurrenderNeedsEightyPoints();
            CitiesMustTouchOwnLand();
            DroppedLinkDropsTheRest();
            ChosenCitiesAreAnnexed();
            UnchosenCitiesAreGivenBack();
            WholeCountryEnds();
            StockFollowsTheChosenCities();
            BadSelectionsAreRejected();
            UnhappyCitiesMayRebel();
        }

        // Ekran, alınınca isyan edebilecek şehirleri sayar: devirde memnuniyet %30'a iner, isyan eşiği %20'dir.
        private static void UnhappyCitiesMayRebel()
        {
            WorldState world = NewWorld();
            BalanceData balance = _definition.Balance;
            world.Satisfaction[Middle] = balance.RebellionThresholdPermille - 1;
            world.Satisfaction[Back] = balance.RebellionThresholdPermille;
            world.Satisfaction[Side] = EconomyDefinition.Permille;
            _check("teslimiyet: yalnızca isyan eşiğinin altındaki şehir isyan edebilir", SurrenderCommands.IsRestless(balance, world, Middle)
                && !SurrenderCommands.IsRestless(balance, world, Back) && !SurrenderCommands.IsRestless(balance, world, Side));
        }

        private static void SurrenderNeedsEightyPoints()
        {
            WorldState world = NewWorld();
            _check("teslimiyet: düşük puanda istenmez", !SurrenderCommands.CanDemand(_definition.Balance, world, Player, Enemy));
            Win(world);
            _check("teslimiyet: 80 puanda ilk gün de istenir", world.Day == 0 && SurrenderCommands.CanDemand(_definition.Balance, world, Player, Enemy));
            _check("teslimiyet: yenilen isteyemez", !SurrenderCommands.CanDemand(_definition.Balance, world, Enemy, Player));
        }

        private static void CitiesMustTouchOwnLand()
        {
            WorldState world = NewWorld();
            Win(world);
            bool[] reachable = SurrenderCommands.Reachable(world, Player, Enemy, Select(world, Border));
            _check("teslimiyet: toprağa komşu şehir seçilir, arkasındaki seçilmez", reachable[Middle] && reachable[Side] && !reachable[Back]);
            _check("teslimiyet: karadan ulaşılamayan şehir seçilir", reachable[Island]);
            _check("teslimiyet: başkasının ve kendi şehri masada değildir", !reachable[OtherCity] && !reachable[Home]);
            _check("teslimiyet: seçilen şehrin komşusu da seçilir", SurrenderCommands.Reachable(world, Player, Enemy, Select(world, Border, Middle))[Back]);
        }

        private static void DroppedLinkDropsTheRest()
        {
            WorldState world = NewWorld();
            Win(world);
            bool[] selected = Select(world, Border, Back, Side, Island);
            SurrenderCommands.DropUnreachable(world, Player, Enemy, selected);
            _check("teslimiyet: bağı kopan şehir seçimden düşer", !selected[Back] && selected[Border] && selected[Side] && selected[Island]);

            selected = Select(world, Middle, Back, Side, Island);
            SurrenderCommands.DropUnreachable(world, Player, Enemy, selected);
            _check("teslimiyet: geri verilen şehrin arkası da düşer", !selected[Middle] && !selected[Back] && !selected[Side] && selected[Island]);
        }

        private static void ChosenCitiesAreAnnexed()
        {
            WorldState world = NewWorld();
            Win(world);
            long money = world.Money[Enemy];
            world.CountryUnits[Enemy].Add(new MilitaryUnit { City = Middle, Equipment = new int[0] });
            world.CountryMarches[Enemy].Add(new UnitMarch());
            int version = world.OwnersVersion;

            bool signed = SurrenderCommands.TrySign(_definition, world, Player, Enemy, Select(world, Border, Side));
            _check("teslimiyet: seçilen şehirler geçer, kalanlar ülkede kalır", signed && Owns(world, Player, Border, Side) && Owns(world, Enemy, Middle, Back, Island) && world.OwnersVersion == version + 1);
            _check("teslimiyet: ordu dağılır", world.CountryUnits[Enemy].Count == 0 && world.CountryMarches[Enemy].Count == 0);
            _check("teslimiyet: savaş biter, ateşkes başlar, haraç ödenmez", !WarCommands.IsAtWar(world, Player) && WarCommands.TruceDaysLeft(world, Player, Enemy) == 30 && world.Tributes.Count == 0);
            _check("teslimiyet: ülke hazinesini korur, başkenti taşınır", world.Money[Enemy] == money && world.CountryCapital[Enemy] == Middle && world.FallNews.Count == 0);
            _check("teslimiyet: alınan şehir artık onun toprağı sayılmaz", world.CityLegalOwner[Side] == Player && !world.HomeCities[Enemy * world.CityCount + Side]);
            _check("teslimiyet: alınan şehir savaşla alınmış gibi başlar", world.CityStopDays[Side] == _definition.Balance.HandoverStopDays && world.Satisfaction[Side] <= _definition.Balance.HandoverSatisfactionPermille);
            _check("teslimiyet: küçülen ülke düşmüş sayılmaz", !CountryFalls.HasFallen(_definition.Balance, world, Enemy) && world.CountryLostTo.All(conqueror => conqueror == WorldState.NoCountry));
        }

        private static void UnchosenCitiesAreGivenBack()
        {
            WorldState world = NewWorld();
            Win(world);
            bool signed = SurrenderCommands.TrySign(_definition, world, Player, Enemy, Select(world, Island));
            _check("teslimiyet: seçimi kaldırılan şehir geri verilir", signed && Owns(world, Enemy, Border, Middle, Back, Side) && Owns(world, Player, Home, Island)
                && world.CityLegalOwner[Border] == Enemy && world.HomeCities[Enemy * world.CityCount + Border]);
        }

        private static void WholeCountryEnds()
        {
            WorldState world = NewWorld();
            Win(world);
            world.Money[Player] = 10 * Unit;
            world.Money[Enemy] = 5 * Unit;
            bool signed = SurrenderCommands.TrySign(_definition, world, Player, Enemy, Select(world, Border, Middle, Back, Side, Island));
            _check("teslimiyet: hepsi seçilirse ülke düşer", signed && CountryReport.CityCount(world, Enemy) == 0 && world.FallNews.Single().Cities == 4 && !WarCommands.IsAtWar(world, Player));
            _check("teslimiyet: düşen ülkenin hazinesi geçer", world.Money[Player] == 15 * Unit && world.Money[Enemy] == 0);
        }

        private static void StockFollowsTheChosenCities()
        {
            WorldState world = NewWorld();
            Win(world);
            int recipe = Enumerable.Range(0, _definition.RecipeCount).First(item => _definition.Kinds[item] == RecipeKind.Factory);
            int product = _definition.OutputResource[_definition.OutputStart[recipe]];
            foreach (int city in new[] { Middle, Side })
            {
                int slot = world.CitySlotStart[city];
                world.FacilityBuilding[slot] = _definition.RecipeBuilding[recipe];
                world.FacilityRecipe[slot] = recipe;
                world.FacilityOutputSpeedPermille[slot] = city == Side ? 1000 : 3000;
            }

            Array.Clear(world.Stock, 0, world.Stock.Length);
            world.Stock[Enemy * world.ResourceCount + product] = 400 * Unit;
            SurrenderCommands.TrySign(_definition, world, Player, Enemy, Select(world, Border, Side));
            _check("teslimiyet: stok payı kayıpsız geçer", world.Stock[Enemy * world.ResourceCount + product] == 300 * Unit && world.Stock[Player * world.ResourceCount + product] == 100 * Unit);
        }

        private static void BadSelectionsAreRejected()
        {
            WorldState world = NewWorld();
            _check("teslimiyet: puan yetmezse imzalanmaz", !SurrenderCommands.TrySign(_definition, world, Player, Enemy, Select(world, Border)));
            Win(world);
            ulong before = world.Checksum();
            _check("teslimiyet: boş, bağsız ve başkasına ait seçim reddedilir", !SurrenderCommands.TrySign(_definition, world, Player, Enemy, Select(world))
                && !SurrenderCommands.TrySign(_definition, world, Player, Enemy, Select(world, Border, Back))
                && !SurrenderCommands.TrySign(_definition, world, Player, Enemy, Select(world, Border, OtherCity)));
            _check("teslimiyet: reddedilen seçim durumu değiştirmez", world.Checksum() == before);
        }

        // Başkent ve 25 birlik: 60 + 10 + 25 puan.
        private static void Win(WorldState world)
        {
            CityHandover.TakeOver(_definition, world, Border, Player);
            CityOwnership.Refresh(world);
            WarScore.CountDefeated(world, Player, Enemy, 25);
        }

        private static bool[] Select(WorldState world, params int[] cities)
        {
            return Enumerable.Range(0, world.CityCount).Select(city => Array.IndexOf(cities, city) >= 0).ToArray();
        }

        private static bool Owns(WorldState world, int country, params int[] cities)
        {
            return cities.All(city => world.CityOwner[city] == country);
        }

        private static WorldState NewWorld()
        {
            WorldState world = WorldGenerator.Create(_definition, new WorldGeneratorSettings
            {
                CitiesPerCountry = new[] { 1, 5, 1 },
                CityPopulations = new[] { 10 * Million, 12 * Million, 3 * Million, 2 * Million, 2 * Million, Million, 5 * Million },
                FacilitiesPerCity = 0,
                Seed = 3
            });
            int[][] roads = { new[] { Home, Border }, new[] { Border, Middle }, new[] { Middle, Back }, new[] { Border, Side } };
            var start = new List<int>();
            var neighbors = new List<int>();
            for (int city = 0; city < world.CityCount; city++)
            {
                start.Add(neighbors.Count);
                neighbors.AddRange(roads.Where(road => road.Contains(city)).Select(road => road[0] == city ? road[1] : road[0]));
            }

            start.Add(neighbors.Count);
            CityOwnership.SetCityNeighbors(world, start.ToArray(), neighbors.ToArray(), neighbors.Select(_ => 10).ToArray());
            WarCommands.TryDeclare(world, Player, Enemy);
            return world;
        }
    }
}
