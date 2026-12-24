using System;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Savaş ilanı: docs/WAR.md 2. Barış teklifinin beklemesi: docs/DIPLOMACY.md 4.
    public static class WarTests
    {
        private const int Player = 0;
        private const int Target = 1;
        private const int Other = 2;
        private const int Landless = 3;

        private static EconomyDefinition _definition;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition definition)
        {
            _check = check;
            _definition = definition;

            WarStartsForBothSides();
            WarStopsTrade();
            BadDeclarationsAreRejected();
            WarEntersChecksum();
            PeaceWaitsAfterTheWarStarts();
        }

        private static void WarStartsForBothSides()
        {
            WorldState world = MakeWorld();

            _check("savaş ilanı: barıştaki ülkeye edilir", WarCommands.CanDeclare(world, Player, Target) && WarCommands.TryDeclare(world, Player, Target));
            _check("savaş ilanı: iki taraf da savaştadır", AtWar(world, Player, Target) && AtWar(world, Target, Player));
            _check("savaş ilanı: başka ülke karışmaz", !AtWar(world, Player, Other) && !AtWar(world, Target, Other));
        }

        private static void WarStopsTrade()
        {
            WorldState world = MakeWorld();
            CountryRoutes.SetLandNeighbors(world, Player, Target);
            bool openBefore = CountryRoutes.Route(_definition, world, Player, Target) != CountryRoutes.NoRoute;

            WarCommands.TryDeclare(world, Player, Target);

            _check("savaş ilanı: ticaret yolu kapanır", openBefore && CountryRoutes.Route(_definition, world, Player, Target) == CountryRoutes.NoRoute);
            int steel = _definition.ResourceIndex("steel");
            long amount = EconomyDefinition.MilliPerUnit;
            world.OfferMilli[Target * world.ResourceCount + steel] = amount;
            _check("savaş ilanı: alım engelinin sebebi savaştır", MarketCommands.CheckBuy(_definition, world, Player, Target, steel, amount) == TradeBlock.AtWar
                && !MarketCommands.TryBuy(_definition, world, Player, Target, steel, amount));
        }

        private static void BadDeclarationsAreRejected()
        {
            WorldState world = MakeWorld();
            WarCommands.TryDeclare(world, Player, Target);

            _check("savaş ilanı: savaşılan ülkeye yeniden edilmez", !WarCommands.TryDeclare(world, Player, Target) && !WarCommands.TryDeclare(world, Target, Player));
            _check("savaş ilanı: kendine edilmez", !WarCommands.TryDeclare(world, Player, Player) && !AtWar(world, Player, Player));
            _check("savaş ilanı: şehri olmayan ülkeye edilmez", !WarCommands.TryDeclare(world, Player, Landless) && !AtWar(world, Player, Landless));
        }

        private static void WarEntersChecksum()
        {
            WorldState world = MakeWorld();
            ulong before = world.Checksum();
            WarCommands.TryDeclare(world, Player, Target);
            _check("savaş ilanı: durum özetine girer", world.Checksum() != before);
        }

        private static void PeaceWaitsAfterTheWarStarts()
        {
            const int start = 10;
            BalanceData balance = _definition.Balance;
            WorldState world = MakeWorld();
            world.Day = start;
            _check("barış teklifi: savaş yokken edilmez", !WarCommands.CanOfferPeace(balance, world, Player, Target));

            WarCommands.TryDeclare(world, Player, Target);
            _check("barış teklifi: savaşın ilk günü 30 gün beklenir", WarCommands.PeaceOfferDaysLeft(balance, world, Player, Target) == 30 && !WarCommands.CanOfferPeace(balance, world, Player, Target));

            world.Day = start + 29;
            CountryRoutes.SetWar(world, Player, Target, true);
            _check("barış teklifi: 29. gün edilmez, süren savaş baştan sayılmaz", WarCommands.PeaceOfferDaysLeft(balance, world, Target, Player) == 1 && !WarCommands.CanOfferPeace(balance, world, Target, Player));

            world.Day = start + 30;
            _check("barış teklifi: 30. gün iki taraf da edebilir", WarCommands.CanOfferPeace(balance, world, Player, Target) && WarCommands.CanOfferPeace(balance, world, Target, Player));

            PeaceCommands.EndWar(balance, world, Player, Target);
            _check("ateşkes: 30 gün savaş ilan edilmez", WarCommands.TruceDaysLeft(world, Player, Target) == 30 && !WarCommands.TryDeclare(world, Player, Target) && !WarCommands.TryDeclare(world, Target, Player));
            world.Day += 29;
            _check("ateşkes: son günde de sürer, başka ülkeyi etkilemez", !WarCommands.CanDeclare(world, Player, Target) && WarCommands.CanDeclare(world, Player, Other));
            world.Day++;
            WarCommands.TryDeclare(world, Player, Target);
            _check("barış teklifi: yeni savaşta süre baştan başlar", WarCommands.PeaceOfferDaysLeft(balance, world, Player, Target) == 30);
        }

        private static bool AtWar(WorldState world, int a, int b)
        {
            return world.CountryAtWar[a * world.CountryCount + b];
        }

        private static WorldState MakeWorld()
        {
            return WorldGenerator.Create(_definition, new WorldGeneratorSettings { CitiesPerCountry = new[] { 2, 2, 2, 0 }, FacilitiesPerCity = 0, Seed = 3 });
        }
    }
}
