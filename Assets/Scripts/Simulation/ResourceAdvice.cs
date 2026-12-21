using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    public enum AdviceKind : byte
    {
        Energy,
        Stopped,
        Upgrade,
        Build,
        Market
    }

    // Kaynağı artırmanın bir yolu. Kazanç, son biten günün koşullarıyla günlük net artıştır.
    public sealed class Advice
    {
        public AdviceKind Kind;

        // Günlük net artış; pazar önerisinde başka ülkelerin toplam teklifi.
        public long GainMilli;

        // İlgili tesis sayısı.
        public int Count;
        public int City = WorldState.NoCity;
        public int Slot = ResourceAdvice.NoSlot;
        public int Building = WorldState.NoBuilding;
        public int Recipe = WorldState.NoRecipe;

        // Tesisleri durduran eksik kaynak.
        public int Missing = ResourceAdvice.NoResource;

        // Yükseltme ve kurulumda para, pazarda bir birimin yol ücretiyle fiyatı.
        public long CostMilli;
        public int Seller = WorldState.NoCountry;

        // Pazardan alınanın kaç günde geldiği.
        public int Days;
    }

    // Kaynak penceresinin "Ne yapabilirsin" bölümü: docs/TECH_PLAN.md 5.3.6. Önce eldeki tesisler düzeltilir, sonra yenisi kurulur, en son pazara bakılır.
    // Pencere açıkken gün başına bir kez okunur; hesap döngüsünde çağrılmaz.
    public static class ResourceAdvice
    {
        public const int NoSlot = -1;
        public const int NoResource = -1;

        // Pazar dışındaki öneri sayısı; pazar her zaman en sona eklenir.
        public const int MaxFixes = 3;

        private const int Permille = EconomyDefinition.Permille;
        private const int FirstLevel = 1;

        public static void Collect(EconomyDefinition definition, WorldState world, int country, int resource, List<Advice> advice)
        {
            advice.Clear();
            AddEnergy(definition, world, country, resource, advice);
            AddStopped(definition, world, country, resource, advice);
            AddUpgrade(definition, world, country, resource, advice);
            AddBuild(definition, world, country, resource, advice);
            if (advice.Count > MaxFixes)
            {
                advice.RemoveRange(MaxFixes, advice.Count - MaxFixes);
            }

            AddMarket(definition, world, country, resource, advice);
        }

        // Fabrikalar enerji eksiği kadar yavaş çalışır. Kaynağı kullanan fabrikalar da hızlanacağı için yalnızca net artış varsa önerilir.
        private static void AddEnergy(EconomyDefinition definition, WorldState world, int country, int resource, List<Advice> advice)
        {
            int ratio = world.EnergyFactoryPermille[country];
            if (ratio >= Permille)
            {
                return;
            }

            long gain = 0;
            int count = 0;
            int end = world.CountryFacilityStart[country + 1];
            for (int i = world.CountryFacilityStart[country]; i < end; i++)
            {
                int slot = world.CountrySlots[i];
                int recipe = world.FacilityRecipe[slot];
                if (!IsRunning(world, slot) || definition.Kinds[recipe] != RecipeKind.Factory)
                {
                    continue;
                }

                int level = world.FacilityLevel[slot];
                long change = NetMilli(definition, world, slot, resource, level, Permille) - NetMilli(definition, world, slot, resource, level, ratio);
                gain += change;
                count += Makes(definition, recipe, resource) ? 1 : 0;
            }

            if (gain > 0 && count > 0)
            {
                advice.Add(new Advice { Kind = AdviceKind.Energy, GainMilli = gain, Count = count });
            }
        }

        // Girdisi veya bakımı eksik olduğu için duran tesisler; eksik kaynağa göre ayrı satırlar, en çok kazandıran önce.
        private static void AddStopped(EconomyDefinition definition, WorldState world, int country, int resource, List<Advice> advice)
        {
            int first = advice.Count;
            int ratio = world.EnergyFactoryPermille[country];
            int end = world.CountryFacilityStart[country + 1];
            for (int i = world.CountryFacilityStart[country]; i < end; i++)
            {
                int slot = world.CountrySlots[i];
                int recipe = world.FacilityRecipe[slot];
                if (recipe == WorldState.NoRecipe || !FacilityCommands.IsInService(world, slot)
                    || world.FacilityAlarm[slot] != WorldState.AlarmActive || !Makes(definition, recipe, resource))
                {
                    continue;
                }

                int missing = world.FacilityMissing[slot];
                Advice row = advice.Find(item => item.Kind == AdviceKind.Stopped && item.Missing == missing);
                if (row == null)
                {
                    row = new Advice { Kind = AdviceKind.Stopped, Missing = missing };
                    advice.Add(row);
                }

                row.Count++;
                row.GainMilli += NetMilli(definition, world, slot, resource, world.FacilityLevel[slot], ratio);
            }

            advice.Sort(first, advice.Count - first, Comparer<Advice>.Create((a, b) => b.GainMilli.CompareTo(a.GainMilli)));
        }

        // Yükseltmeye hazır tesislerden en çok kazandıranı gösterilir; kaç tesisin hazır olduğu da yazılır.
        private static void AddUpgrade(EconomyDefinition definition, WorldState world, int country, int resource, List<Advice> advice)
        {
            int ratio = world.EnergyFactoryPermille[country];
            Advice best = null;
            int end = world.CountryFacilityStart[country + 1];
            for (int i = world.CountryFacilityStart[country]; i < end; i++)
            {
                int slot = world.CountrySlots[i];
                int recipe = world.FacilityRecipe[slot];
                if (!IsRunning(world, slot) || !Makes(definition, recipe, resource) || !FacilityCommands.IsReadyToUpgrade(definition, world, slot))
                {
                    continue;
                }

                int level = world.FacilityLevel[slot];
                long gain = NetMilli(definition, world, slot, resource, level + 1, ratio) - NetMilli(definition, world, slot, resource, level, ratio);
                if (gain <= 0)
                {
                    continue;
                }

                if (best == null)
                {
                    best = new Advice { Kind = AdviceKind.Upgrade };
                }

                best.Count++;
                if (gain > best.GainMilli)
                {
                    int city = world.FacilityCity[slot];
                    int building = world.FacilityBuilding[slot];
                    best.GainMilli = gain;
                    best.City = city;
                    best.Slot = slot;
                    best.Building = building;
                    best.CostMilli = OrderCosts.UpgradeMoneyMilli(definition, world, city, building, level);
                }
            }

            if (best != null)
            {
                advice.Add(best);
            }
        }

        // Kaynağı üreten tesislerden, boş slotu olan şehirlerde en çok kazandıran yer. Madende yatağın yoğunluğu, fabrikada kombina belirler.
        // Girdisi stokta olmayan fabrika kurulur kurulmaz durur; önerilmez, eksik girdi kendi penceresinde görünür.
        private static void AddBuild(EconomyDefinition definition, WorldState world, int country, int resource, List<Advice> advice)
        {
            int ratio = world.EnergyFactoryPermille[country];
            var makers = new List<int>();
            ProductionReport.CollectMakers(definition, resource, makers);

            Advice best = null;
            int cityEnd = world.CountryCityStart[country + 1];
            foreach (int recipe in makers)
            {
                int building = definition.RecipeBuilding[recipe];
                if (!HasInputs(definition, world, country, recipe))
                {
                    continue;
                }

                for (int i = world.CountryCityStart[country]; i < cityEnd; i++)
                {
                    int city = world.CountryCities[i];
                    if (Rebellions.IsCityStopped(world, city)
                        || FacilityCommands.UsedSlots(world, city) >= FacilityCommands.SlotCount(world, city)
                        || FacilityCommands.CheckPlacement(definition, world, city, building) != BuildBlock.None)
                    {
                        continue;
                    }

                    int kombina = FacilityCommands.LinkCount(definition, world, city, building) * definition.Balance.KombinaPermillePerLink;
                    long gain = RecipeNetMilli(definition, world, city, building, recipe, resource, FirstLevel, ratio, kombina, Permille);
                    if (gain > 0 && (best == null || gain > best.GainMilli))
                    {
                        best = new Advice
                        {
                            Kind = AdviceKind.Build,
                            GainMilli = gain,
                            City = city,
                            Building = building,
                            Recipe = recipe,
                            CostMilli = OrderCosts.BuildMoneyMilli(definition, world, city, building)
                        };
                    }
                }
            }

            if (best != null)
            {
                advice.Add(best);
            }
        }

        // Yolu açık en ucuz satıcı. Aynı fiyatta en yakın olan önce gelir.
        private static void AddMarket(EconomyDefinition definition, WorldState world, int country, int resource, List<Advice> advice)
        {
            var sellers = new List<int>();
            MarketCommands.CollectOffers(definition, world, country, resource, sellers);

            Advice best = null;
            foreach (int seller in sellers)
            {
                if (CountryRoutes.Route(definition, world, country, seller) == CountryRoutes.NoRoute)
                {
                    continue;
                }

                long cost = MarketCommands.UnitCostMilli(definition, world, country, seller, resource);
                if (best == null || cost < best.CostMilli)
                {
                    int transport = CountryRoutes.Route(definition, world, country, seller);
                    best = new Advice
                    {
                        Kind = AdviceKind.Market,
                        Seller = seller,
                        CostMilli = cost,
                        Days = CountryRoutes.TransitDays(definition, world, country, seller, transport)
                    };
                }
            }

            if (best != null)
            {
                best.GainMilli = MarketCommands.OthersOfferMilli(definition, world, country, resource);
                advice.Add(best);
            }
        }

        // Birinci seviye tesisin bir günlük girdisi stokta var mı.
        private static bool HasInputs(EconomyDefinition definition, WorldState world, int country, int recipe)
        {
            int stockBase = country * world.ResourceCount;
            for (int input = definition.InputStart[recipe]; input < definition.InputStart[recipe + 1]; input++)
            {
                if (world.Stock[stockBase + definition.InputResource[input]] < definition.InputMilliPerDay[input])
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsRunning(WorldState world, int slot)
        {
            return world.FacilityRecipe[slot] != WorldState.NoRecipe
                && FacilityCommands.IsInService(world, slot)
                && !world.FacilityPaused[slot]
                && world.FacilityAlarm[slot] == WorldState.AlarmNone;
        }

        private static bool Makes(EconomyDefinition definition, int recipe, int resource)
        {
            return ProductionReport.FindOutput(definition, recipe, resource) != ProductionReport.NotFound;
        }

        // Tesisin bu seviyede ve bu enerjiyle kaynağa günlük net katkısı: genel stoğa giren üretim eksi stoktan aldığı girdi.
        private static long NetMilli(EconomyDefinition definition, WorldState world, int slot, int resource, int level, int energyRatio)
        {
            long net = RecipeNetMilli(
                definition,
                world,
                world.FacilityCity[slot],
                world.FacilityBuilding[slot],
                world.FacilityRecipe[slot],
                resource,
                level,
                energyRatio,
                world.FacilityKombinaPermille[slot],
                world.FacilityPrivate[slot] ? world.FacilityStateSharePermille[slot] : Permille);

            // Şirket girdisini pazardan alır, ülke stoğuna dokunmaz.
            return world.FacilityPrivate[slot] ? Math.Max(0, net) : net;
        }

        private static long RecipeNetMilli(
            EconomyDefinition definition,
            WorldState world,
            int city,
            int building,
            int recipe,
            int resource,
            int level,
            int energyRatio,
            int kombinaPermille,
            int stockSharePermille)
        {
            RecipeKind kind = definition.Kinds[recipe];
            int work = EconomySimulator.WorkPermille(definition.Balance, world, city, kind, energyRatio);
            int inputSpeed = EconomySimulator.InputSpeedPermille(definition, world, city, building, level, work);
            int outputSpeed = EconomySimulator.OutputSpeedPermille(kind, inputSpeed, kombinaPermille);

            long net = 0;
            for (int output = definition.OutputStart[recipe]; output < definition.OutputStart[recipe + 1]; output++)
            {
                if (definition.OutputResource[output] == resource)
                {
                    net += definition.OutputMilliPerDay[output] * outputSpeed / Permille * stockSharePermille / Permille;
                }
            }

            for (int input = definition.InputStart[recipe]; input < definition.InputStart[recipe + 1]; input++)
            {
                if (definition.InputResource[input] == resource)
                {
                    net -= definition.InputMilliPerDay[input] * inputSpeed / Permille;
                }
            }

            return net;
        }
    }
}
