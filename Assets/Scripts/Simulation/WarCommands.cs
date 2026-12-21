using System;

namespace GeoWar.Simulation
{
    // Savaş ilanı. Kurallar docs/WAR.md 2'dedir: ilişki durumu ve puanı aranmaz, karşı tarafın onayı gerekmez.
    public static class WarCommands
    {
        // Kendine, zaten savaştığı veya ateşkeste olduğu ülkeye ve şehri olmayan ülkeye savaş ilan edilmez. Boş isyancı devlet yerinin de şehri yoktur.
        public static bool CanDeclare(WorldState world, int attacker, int target)
        {
            return attacker != target
                && !world.CountryAtWar[attacker * world.CountryCount + target]
                && TruceDaysLeft(world, attacker, target) == 0
                && CountryReport.CityCount(world, target) > 0;
        }

        // Barıştan sonra yeniden savaş ilan etmek için beklenecek gün.
        public static int TruceDaysLeft(WorldState world, int country, int other)
        {
            return Math.Max(0, world.TruceEndDay[country * world.CountryCount + other] - world.Day);
        }

        public static bool IsAtWar(WorldState world, int country)
        {
            int start = country * world.CountryCount;
            for (int other = 0; other < world.CountryCount; other++)
            {
                if (world.CountryAtWar[start + other])
                {
                    return true;
                }
            }

            return false;
        }

        // Haraçlı barış için beklenecek gün. Savaş yokken de sıfırdır: beklemenin bitip bitmediğini CanOfferPeace söyler.
        public static int PeaceOfferDaysLeft(BalanceData balance, WorldState world, int country, int enemy)
        {
            int pair = country * world.CountryCount + enemy;
            return world.CountryAtWar[pair] ? Math.Max(0, world.WarStartDay[pair] + balance.PeaceOfferWaitDays - world.Day) : 0;
        }

        // Barış ancak savaş başladıktan belli bir süre sonra teklif edilir: docs/DIPLOMACY.md 4.
        public static bool CanOfferPeace(BalanceData balance, WorldState world, int country, int enemy)
        {
            return world.CountryAtWar[country * world.CountryCount + enemy] && PeaceOfferDaysLeft(balance, world, country, enemy) == 0;
        }

        // Savaş iki yönlüdür ve o anda başlar; ülkeler arası ticaret yolları da kapanır.
        public static bool TryDeclare(WorldState world, int attacker, int target)
        {
            if (!CanDeclare(world, attacker, target))
            {
                return false;
            }

            CountryRoutes.SetWar(world, attacker, target, true);
            return true;
        }
    }
}
