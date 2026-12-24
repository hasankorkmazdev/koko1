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
    // Seviye ülke geneli tektir; geliştirmesi GridUpgrades sınıfındadır.
    public static class EnergyCommands
    {
        public const int FirstGridLevel = 1;

        private const int Permille = EconomyDefinition.Permille;

        // Seviyeyi hemen yazar; süren geliştirme varsa biter.
        public static void SetGridLevel(EconomyDefinition definition, WorldState world, int country, int level)
        {
            int index = level - FirstGridLevel;
            world.GridLevel[country] = level;
            world.GridCapacityMilli[country] = definition.GridCapacityMilli[index];
            world.GridLossPermille[country] = definition.GridLossPermille[index];
            GridUpgrades.Clear(world, country);
        }

        public static bool IsGridAtMax(EconomyDefinition definition, WorldState world, int country)
        {
            return world.GridLevel[country] >= definition.GridLevelCount;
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
