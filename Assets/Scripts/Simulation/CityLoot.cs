using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Şehirle birlikte stoktan giden mallar: docs/WAR.md 10.6 ve docs/DIPLOMACY.md 4.3.
    public static class CityLoot
    {
        private const int Permille = EconomyDefinition.Permille;
        private const long Million = EconomyDefinition.Million;

        // Şehirler el değiştirmeden önce çağrılır. Her kaynakta şehirlerin üretimdeki payı stoktan düşer, keptPermille kadarı yeni sahibine geçer, kalanı yok olur.
        // lootMilli verilirse geçen miktarlar ona eklenir.
        public static void Take(EconomyDefinition definition, WorldState world, int from, int to, ICollection<int> cities, int keptPermille, long[] lootMilli = null)
        {
            long[] shares = ProductionReport.SharesPerMillion(definition, world, from, cities);
            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                int index = from * world.ResourceCount + resource;
                long taken = PerMillion(world.Stock[index], shares[resource]);
                if (taken <= 0)
                {
                    continue;
                }

                long kept = taken * keptPermille / Permille;
                world.Stock[index] -= taken;
                world.Stock[to * world.ResourceCount + resource] += kept;
                if (lootMilli != null)
                {
                    lootMilli[resource] += kept;
                }
            }
        }

        // Büyük stokta çarpım taşmasın diye bölüm ve kalan ayrı çarpılır.
        private static long PerMillion(long amount, long share)
        {
            return amount / Million * share + amount % Million * share / Million;
        }
    }
}
