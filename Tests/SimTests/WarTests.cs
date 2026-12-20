using System;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Savaş ilanı: docs/WAR.md 2.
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
