using System;

namespace GeoWar.Simulation
{
    public enum BuildBlock : byte
    {
        None,
        Locked,
        NeedsCoast,
        NoDeposit,
        AlreadyBuilt,
        NoSlot,
        NoMoney,
        NoMaterials
    }

    // Tesis kurma, yükseltme ve kapatma komutları. Kurallar docs/MECHANICS.md 4, 5, 13.6 ve 18'dedir.
    // Arayüz durumu doğrudan değiştirmez, bu komutları çağırır.
    public static class FacilityCommands
    {
        private const int Permille = EconomyDefinition.Permille;

        // Malzeme hesabında yükseltme değil yeni kurulum olduğunu belirtir.
        private const int NewFacility = 0;
        private const int FirstLevel = 1;

        public static int CitySlots(BalanceData balance, long population)
        {
            long slots = balance.MinCitySlots + population / balance.PopulationPerSlot;
            return (int)Math.Min(balance.MaxCitySlots, slots);
        }

        public static int SlotCount(WorldState world, int city)
        {
            return world.CitySlotStart[city + 1] - world.CitySlotStart[city];
        }

        public static int UsedSlots(WorldState world, int city)
        {
            int used = 0;
            for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
            {
                if (world.FacilityBuilding[slot] != WorldState.NoBuilding)
                {
                    used++;
                }
            }

            return used;
        }

        public static bool HasDeposit(WorldState world, int city, int building)
        {
            return (world.CityDeposits[city] & (1L << building)) != 0;
        }

        // Yatağın yoğunluğu (binde); çıkarma tesisinin üretimi bununla çarpılır. Verisi olmayan yatak normal yoğunluktadır.
        public static int DepositPermille(WorldState world, int city, int building)
        {
            int index = city * world.DepositStride + building;
            int density = index < world.CityDepositPermille.Length ? world.CityDepositPermille[index] : 0;
            return density > 0 ? density : Permille;
        }

        // Para ve malzeme dışındaki engeller: seçim ekranı bunları kilit olarak gösterir.
        public static BuildBlock CheckPlacement(EconomyDefinition definition, WorldState world, int city, int building)
        {
            if (definition.BuildingLocked[building])
            {
                return BuildBlock.Locked;
            }

            if (definition.BuildingCoastal[building] && !world.CityCoastal[city])
            {
                return BuildBlock.NeedsCoast;
            }

            if (IsExtraction(definition, building))
            {
                if (!HasDeposit(world, city, building))
                {
                    return BuildBlock.NoDeposit;
                }

                if (CityHasBuilding(world, city, building))
                {
                    return BuildBlock.AlreadyBuilt;
                }
            }

            return BuildBlock.None;
        }

        public static BuildBlock CheckBuild(EconomyDefinition definition, WorldState world, int country, int city, int building)
        {
            BuildBlock placement = CheckPlacement(definition, world, city, building);
            if (placement != BuildBlock.None)
            {
                return placement;
            }

            if (FindEmptySlot(world, city) < 0)
            {
                return BuildBlock.NoSlot;
            }

            if (world.Money[country] < OrderCosts.BuildMoneyMilli(definition, world, city, building))
            {
                return BuildBlock.NoMoney;
            }

            return HasMaterials(definition, world, country, city, building, NewFacility) ? BuildBlock.None : BuildBlock.NoMaterials;
        }

        // Kurulan tesisin slotunu döndürür; kurulamazsa -1. Ürün seçilmemişse tesis ilk ürünüyle kurulur.
        public static int TryBuild(EconomyDefinition definition, WorldState world, int country, int city, int building, int recipe = WorldState.NoRecipe)
        {
            if (recipe == WorldState.NoRecipe)
            {
                recipe = definition.BuildingDefaultRecipe(building);
            }
            else if (definition.RecipeBuilding[recipe] != building)
            {
                return -1;
            }

            if (CheckBuild(definition, world, country, city, building) != BuildBlock.None)
            {
                return -1;
            }

            world.Money[country] -= OrderCosts.BuildMoneyMilli(definition, world, city, building);
            TakeMaterials(definition, world, country, city, building, NewFacility);

            int slot = FindEmptySlot(world, city);
            Fill(definition, world, slot, building, recipe, FirstLevel);
            world.FacilityBuildDays[slot] = Math.Max(1, OrderCosts.BuildDays(definition, world, city, building));
            return slot;
        }

        // Oyun başındaki devlet tesisi: bedelsizdir, kurulmuş ve çalışır haldedir. Kombina sonradan hesaplanır.
        public static BuildBlock PlaceReady(EconomyDefinition definition, WorldState world, int city, int building, int recipe, int level)
        {
            BuildBlock block = CheckPlacement(definition, world, city, building);
            if (block != BuildBlock.None)
            {
                return block;
            }

            int slot = FindEmptySlot(world, city);
            if (slot < 0)
            {
                return BuildBlock.NoSlot;
            }

            Fill(definition, world, slot, building, recipe, level);
            world.RoutesDirty |= definition.BuildingIsTransport[building];
            return BuildBlock.None;
        }

        private static void Fill(EconomyDefinition definition, WorldState world, int slot, int building, int recipe, int level)
        {
            ClearSlot(definition, world, slot);
            world.FacilityBuilding[slot] = building;
            world.FacilityRecipe[slot] = recipe;
            world.FacilityLevel[slot] = level;
            world.FacilityMachineDays[slot] = definition.Balance.MachineLifeDays;
        }

        // Slotu içindeki tesisle birlikte boşaltır.
        public static void ClearSlot(EconomyDefinition definition, WorldState world, int slot)
        {
            int building = world.FacilityBuilding[slot];
            world.RoutesDirty |= building != WorldState.NoBuilding && definition.BuildingIsTransport[building];
            world.FacilityBuilding[slot] = WorldState.NoBuilding;
            world.FacilityRecipe[slot] = WorldState.NoRecipe;
            world.FacilityLevel[slot] = 0;
            world.FacilityExperience[slot] = 0;
            world.FacilityBuildDays[slot] = 0;
            world.FacilityUpgradeDays[slot] = 0;
            world.FacilityMachineDays[slot] = 0;
            world.FacilityKombinaPermille[slot] = 0;
            world.FacilityPrivate[slot] = false;
            world.FacilityStateSharePermille[slot] = 0;
            world.FacilityAlarm[slot] = WorldState.AlarmNone;
        }

        // Çok ürünlü tesisin ürününü değiştirir; bedelsizdir, seviye ve deneyim kalır. Şirketin ürününü devlet seçemez.
        public static bool TrySetRecipe(EconomyDefinition definition, WorldState world, int slot, int recipe)
        {
            int building = world.FacilityBuilding[slot];
            if (building == WorldState.NoBuilding || world.FacilityPrivate[slot] || definition.RecipeBuilding[recipe] != building)
            {
                return false;
            }

            // Eski ürünün girdi alarmı yeni ürün için geçerli değildir; yeni alarm günlük hesapta çıkar.
            if (world.FacilityRecipe[slot] != recipe && world.FacilityAlarm[slot] == WorldState.AlarmActive)
            {
                world.FacilityAlarm[slot] = WorldState.AlarmNone;
            }

            world.FacilityRecipe[slot] = recipe;
            return true;
        }

        public static long ExperienceNeeded(EconomyDefinition definition, int level)
        {
            return level < definition.ExperienceToLevelUp.Length ? definition.ExperienceToLevelUp[level] : 0;
        }

        public static bool IsReadyToUpgrade(EconomyDefinition definition, WorldState world, int slot)
        {
            if (world.FacilityBuilding[slot] == WorldState.NoBuilding
                || world.FacilityBuildDays[slot] > 0
                || world.FacilityUpgradeDays[slot] > 0
                || world.FacilityPrivate[slot])
            {
                return false;
            }

            long need = ExperienceNeeded(definition, world.FacilityLevel[slot]);
            return need > 0 && world.FacilityExperience[slot] >= need;
        }

        public static bool CanPayUpgrade(EconomyDefinition definition, WorldState world, int country, int slot)
        {
            int building = world.FacilityBuilding[slot];
            int city = world.FacilityCity[slot];
            int level = world.FacilityLevel[slot];
            return world.Money[country] >= OrderCosts.UpgradeMoneyMilli(definition, world, city, building, level)
                && HasMaterials(definition, world, country, city, building, level);
        }

        public static bool TryUpgrade(EconomyDefinition definition, WorldState world, int country, int slot)
        {
            if (!IsReadyToUpgrade(definition, world, slot) || !CanPayUpgrade(definition, world, country, slot))
            {
                return false;
            }

            int building = world.FacilityBuilding[slot];
            int city = world.FacilityCity[slot];
            int level = world.FacilityLevel[slot];
            world.Money[country] -= OrderCosts.UpgradeMoneyMilli(definition, world, city, building, level);
            TakeMaterials(definition, world, country, city, building, level);
            world.FacilityUpgradeDays[slot] = OrderCosts.UpgradeDays(definition, world, city, building, level);
            return true;
        }

        // Toplu yükseltme: ülkede hazır olan bu türdeki tesisler, para ve malzeme yettiği kadar yükselir.
        public static int UpgradeAllReady(EconomyDefinition definition, WorldState world, int country, int building)
        {
            int upgraded = 0;
            int end = world.CountryFacilityStart[country + 1];
            for (int i = world.CountryFacilityStart[country]; i < end; i++)
            {
                int slot = world.CountrySlots[i];
                if (world.FacilityBuilding[slot] == building && TryUpgrade(definition, world, country, slot))
                {
                    upgraded++;
                }
            }

            return upgraded;
        }

        // Tesis kapanınca seviyesi ve deneyimi de gider, slot boşalır. Şirket tesisini devlet kapatamaz.
        public static bool TryClose(EconomyDefinition definition, WorldState world, int slot)
        {
            if (world.FacilityBuilding[slot] == WorldState.NoBuilding || world.FacilityPrivate[slot])
            {
                return false;
            }

            ClearSlot(definition, world, slot);
            RecomputeKombina(definition, world, world.FacilityCity[slot]);
            return true;
        }

        // Bu tür bu şehre kurulsa kaç kombina bağlantısı olur.
        public static int LinkCount(EconomyDefinition definition, WorldState world, int city, int building)
        {
            int links = 0;
            for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
            {
                int other = world.FacilityBuilding[slot];
                if (other != WorldState.NoBuilding
                    && world.FacilityBuildDays[slot] == 0
                    && definition.BuildingLinked[building * definition.BuildingCount + other])
                {
                    links++;
                }
            }

            return links;
        }

        // Şehirdeki fabrikaların verimini bağlantı sayısına göre yeniden yazar; sadece kurulum ve kapanışta çalışır.
        public static void RecomputeKombina(EconomyDefinition definition, WorldState world, int city)
        {
            for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
            {
                int building = world.FacilityBuilding[slot];
                world.FacilityKombinaPermille[slot] = building == WorldState.NoBuilding || world.FacilityBuildDays[slot] > 0
                    ? 0
                    : LinkCount(definition, world, city, building) * definition.Balance.KombinaPermillePerLink;
            }
        }

        public static bool IsExtraction(EconomyDefinition definition, int building)
        {
            int recipe = definition.BuildingDefaultRecipe(building);
            return recipe != WorldState.NoRecipe && definition.Kinds[recipe] == RecipeKind.Extraction;
        }

        private static bool CityHasBuilding(WorldState world, int city, int building)
        {
            for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
            {
                if (world.FacilityBuilding[slot] == building)
                {
                    return true;
                }
            }

            return false;
        }

        private static int FindEmptySlot(WorldState world, int city)
        {
            for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
            {
                if (world.FacilityBuilding[slot] == WorldState.NoBuilding)
                {
                    return slot;
                }
            }

            return -1;
        }

        private static bool HasMaterials(EconomyDefinition definition, WorldState world, int country, int city, int building, int level)
        {
            int stockBase = country * world.ResourceCount;
            int end = definition.BuildingMaterialStart[building + 1];
            for (int i = definition.BuildingMaterialStart[building]; i < end; i++)
            {
                if (world.Stock[stockBase + definition.BuildingMaterialResource[i]] < MaterialNeed(definition, world, city, i, level))
                {
                    return false;
                }
            }

            return true;
        }

        private static void TakeMaterials(EconomyDefinition definition, WorldState world, int country, int city, int building, int level)
        {
            int stockBase = country * world.ResourceCount;
            int end = definition.BuildingMaterialStart[building + 1];
            for (int i = definition.BuildingMaterialStart[building]; i < end; i++)
            {
                world.Stock[stockBase + definition.BuildingMaterialResource[i]] -= MaterialNeed(definition, world, city, i, level);
            }
        }

        private static long MaterialNeed(EconomyDefinition definition, WorldState world, int city, int material, int level)
        {
            return level == NewFacility
                ? OrderCosts.BuildMaterialMilli(definition, world, city, material)
                : OrderCosts.UpgradeMaterialMilli(definition, world, city, material, level);
        }
    }
}
