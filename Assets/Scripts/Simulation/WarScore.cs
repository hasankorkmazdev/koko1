using System;

namespace GeoWar.Simulation
{
    // Savaş puanı: docs/WAR.md 11. Şehir puanı haritadan okunur, yenilen birlikler savaş boyunca sayılır.
    public static class WarScore
    {
        public const int Max = 100;

        // Ülkenin düşmanına karşı puanı, -100 ile +100 arasında. Savaş yoksa 0.
        public static int Of(BalanceData balance, WorldState world, int country, int enemy)
        {
            if (!world.CountryAtWar[country * world.CountryCount + enemy])
            {
                return 0;
            }

            int ahead = PointsOf(balance, world, country, enemy) - PointsOf(balance, world, enemy, country);
            return Math.Max(-Max, Math.Min(Max, ahead));
        }

        // Elde tutulan şehirlerin, düşmanın savaştan önceki nüfusundaki payı.
        public static int CityPoints(WorldState world, int country, int enemy)
        {
            long held = 0;
            long all = 0;
            for (int city = 0; city < world.CityCount; city++)
            {
                if (world.CityLegalOwner[city] != enemy)
                {
                    continue;
                }

                all += world.Population[city];
                held += world.CityOwner[city] == country ? world.Population[city] : 0;
            }

            return all > 0 ? (int)(held * Max / all) : 0;
        }

        public static int UnitPoints(BalanceData balance, WorldState world, int country, int enemy)
        {
            return Math.Min(balance.WarUnitPointsMax, world.WarUnitsDefeated[country * world.CountryCount + enemy] * balance.WarPointsPerUnit);
        }

        public static int CapitalPoints(BalanceData balance, WorldState world, int country, int enemy)
        {
            int capital = world.WarCapital[enemy * world.CountryCount + country];
            return capital != WorldState.NoCity && world.CityOwner[capital] == country ? balance.WarCapitalPoints : 0;
        }

        // Savaş başlarken çağrılır: önceki savaşın birlikleri sayılmaz.
        public static void Reset(WorldState world, int a, int b)
        {
            int pair = a * world.CountryCount + b;
            int reverse = b * world.CountryCount + a;
            world.WarUnitsDefeated[pair] = 0;
            world.WarUnitsDefeated[reverse] = 0;
            world.WarCapital[pair] = world.CountryCapital[a];
            world.WarCapital[reverse] = world.CountryCapital[b];
        }

        // Yenilen veya geri çekilen birlikler; garnizon birlik sayılmaz.
        public static void CountDefeated(WorldState world, int winner, int loser, int units)
        {
            world.WarUnitsDefeated[winner * world.CountryCount + loser] += units;
        }

        private static int PointsOf(BalanceData balance, WorldState world, int country, int enemy)
        {
            return CityPoints(world, country, enemy) + UnitPoints(balance, world, country, enemy) + CapitalPoints(balance, world, country, enemy);
        }
    }
}
