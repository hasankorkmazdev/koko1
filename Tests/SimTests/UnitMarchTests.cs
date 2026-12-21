using System;
using System.Collections.Generic;
using System.Linq;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Birlikleri bir şehre gönderme ve günlük ilerleme: docs/MILITARY.md 7.
    public static class UnitMarchTests
    {
        private const int Player = 0;
        private const int Other = 1;

        // Başkentten Uzak'a iki yol vardır: Orta üzerinden 200 km, Dolambaç üzerinden 240 km. Ada'ya yalnızca Yabancı'dan geçilir.
        private const int Capital = 0;
        private const int Middle = 1;
        private const int Far = 2;
        private const int Detour = 3;
        private const int Foreign = 4;
        private const int Island = 5;

        private const int Infantry = 0;
        private const int Tanks = 1;

        private static EconomyDefinition _economy;
        private static MilitaryDefinition _military;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition economy)
        {
            _check = check;
            _economy = economy;
            _military = UnitTests.SmallDefinition(economy);

            ShortestRoadIsFound();
            BadTargetsAreRejected();
            SlowestUnitSetsThePace();
            UnitsWalkDayByDay();
            TrainingUnitsStay();
            OrderCanChangeOnTheRoad();
            LostCityChangesTheRoad();
            ChecksumSeesTheMarch();
        }

        private static void ShortestRoadIsFound()
        {
            WorldState world = NewWorld();
            _check("yürüyüş: km olarak kısa yol seçilir", UnitRoutes.Find(world, Player, Capital, Far).SequenceEqual(new[] { Capital, Middle, Far }));
            _check("yürüyüş: yolun uzunluğu toplanır", UnitRoutes.WalkKm(world, Player, new[] { Capital, Detour, Far }) == 240);
            _check("yürüyüş: yabancı şehirden geçilmez", UnitRoutes.Find(world, Player, Capital, Island) == null);

            world.CityOwner[Middle] = Other;
            CityOwnership.RebuildCountryLists(world);
            _check("yürüyüş: kapalı şehrin çevresinden dolaşılır", UnitRoutes.Find(world, Player, Capital, Far).SequenceEqual(new[] { Capital, Detour, Far }));
        }

        private static void BadTargetsAreRejected()
        {
            WorldState world = NewWorld();
            List<MilitaryUnit> units = Add(world, Infantry, Capital, 1);
            _check("yürüyüş: yabancı şehre gidilmez", Block(world, units, Foreign) == MarchBlock.NoEntry && Block(world, units, world.CityCount) == MarchBlock.NoEntry);
            _check("yürüyüş: bulunduğu şehre gidilmez", Block(world, units, Capital) == MarchBlock.SameCity);
            _check("yürüyüş: kara yolu yoksa gidilmez", Block(world, units, Island) == MarchBlock.NoRoad);
            _check("yürüyüş: birliksiz emir verilmez", Block(world, new List<MilitaryUnit>(), Far) == MarchBlock.NoUnits);
            units.AddRange(Add(world, Infantry, Middle, 1));
            _check("yürüyüş: ayrı şehirlerdeki birliklere tek emir verilmez", Block(world, units, Far) == MarchBlock.NotTogether);
            _check("yürüyüş: geçersiz emir bir şey değiştirmez", !Start(world, units, Far) && world.CountryMarches[Player].Count == 0 && units[0].March == null);
        }

        private static void SlowestUnitSetsThePace()
        {
            WorldState world = NewWorld();
            List<MilitaryUnit> tanks = Add(world, Tanks, Capital, 1);
            MarchPlan fast = UnitMarchCommands.Plan(_military, world, Player, tanks, Far);
            _check("yürüyüş: süre yukarı yuvarlanır", fast.Km == 200 && fast.KmPerDay == 60 && fast.Days == 4);

            tanks.AddRange(Add(world, Infantry, Capital, 1));
            MarchPlan slow = UnitMarchCommands.Plan(_military, world, Player, tanks, Far);
            _check("yürüyüş: en yavaş birliğin hızıyla gidilir", slow.KmPerDay == 30 && slow.Days == 7 && slow.Units.Count == 2);
        }

        private static void UnitsWalkDayByDay()
        {
            WorldState world = NewWorld();
            List<MilitaryUnit> units = Add(world, Infantry, Capital, 2);
            Add(world, Infantry, Capital, 1);
            _check("yürüyüş: emir verilir", Start(world, units, Far) && world.CountryMarches[Player].Count == 1);
            UnitMarch march = units[0].March;
            _check("yürüyüş: birlikte gidenler tek gruptur", march != null && units[1].March == march && march.Target == Far);
            _check("yürüyüş: yürüyen birlik şehrin kutusundan düşer", UnitPlaces.Of(world, Player).Single().Count == 1);

            Days(world, 3);
            _check("yürüyüş: her gün hızı kadar ilerler", march.Leg == 0 && march.LegKm == 90 && units[0].City == Capital);
            _check("yürüyüş: kalan gün sayılır", UnitMarchCommands.DaysLeft(world, Player, march) == 4);
            Days(world, 1);
            _check("yürüyüş: şehri geçince artan yol sayılır", march.Leg == 1 && march.LegKm == 20 && units[0].City == Middle);
            Days(world, 2);
            _check("yürüyüş: son gün gelmeden varılmaz", units[0].March == march);
            Days(world, 1);
            _check("yürüyüş: hepsi birlikte varır", units.All(unit => unit.March == null && unit.City == Far) && world.CountryMarches[Player].Count == 0);
            _check("yürüyüş: emir verilmeyen birlik yerinde kalır", world.CountryUnits[Player][2].City == Capital);
        }

        private static void TrainingUnitsStay()
        {
            WorldState world = NewWorld();
            List<MilitaryUnit> units = Add(world, Infantry, Capital, 2);
            units[1].TrainingDays = 2;
            MarchPlan plan = UnitMarchCommands.Plan(_military, world, Player, units, Far);
            _check("yürüyüş: eğitimdeki birlik yola çıkanlara girmez", plan.Block == MarchBlock.None && plan.Units.Single() == units[0] && plan.InTraining == 1);
            Start(world, units, Far);
            _check("yürüyüş: eğitimdeki birlik yerinde kalır", units[0].March != null && units[1].March == null);

            units.RemoveAt(0);
            _check("yürüyüş: hepsi eğitimdeyse emir verilmez", Block(world, units, Far) == MarchBlock.InTraining);
        }

        private static void OrderCanChangeOnTheRoad()
        {
            WorldState world = NewWorld();
            List<MilitaryUnit> units = Add(world, Infantry, Capital, 2);
            Start(world, units, Far);
            MarchPlan cancel = UnitMarchCommands.Plan(_military, world, Player, units, Capital);
            _check("yürüyüş: ilerlemeden dönüş yol almaz", cancel.Block == MarchBlock.None && cancel.Km == 0 && cancel.Days == 0);

            Days(world, 2);
            UnitMarch first = units[0].March;
            var single = new List<MilitaryUnit> { units[0] };
            MarchPlan back = UnitMarchCommands.Plan(_military, world, Player, single, Detour);
            _check("yürüyüş: geri dönmek kısaysa geri dönülür", back.Km == 60 + 90 && back.LegKm == 40 && back.Route.SequenceEqual(new[] { Middle, Capital, Detour }));
            Start(world, single, Detour);
            _check("yürüyüş: ayrılan birlik eski gruptan çıkar", units[0].March != first && first.Units.Single() == units[1] && world.CountryMarches[Player].Count == 2);

            Days(world, 2);
            _check("yürüyüş: dönen birlik geldiği şehre varır", units[0].City == Capital && units[0].March.Leg == 1 && units[0].March.LegKm == 0);
            MarchPlan on = UnitMarchCommands.Plan(_military, world, Player, new List<MilitaryUnit> { units[1] }, Far);
            _check("yürüyüş: ileri gitmek kısaysa yola devam edilir", on.LegKm == 20 && on.Km == 80 && on.Route.SequenceEqual(new[] { Middle, Far }));

            Days(world, 3);
            _check("yürüyüş: iki grup kendi hedefine varır", units[0].City == Detour && units[1].City == Far && units.All(unit => unit.March == null));
        }

        private static void LostCityChangesTheRoad()
        {
            WorldState world = NewWorld();
            List<MilitaryUnit> units = Add(world, Infantry, Capital, 1);
            Start(world, units, Far);
            Days(world, 1);
            Lose(world, Middle);
            Days(world, 1);
            _check("yürüyüş: yol kapanınca başka yol bulunur", units[0].March.Target == Far && units[0].March.Route.Contains(Detour) && units[0].City == Capital);

            Lose(world, Far);
            Days(world, 1);
            _check("yürüyüş: hedef elden çıkınca geri dönülür", units[0].March == null && units[0].City == Capital);

            world = NewWorld();
            units = Add(world, Infantry, Detour, 1);
            Start(world, units, Far);
            Days(world, 1);
            Lose(world, Far);
            Lose(world, Detour);
            Days(world, 1);
            _check("yürüyüş: gidecek yol kalmayınca yürüyüş biter", units[0].March == null && world.CountryMarches[Player].Count == 0);
            Days(world, 1);
            _check("yürüyüş: yolu kalmayan birlik başkente çekilir", units[0].City == Capital);
        }

        private static void ChecksumSeesTheMarch()
        {
            WorldState world = NewWorld();
            List<MilitaryUnit> units = Add(world, Infantry, Capital, 1);
            ulong standing = world.Checksum();
            Start(world, units, Far);
            ulong started = world.Checksum();
            units[0].March.LegKm++;
            _check("yürüyüş: durum özetine girer", started != standing && world.Checksum() != started);
        }

        private static MarchBlock Block(WorldState world, List<MilitaryUnit> units, int target)
        {
            return UnitMarchCommands.Plan(_military, world, Player, units, target).Block;
        }

        private static bool Start(WorldState world, List<MilitaryUnit> units, int target)
        {
            return UnitMarchCommands.TryStart(_military, world, Player, units, target);
        }

        private static void Days(WorldState world, int days)
        {
            for (int day = 0; day < days; day++)
            {
                UnitCommands.AdvanceDay(_military, world);
            }
        }

        private static void Lose(WorldState world, int city)
        {
            world.CityOwner[city] = Other;
            CityOwnership.RebuildCountryLists(world);
        }

        private static List<MilitaryUnit> Add(WorldState world, int template, int city, int count)
        {
            for (int i = 0; i < count; i++)
            {
                UnitCommands.AddReady(_military, world, Player, template, city);
            }

            return world.CountryUnits[Player].GetRange(world.CountryUnits[Player].Count - count, count);
        }

        private static WorldState NewWorld()
        {
            var world = new WorldState(2, 6, 0, _economy.ResourceCount);
            world.CityOwner[Foreign] = Other;
            world.CountryCapital[Player] = Capital;
            world.CountryCapital[Other] = Foreign;
            CityOwnership.RebuildCountryLists(world);
            world.CountryTemplates[Player].Add(new UnitTemplate { Name = "Piyade", Icon = "infantry", Color = "#6F7A45", Counts = new[] { 100, 0 } });
            world.CountryTemplates[Player].Add(new UnitTemplate { Name = "Tank", Icon = "tank", Color = "#6F7A45", Counts = new[] { 0, 10 } });

            int[][] roads =
            {
                new[] { Capital, Middle, 100 },
                new[] { Middle, Far, 100 },
                new[] { Capital, Detour, 90 },
                new[] { Detour, Far, 150 },
                new[] { Far, Foreign, 10 },
                new[] { Foreign, Island, 10 }
            };
            var start = new List<int>();
            var neighbors = new List<int>();
            var km = new List<int>();
            for (int city = 0; city < world.CityCount; city++)
            {
                start.Add(neighbors.Count);
                foreach (int[] road in roads.Where(road => road[0] == city || road[1] == city))
                {
                    neighbors.Add(road[0] == city ? road[1] : road[0]);
                    km.Add(road[2]);
                }
            }

            start.Add(neighbors.Count);
            CityOwnership.SetCityNeighbors(world, start.ToArray(), neighbors.ToArray(), km.ToArray());
            return world;
        }
    }
}
