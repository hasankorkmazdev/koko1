using System;

namespace GeoWar.Simulation
{
    // Enerji yetmediğinde önce kimin alacağı. Enerji yetiyorsa ikisi de tam alır.
    public enum EnergyPriority : byte
    {
        Equal,
        Factories,
        People
    }

    // Şebeke seviyesi ve enerji dağıtımı: docs/ENERGY.md 6 ve 7.
    // Seviye ülke geneli tektir; yükselince kapasite ve kayıp birlikte değişir.
    public static class EnergyCommands
    {
        public const int FirstGridLevel = 1;

        private const int Permille = EconomyDefinition.Permille;

        public static void SetGridLevel(EconomyDefinition definition, WorldState world, int country, int level)
        {
            int index = level - FirstGridLevel;
            world.GridLevel[country] = level;
            world.GridCapacityMilli[country] = definition.GridCapacityMilli[index];
            world.GridLossPermille[country] = definition.GridLossPermille[index];
        }

        public static bool IsGridAtMax(EconomyDefinition definition, WorldState world, int country)
        {
            return world.GridLevel[country] >= definition.GridLevelCount;
        }

        // Bir sonraki seviyenin bu kaynaktan istediği miktar. Son seviyede sıfırdır.
        public static long UpgradeNeedMilli(EconomyDefinition definition, WorldState world, int country, int resource)
        {
            if (IsGridAtMax(definition, world, country))
            {
                return 0;
            }

            int next = world.GridLevel[country];
            int end = definition.GridMaterialStart[next + 1];
            for (int i = definition.GridMaterialStart[next]; i < end; i++)
            {
                if (definition.GridMaterialResource[i] == resource)
                {
                    return OrderCosts.GridMaterialMilli(definition, world, country, i);
                }
            }

            return 0;
        }

        public static bool CanUpgradeGrid(EconomyDefinition definition, WorldState world, int country)
        {
            if (IsGridAtMax(definition, world, country))
            {
                return false;
            }

            int stockBase = country * world.ResourceCount;
            int next = world.GridLevel[country];
            int end = definition.GridMaterialStart[next + 1];
            for (int i = definition.GridMaterialStart[next]; i < end; i++)
            {
                if (world.Stock[stockBase + definition.GridMaterialResource[i]] < OrderCosts.GridMaterialMilli(definition, world, country, i))
                {
                    return false;
                }
            }

            return true;
        }

        // Malzeme genel stoktan düşer, şebeke hemen gelişir.
        public static bool TryUpgradeGrid(EconomyDefinition definition, WorldState world, int country)
        {
            if (!CanUpgradeGrid(definition, world, country))
            {
                return false;
            }

            int stockBase = country * world.ResourceCount;
            int next = world.GridLevel[country];
            int end = definition.GridMaterialStart[next + 1];
            for (int i = definition.GridMaterialStart[next]; i < end; i++)
            {
                world.Stock[stockBase + definition.GridMaterialResource[i]] -= OrderCosts.GridMaterialMilli(definition, world, country, i);
            }

            SetGridLevel(definition, world, country, next + FirstGridLevel);
            return true;
        }

        // Oranlar hemen yeniden yazılır: ekran yeni dağıtımı aynı anda gösterir, üretim sonraki günden etkilenir.
        public static void SetPriority(WorldState world, int country, EnergyPriority priority)
        {
            world.CountryEnergyPriority[country] = priority;
            ApplyShares(world, country);
        }

        public static void ApplyShares(WorldState world, int country)
        {
            Share(
                world.CountryEnergyPriority[country],
                world.EnergyDeliveredMilli[country],
                world.EnergyPeopleDemandMilli[country],
                world.EnergyFactoryDemandMilli[country],
                out world.EnergyPeoplePermille[country],
                out world.EnergyFactoryPermille[country]);
        }

        public static void Share(EnergyPriority priority, long delivered, long peopleDemand, long factoryDemand, out int peoplePermille, out int factoryPermille)
        {
            switch (priority)
            {
                case EnergyPriority.Factories:
                    factoryPermille = Ratio(delivered, factoryDemand);
                    peoplePermille = Ratio(Math.Max(0, delivered - factoryDemand), peopleDemand);
                    break;

                case EnergyPriority.People:
                    peoplePermille = Ratio(delivered, peopleDemand);
                    factoryPermille = Ratio(Math.Max(0, delivered - peopleDemand), factoryDemand);
                    break;

                default:
                    peoplePermille = Ratio(delivered, peopleDemand + factoryDemand);
                    factoryPermille = peoplePermille;
                    break;
            }
        }

        public static int Ratio(long supply, long demand)
        {
            return demand == 0 ? Permille : (int)Math.Min(Permille, supply * Permille / demand);
        }
    }
}
