using System;
using System.Collections.Generic;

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
        private const int FullPercent = 100;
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

        // Yatağın yoğunluğu (binde); üretim bununla çarpılır. Yatak istemeyen tesiste ve verisi olmayan yatakta normal yoğunluktur.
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

            if (definition.BuildingNeedsDeposit[building])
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

        // Oyun başındaki tesis: bedelsizdir, kurulmuş ve çalışır haldedir. Kombina sonradan hesaplanır.
        public static BuildBlock PlaceReady(EconomyDefinition definition, WorldState world, int city, int building, int recipe, int level, int progressPercent)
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
            world.FacilityExperience[slot] = ExperienceNeeded(definition, level) * progressPercent / FullPercent;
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
            world.FacilityDemolishDays[slot] = 0;
            world.FacilityUpgradeDays[slot] = 0;
            world.FacilityMachineDays[slot] = 0;
            world.FacilityKombinaPermille[slot] = 0;
            world.FacilityAlarm[slot] = WorldState.AlarmNone;
            world.FacilityPaused[slot] = false;
        }

        // Kurulumu bitmiş ve yıkılmayan tesis. Diğerleri üretmez, kombina ve ulaşım sağlamaz.
        public static bool IsInService(WorldState world, int slot)
        {
            return world.FacilityBuildDays[slot] == 0 && world.FacilityDemolishDays[slot] == 0;
        }

        // AR-GE'si süren tesis üretmez, girdi harcamaz; enerji harcaması ve kombina bağlantısı sürer.
        public static bool IsUpgrading(WorldState world, int slot)
        {
            return world.FacilityUpgradeDays[slot] > 0;
        }

        // Yalnızca fabrika enerji harcar: inşaatta, yıkımda ve AR-GE'de de harcar; durdurulunca veya şehrin üretimi durunca harcamaz.
        public static bool UsesEnergy(EconomyDefinition definition, WorldState world, int slot)
        {
            int recipe = world.FacilityRecipe[slot];
            return recipe != WorldState.NoRecipe
                && definition.Kinds[recipe] == RecipeKind.Factory
                && !world.FacilityPaused[slot]
                && !Rebellions.IsCityStopped(world, world.FacilityCity[slot]);
        }

        // Üretimi olan, hizmetteki tesis durdurulabilir.
        public static bool CanPause(WorldState world, int slot)
        {
            return world.FacilityRecipe[slot] != WorldState.NoRecipe
                && IsInService(world, slot);
        }

        // Üretimi durdurur veya yeniden başlatır; bedelsizdir, seviye ve deneyim kalır. Etkisi sonraki günün hesabında görülür.
        public static bool TrySetPaused(WorldState world, int slot, bool paused)
        {
            if (!CanPause(world, slot) || world.FacilityPaused[slot] == paused)
            {
                return false;
            }

            // Bilerek durdurulan tesisin alarmı kalkar; başlatılınca eksik varsa alarm günlük hesapta yeniden çıkar.
            world.FacilityPaused[slot] = paused;
            world.FacilityAlarm[slot] = WorldState.AlarmNone;
            return true;
        }

        // Durdurma ve yıkma kararı eski sahibinindir: şehir el değiştirince durdurulan tesisler çalışır, süren yıkımlar iptal olur.
        public static void ResumeCity(EconomyDefinition definition, WorldState world, int city)
        {
            for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
            {
                world.FacilityPaused[slot] = false;
                world.FacilityDemolishDays[slot] = 0;
            }

            RecomputeKombina(definition, world, city);
        }

        // Çok ürünlü tesisin ürününü değiştirir; bedelsizdir, seviye ve deneyim kalır.
        public static bool TrySetRecipe(EconomyDefinition definition, WorldState world, int slot, int recipe)
        {
            int building = world.FacilityBuilding[slot];
            if (building == WorldState.NoBuilding || definition.RecipeBuilding[recipe] != building)
            {
                return false;
            }

            if (world.FacilityRecipe[slot] == recipe)
            {
                return true;
            }

            // Eski ürünün girdi alarmı yeni ürün için geçerli değildir; yeni alarm günlük hesapta çıkar.
            if (world.FacilityAlarm[slot] == WorldState.AlarmActive)
            {
                world.FacilityAlarm[slot] = WorldState.AlarmNone;
            }

            // Kombina ürüne bağlıdır: bu tesisin ve şehirdeki diğer fabrikaların bonusu değişebilir.
            world.FacilityRecipe[slot] = recipe;
            RecomputeKombina(definition, world, world.FacilityCity[slot]);
            return true;
        }

        public static long ExperienceNeeded(EconomyDefinition definition, int level)
        {
            return level < definition.ExperienceToLevelUp.Length ? definition.ExperienceToLevelUp[level] : 0;
        }

        public static bool IsReadyToUpgrade(EconomyDefinition definition, WorldState world, int slot)
        {
            if (world.FacilityBuilding[slot] == WorldState.NoBuilding
                || !IsInService(world, slot)
                || IsUpgrading(world, slot))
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

            // Duran tesis girdi beklemez; eksik sürüyorsa alarm AR-GE bitince günlük hesapta yeniden çıkar.
            world.FacilityAlarm[slot] = WorldState.AlarmNone;
            return true;
        }

        // Toplu yükseltme: ülkede bu türden hazır olan tesisler.
        public static void CollectReady(EconomyDefinition definition, WorldState world, int country, int building, List<int> ready)
        {
            ready.Clear();
            int end = world.CountryFacilityStart[country + 1];
            for (int i = world.CountryFacilityStart[country]; i < end; i++)
            {
                int slot = world.CountrySlots[i];
                if (world.FacilityBuilding[slot] == building && IsReadyToUpgrade(definition, world, slot))
                {
                    ready.Add(slot);
                }
            }
        }

        // Hazır tesislerden para ve malzemenin yettikleri: sırayla ayrılır, yetmeyen atlanır. Hiçbir şey harcanmaz.
        public static void CollectAffordable(EconomyDefinition definition, WorldState world, int country, List<int> ready, List<int> affordable)
        {
            affordable.Clear();
            long money = world.Money[country];
            var stock = new long[world.ResourceCount];
            Array.Copy(world.Stock, country * world.ResourceCount, stock, 0, stock.Length);
            foreach (int slot in ready)
            {
                int building = world.FacilityBuilding[slot];
                int city = world.FacilityCity[slot];
                int level = world.FacilityLevel[slot];
                long cost = OrderCosts.UpgradeMoneyMilli(definition, world, city, building, level);
                if (cost > money || !HasMaterials(definition, world, stock, 0, city, building, level))
                {
                    continue;
                }

                money -= cost;
                TakeMaterials(definition, world, stock, 0, city, building, level);
                affordable.Add(slot);
            }
        }

        // İnşaattaki tesis yıkılabilir, yıkılmakta olan ikinci kez yıkılamaz.
        public static bool CanClose(WorldState world, int slot)
        {
            return world.FacilityBuilding[slot] != WorldState.NoBuilding
                && world.FacilityDemolishDays[slot] == 0;
        }

        // Yıkımı başlatır: tesis hemen hizmetten çıkar, süre bitince slot boşalır, seviyesi ve deneyimi gider.
        // Süren yükseltme iptal olur; harcanan para ve malzeme geri gelmez.
        public static bool TryClose(EconomyDefinition definition, WorldState world, int slot)
        {
            if (!CanClose(world, slot))
            {
                return false;
            }

            int city = world.FacilityCity[slot];
            int building = world.FacilityBuilding[slot];
            world.FacilityDemolishDays[slot] = OrderCosts.DemolishDays(definition, world, city, building);
            world.FacilityUpgradeDays[slot] = 0;
            world.FacilityPaused[slot] = false;
            world.FacilityAlarm[slot] = WorldState.AlarmNone;
            world.RoutesDirty |= definition.BuildingIsTransport[building];
            RecomputeKombina(definition, world, city);
            return true;
        }

        // Şehirde bu ürünün girdisini üreten kaç bitmiş tesis var.
        public static int LinkCount(EconomyDefinition definition, WorldState world, int city, int recipe)
        {
            int links = 0;
            for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
            {
                if (IsInService(world, slot) && definition.IsLinked(recipe, world.FacilityRecipe[slot]))
                {
                    links++;
                }
            }

            return links;
        }

        public static int KombinaPermille(EconomyDefinition definition, int links)
        {
            return Math.Min(links * definition.Balance.KombinaPermillePerLink, definition.Balance.KombinaMaxPermille);
        }

        // Şehirdeki fabrikaların verimini bağlantı sayısına göre yeniden yazar; sadece kurulum, yıkım, ürün değişimi ve el değiştirmede çalışır.
        public static void RecomputeKombina(EconomyDefinition definition, WorldState world, int city)
        {
            for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
            {
                int building = world.FacilityBuilding[slot];
                world.FacilityKombinaPermille[slot] = building == WorldState.NoBuilding || !IsInService(world, slot)
                    ? 0
                    : KombinaPermille(definition, LinkCount(definition, world, city, world.FacilityRecipe[slot]));
            }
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
            return HasMaterials(definition, world, world.Stock, country * world.ResourceCount, city, building, level);
        }

        private static bool HasMaterials(EconomyDefinition definition, WorldState world, long[] stock, int stockBase, int city, int building, int level)
        {
            int end = definition.BuildingMaterialStart[building + 1];
            for (int i = definition.BuildingMaterialStart[building]; i < end; i++)
            {
                if (stock[stockBase + definition.BuildingMaterialResource[i]] < MaterialNeed(definition, world, city, i, level))
                {
                    return false;
                }
            }

            return true;
        }

        private static void TakeMaterials(EconomyDefinition definition, WorldState world, int country, int city, int building, int level)
        {
            TakeMaterials(definition, world, world.Stock, country * world.ResourceCount, city, building, level);
        }

        private static void TakeMaterials(EconomyDefinition definition, WorldState world, long[] stock, int stockBase, int city, int building, int level)
        {
            int end = definition.BuildingMaterialStart[building + 1];
            for (int i = definition.BuildingMaterialStart[building]; i < end; i++)
            {
                stock[stockBase + definition.BuildingMaterialResource[i]] -= MaterialNeed(definition, world, city, i, level);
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
