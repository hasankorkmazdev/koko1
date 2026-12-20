using System;

namespace GeoWar.Simulation
{
    // Şehirlerin garnizonu: docs/MILITARY.md 8. Ülkenin garnizon şemasından gelir, ekipmanı tam sayılır.
    // Savaşta erir, savaş bitince her gün dolar. Skoru kalan oranı kadardır.
    public static class CityGarrisons
    {
        private const int Full = (int)EconomyDefinition.Million;

        // Garnizon şeması olmayan ülkede null.
        public static UnitTemplate TemplateOf(WorldState world, int country)
        {
            foreach (UnitTemplate template in world.CountryTemplates[country])
            {
                if (template.IsGarrison)
                {
                    return template;
                }
            }

            return null;
        }

        // Şehirdeki garnizonun bugünkü skorları ve savaştaki günlük mühimmatı.
        public static UnitStats StatsOf(MilitaryDefinition military, WorldState world, int city, ArmySupply supply)
        {
            UnitTemplate template = TemplateOf(world, world.CityOwner[city]);
            if (template == null)
            {
                return new UnitStats();
            }

            UnitStats stats = military.StatsOf(template.Counts, supply);
            long left = world.CityGarrisonPerMillion[city];
            stats.AttackMilli = stats.AttackMilli * left / Full;
            stats.DefenseMilli = stats.DefenseMilli * left / Full;
            stats.EnduranceMilli = stats.EnduranceMilli * left / Full;
            stats.AmmoMilli = stats.AmmoMilli * left / Full;
            return stats;
        }

        // Savaş olmayan şehirlerde her gün dolar.
        public static void AdvanceDay(MilitaryDefinition military, WorldState world)
        {
            int step = Full / EconomyDefinition.Permille * military.Battle.RestPermillePerDay;
            for (int city = 0; city < world.CityCount; city++)
            {
                if (world.CityGarrisonPerMillion[city] < Full && CityBattles.At(world, city) == null)
                {
                    world.CityGarrisonPerMillion[city] = Math.Min(Full, world.CityGarrisonPerMillion[city] + step);
                }
            }
        }
    }
}
