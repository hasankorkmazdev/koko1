using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Tüketimin bir kısmı ve nereye gittiği. Use, kaynak sayısından küçükse o kaynağın üretimidir.
    public struct ResourceUse
    {
        public int Use;
        public long AmountMilli;
    }

    // Son biten günde kaynağın nereye gittiği: kaynak penceresinin "Nereye gidiyor" bölümü.
    // Kullanımlar: her kaynağın üretimi (o kaynağı yapan tesislerin girdisi), ardından aşağıdaki özel kullanımlar.
    public static class ResourceUses
    {
        public const int EnergyPlants = 0;
        public const int People = 1;
        public const int Army = 2;
        public const int Upkeep = 3;
        private const int SpecialCount = 4;

        private static readonly Comparison<ResourceUse> LargestFirst = CompareUses;

        public static int Count(int resourceCount)
        {
            return resourceCount + SpecialCount;
        }

        // Özel kullanımın dizideki yeri.
        public static int Special(WorldState world, int use)
        {
            return world.ResourceCount + use;
        }

        public static bool IsProduction(WorldState world, int use)
        {
            return use < world.ResourceCount;
        }

        // Stok dizisindeki yeri index olan kaynağın bu kullanıma giden miktarını yazar.
        public static void Add(WorldState world, int index, int use, long amountMilli)
        {
            world.DailyUsed[index * world.UseCount + use] += amountMilli;
        }

        // Kaynağın kullanımları, en büyükten başlayarak; boş olanlar yazılmaz.
        public static void Collect(WorldState world, int country, int resource, List<ResourceUse> uses)
        {
            uses.Clear();
            int start = (country * world.ResourceCount + resource) * world.UseCount;
            for (int use = 0; use < world.UseCount; use++)
            {
                long amount = world.DailyUsed[start + use];
                if (amount > 0)
                {
                    uses.Add(new ResourceUse { Use = use, AmountMilli = amount });
                }
            }

            uses.Sort(LargestFirst);
        }

        private static int CompareUses(ResourceUse a, ResourceUse b)
        {
            int byAmount = b.AmountMilli.CompareTo(a.AmountMilli);
            return byAmount != 0 ? byAmount : a.Use.CompareTo(b.Use);
        }
    }
}
