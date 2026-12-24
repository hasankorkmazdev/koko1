using System;

namespace GeoWar.Simulation
{
    // Ülkenin ekonomik indexi: docs/ECONOMY.md 5. Kaynaklar taban fiyatla sayılır; pazar oynayınca sıralama değişmez.
    public static class EconomicIndex
    {
        public const int NoRank = -1;

        private const long DaysPerYear = 365;
        private const long OneUnit = EconomyDefinition.MilliPerUnit;
        private const long Permille = EconomyDefinition.Permille;

        // Ülkenin günlük hesabının sonunda çağrılır: o günün üretim değerini ortalamaya katar.
        public static void AddDay(EconomyDefinition definition, WorldState world, int country)
        {
            // Oyunun ilk günlerinde ortalama yalnızca geçen günlere bölünür.
            int days = Math.Min(world.Day + 1, definition.Balance.IndexAverageDays);
            long today = DailyValueMilli(definition, world, country);
            world.CountryAverageValueMilli[country] += (today - world.CountryAverageValueMilli[country]) / days;
        }

        public static long OfMilli(EconomyDefinition definition, WorldState world, int country)
        {
            return (world.CountryAverageValueMilli[country] + world.CountryTaxIncomeMilli[country]) * DaysPerYear
                + FacilitiesMilli(definition, world, country)
                + GridMilli(definition, world, country)
                + GoodsMilli(definition, world, country)
                + world.Money[country];
        }

        // En yüksek index 0. sıradadır; eşitlikte önceki ülke öndedir. Şehri kalmayan ülke sıraya girmez. Sıralanan ülke sayısını döndürür.
        public static int Rank(EconomyDefinition definition, WorldState world, long[] values, int[] ranks)
        {
            int count = 0;
            for (int country = 0; country < world.CountryCount; country++)
            {
                bool isAlive = CountryReport.CityCount(world, country) > 0;
                ranks[country] = isAlive ? 0 : NoRank;
                values[country] = isAlive ? OfMilli(definition, world, country) : 0;
                count += isAlive ? 1 : 0;
            }

            for (int country = 0; country < world.CountryCount; country++)
            {
                for (int other = 0; other < country; other++)
                {
                    if (ranks[country] != NoRank && ranks[other] != NoRank)
                    {
                        ranks[values[country] > values[other] ? other : country]++;
                    }
                }
            }

            return count;
        }

        // Üretilen mal ve halka ulaşan elektrik eksi tesislerin harcadığı. Fabrikanın elektriği ürettiği malın içindedir, ayrıca sayılmaz.
        private static long DailyValueMilli(EconomyDefinition definition, WorldState world, int country)
        {
            long peopleEnergy = world.EnergyPeopleDemandMilli[country] * world.EnergyPeoplePermille[country] / Permille;
            long value = peopleEnergy * definition.Balance.IndexEnergyPrice;
            int people = ResourceUses.Special(world, ResourceUses.People);
            int army = ResourceUses.Special(world, ResourceUses.Army);
            int stockBase = country * world.ResourceCount;
            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                int index = stockBase + resource;
                long amount = world.DailyProduced[index];
                for (int use = 0; use < world.UseCount; use++)
                {
                    if (use != people && use != army)
                    {
                        amount -= world.DailyUsed[index * world.UseCount + use];
                    }
                }

                value += ValueMilli(definition, resource, amount);
            }

            return value;
        }

        // Kurulum ve geliştirmelerin bedeli; süren geliştirme de ödendiği için sayılır.
        private static long FacilitiesMilli(EconomyDefinition definition, WorldState world, int country)
        {
            long total = 0;
            for (int i = world.CountryFacilityStart[country]; i < world.CountryFacilityStart[country + 1]; i++)
            {
                int slot = world.CountrySlots[i];
                int building = world.FacilityBuilding[slot];
                if (building == WorldState.NoBuilding)
                {
                    continue;
                }

                int city = world.FacilityCity[slot];
                int paidUpgrades = world.FacilityLevel[slot] - 1 + (FacilityCommands.IsUpgrading(world, slot) ? 1 : 0);
                total += OrderCosts.BuildMoneyMilli(definition, world, city, building);
                for (int level = 1; level <= paidUpgrades; level++)
                {
                    total += OrderCosts.UpgradeMoneyMilli(definition, world, city, building, level);
                }

                for (int material = definition.BuildingMaterialStart[building]; material < definition.BuildingMaterialStart[building + 1]; material++)
                {
                    long amount = OrderCosts.BuildMaterialMilli(definition, world, city, material);
                    for (int level = 1; level <= paidUpgrades; level++)
                    {
                        amount += OrderCosts.UpgradeMaterialMilli(definition, world, city, material, level);
                    }

                    total += ValueMilli(definition, definition.BuildingMaterialResource[material], amount);
                }
            }

            return total;
        }

        // Şebekenin bedeli şehir başınadır; süren işin ödenmiş şehirleri de sayılır.
        private static long GridMilli(EconomyDefinition definition, WorldState world, int country)
        {
            long total = 0;
            int cities = CountryReport.CityCount(world, country);
            for (int index = EnergyCommands.FirstGridLevel; index < world.GridLevel[country]; index++)
            {
                total += GridCityMilli(definition, world, country, index) * cities;
            }

            return GridUpgrades.IsRunning(world, country)
                ? total + GridCityMilli(definition, world, country, world.GridLevel[country]) * world.GridWorkPaidCities[country]
                : total;
        }

        private static long GridCityMilli(EconomyDefinition definition, WorldState world, int country, int index)
        {
            long total = OrderCosts.GridMoneyMilli(definition, world, country, index);
            for (int material = definition.GridMaterialStart[index]; material < definition.GridMaterialStart[index + 1]; material++)
            {
                total += ValueMilli(definition, definition.GridMaterialResource[material], OrderCosts.GridMaterialMilli(definition, world, country, material));
            }

            return total;
        }

        // Stok, pazardaki ve yoldaki mallar. Askeri ürünler askeri indexin işidir.
        private static long GoodsMilli(EconomyDefinition definition, WorldState world, int country)
        {
            long total = 0;
            int stockBase = country * world.ResourceCount;
            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                if (!definition.IsDefenseProduct(resource))
                {
                    int index = stockBase + resource;
                    total += ValueMilli(definition, resource, world.Stock[index] + world.OfferMilli[index] + world.InTransitMilli[index]);
                }
            }

            return total;
        }

        private static long ValueMilli(EconomyDefinition definition, int resource, long amountMilli)
        {
            return amountMilli * definition.BasePriceMilli[resource] / OneUnit;
        }
    }
}
