namespace GeoWar.Simulation
{
    // Savaş ilanı. Kurallar docs/WAR.md 2'dedir: ilişki durumu ve puanı aranmaz, karşı tarafın onayı gerekmez.
    public static class WarCommands
    {
        // Kendine, zaten savaştığı ülkeye ve şehri olmayan ülkeye savaş ilan edilmez. Boş isyancı devlet yerinin de şehri yoktur.
        public static bool CanDeclare(WorldState world, int attacker, int target)
        {
            return attacker != target
                && !world.CountryAtWar[attacker * world.CountryCount + target]
                && CountryReport.CityCount(world, target) > 0;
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
