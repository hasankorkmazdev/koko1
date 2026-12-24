using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    public enum RecipeKind : byte
    {
        Extraction,
        Factory,
        Energy
    }

    public enum TransportKind : byte
    {
        Road,
        Sea,
        Air
    }

    // Reçeteler hesap sırasında hızlı okunsun diye düz dizilere çevrilir.
    // Miktarlar binde birim (milli) ve gün başınadır: 5 günde 1 altın, günde 200 millidir.
    public sealed class EconomyDefinition
    {
        public const int MilliPerUnit = 1000;
        public const int Permille = 1000;
        public const long Million = 1000000;

        public int QuantityBase;

        // Kaynağın miktar çarpanı: tane ile sayılanda 1, diğerlerinde QuantityBase.
        public int[] ResourceScale;

        public int ResourceCount;
        public int RecipeCount;
        public string[] ResourceKeys;
        public string[] RecipeKeys;
        public long[] BasePriceMilli;

        public RecipeKind[] Kinds;
        public int[] InputStart;
        public int[] InputResource;
        public long[] InputMilliPerDay;
        public int[] OutputStart;
        public int[] OutputResource;
        public long[] OutputMilliPerDay;
        public long[] EnergyMilliPerDay;

        // Şebeke seviyeleri: dizin seviyenin bir eksiğidir. Malzeme, para ve süre o seviyeye çıkmanındır; malzeme ile para şehir başınadır.
        public int GridLevelCount;
        public long[] GridCapacityMilli;
        public int[] GridLossPermille;
        public int[] GridDaysPermille;
        public long[] GridMoneyMilli;
        public int[] GridMaterialStart;
        public int[] GridMaterialResource;
        public long[] GridMaterialMilli;

        public int[] RecipeBuilding;

        // Tesis türleri
        public int BuildingCount;
        public string[] BuildingKeys;
        public string[] BuildingTabs;
        public bool[] BuildingLocked;
        public bool[] BuildingCoastal;
        public bool[] BuildingNeedsDeposit;
        public bool[] BuildingEveryCity;
        public bool[] BuildingIsDefense;
        public long[] BuildingMoneyMilli;
        public int[] BuildingUpgradeBaseDays;
        public int[] BuildingRecipeStart;
        public int[] BuildingRecipes;
        public int[] BuildingMaterialStart;
        public int[] BuildingMaterialResource;
        public long[] BuildingMaterialMilli;

        // AI ülkesinin inşaat için elinde tuttuğu malzeme, kaynak başına: docs/AI.md 1.2.5. Malzeme olmayan kaynakta 0.
        public long[] MaterialKeepMilli;

        // b ürünü a'nın girdisiyse a'yı yapan fabrikaya kombina bonusu verir: [a * RecipeCount + b]. Tek yönlüdür: girdiyi veren bonus almaz.
        public bool[] RecipeLinked;

        // Sonraki seviyenin açılması için gereken deneyim; son seviyede 0.
        public long[] ExperienceToLevelUp;

        // Ulaşım türleri
        public int TransportCount;
        public string[] TransportKeys;
        public TransportKind[] TransportKinds;
        public int[] TransportSpeedPermille;
        public int[] TransportCostPermille;
        public long[] TransportTripMilli;
        public int[] TransportBuilding;
        public bool[] BuildingIsTransport;

        public int Food;
        public int Medicine;
        public int Fuel;
        public int Ammunition;
        public int Spare;
        public int Machine;

        public BalanceData Balance;

        private Dictionary<string, int> _resourceIndex;
        private Dictionary<string, int> _recipeIndex;
        private Dictionary<string, int> _buildingIndex;

        public int BuildingIndex(string key)
        {
            return _buildingIndex[key];
        }

        public int BuildingDefaultRecipe(int building)
        {
            return BuildingRecipeStart[building + 1] > BuildingRecipeStart[building]
                ? BuildingRecipes[BuildingRecipeStart[building]]
                : WorldState.NoRecipe;
        }

        // Askeri ürün: savunma sanayi tesisinde üretilir.
        public bool IsDefenseProduct(int resource)
        {
            for (int recipe = 0; recipe < RecipeCount; recipe++)
            {
                int building = RecipeBuilding[recipe];
                if (building == WorldState.NoBuilding || !BuildingIsDefense[building])
                {
                    continue;
                }

                for (int output = OutputStart[recipe]; output < OutputStart[recipe + 1]; output++)
                {
                    if (OutputResource[output] == resource)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public int ResourceIndex(string key)
        {
            return _resourceIndex[key];
        }

        public int RecipeIndex(string key)
        {
            return _recipeIndex[key];
        }

        // Bir seferde taşınan miktar. Kapasite tane ile sayılan ürün için de veri dosyasındaki sayıdır.
        public long TripMilli(int transport, int resource)
        {
            return TransportTripMilli[transport] * ResourceScale[resource];
        }

        public static EconomyDefinition Build(EconomyData source)
        {
            EconomyData data = QuantityScaler.Apply(source);
            var definition = new EconomyDefinition
            {
                Balance = data.Balance,
                QuantityBase = data.QuantityBase,
                ResourceScale = new int[data.Resources.Count],
                ResourceCount = data.Resources.Count,
                RecipeCount = data.Recipes.Count,
                ResourceKeys = new string[data.Resources.Count],
                RecipeKeys = new string[data.Recipes.Count],
                BasePriceMilli = new long[data.Resources.Count],
                Kinds = new RecipeKind[data.Recipes.Count],
                InputStart = new int[data.Recipes.Count + 1],
                OutputStart = new int[data.Recipes.Count + 1],
                EnergyMilliPerDay = new long[data.Recipes.Count],
                RecipeBuilding = new int[data.Recipes.Count],
                _resourceIndex = new Dictionary<string, int>(StringComparer.Ordinal),
                _recipeIndex = new Dictionary<string, int>(StringComparer.Ordinal)
            };

            for (int i = 0; i < data.Resources.Count; i++)
            {
                definition.ResourceKeys[i] = data.Resources[i].Key;
                definition.BasePriceMilli[i] = data.Resources[i].BasePrice * MilliPerUnit;
                definition.ResourceScale[i] = QuantityScaler.ScaleOf(data, data.Resources[i]);
                definition._resourceIndex.Add(data.Resources[i].Key, i);
            }

            var inputResources = new List<int>();
            var inputAmounts = new List<long>();
            var outputResources = new List<int>();
            var outputAmounts = new List<long>();

            for (int i = 0; i < data.Recipes.Count; i++)
            {
                RecipeData recipe = data.Recipes[i];
                definition.RecipeKeys[i] = recipe.Key;
                definition._recipeIndex.Add(recipe.Key, i);
                definition.Kinds[i] = ParseKind(recipe.Kind);
                definition.EnergyMilliPerDay[i] = PerDay(recipe.EnergyOutput, recipe.Days);

                definition.InputStart[i] = inputResources.Count;
                AddAmounts(definition, recipe.Inputs, recipe.Days, inputResources, inputAmounts);
                definition.OutputStart[i] = outputResources.Count;
                AddAmounts(definition, recipe.Outputs, recipe.Days, outputResources, outputAmounts);
            }

            definition.InputStart[data.Recipes.Count] = inputResources.Count;
            definition.OutputStart[data.Recipes.Count] = outputResources.Count;
            definition.InputResource = inputResources.ToArray();
            definition.InputMilliPerDay = inputAmounts.ToArray();
            definition.OutputResource = outputResources.ToArray();
            definition.OutputMilliPerDay = outputAmounts.ToArray();

            definition.Food = definition.ResourceIndex("food");
            definition.Medicine = definition.ResourceIndex("medicine");
            definition.Fuel = definition.ResourceIndex("fuel");
            definition.Ammunition = definition.ResourceIndex("ammunition");
            definition.Spare = definition.ResourceIndex("spare");
            definition.Machine = definition.ResourceIndex("machine");

            BuildBuildings(definition, data);
            BuildRecipeLinks(definition);
            BuildExperienceTable(definition);
            BuildTransports(definition, data);
            BuildGridLevels(definition, data);
            return definition;
        }

        private static void BuildGridLevels(EconomyDefinition definition, EconomyData data)
        {
            int count = data.GridLevels.Count;
            definition.GridLevelCount = count;
            definition.GridCapacityMilli = new long[count];
            definition.GridLossPermille = new int[count];
            definition.GridDaysPermille = new int[count];
            definition.GridMoneyMilli = new long[count];
            definition.GridMaterialStart = new int[count + 1];

            var resources = new List<int>();
            var amounts = new List<long>();
            for (int i = 0; i < count; i++)
            {
                GridLevelData level = data.GridLevels[i];
                definition.GridCapacityMilli[i] = level.CapacityUnits * MilliPerUnit;
                definition.GridLossPermille[i] = level.LossPermille;
                definition.GridDaysPermille[i] = level.DaysPermille;
                definition.GridMoneyMilli[i] = level.Money * MilliPerUnit;
                definition.GridMaterialStart[i] = resources.Count;
                if (level.Materials != null)
                {
                    foreach (RecipeAmount material in level.Materials)
                    {
                        resources.Add(definition.ResourceIndex(material.Key));
                        amounts.Add(material.Amount * (long)MilliPerUnit);
                    }
                }
            }

            definition.GridMaterialStart[count] = resources.Count;
            definition.GridMaterialResource = resources.ToArray();
            definition.GridMaterialMilli = amounts.ToArray();
        }

        private static void BuildTransports(EconomyDefinition definition, EconomyData data)
        {
            int count = data.Transport.Count;
            definition.TransportCount = count;
            definition.TransportKeys = new string[count];
            definition.TransportKinds = new TransportKind[count];
            definition.TransportSpeedPermille = new int[count];
            definition.TransportCostPermille = new int[count];
            definition.TransportTripMilli = new long[count];
            definition.TransportBuilding = new int[count];
            definition.BuildingIsTransport = new bool[definition.BuildingCount];

            for (int i = 0; i < count; i++)
            {
                TransportData transport = data.Transport[i];
                definition.TransportKeys[i] = transport.Key;
                definition.TransportKinds[i] = ParseTransport(transport.Key);
                definition.TransportSpeedPermille[i] = transport.SpeedPermille;
                definition.TransportCostPermille[i] = transport.CostPermille;
                definition.TransportTripMilli[i] = definition.Balance.RoadCapacityUnits * MilliPerUnit * transport.CapacityPermille / Permille;
                definition.TransportBuilding[i] = WorldState.NoBuilding;
                if (!string.IsNullOrEmpty(transport.Building))
                {
                    int building = definition.BuildingIndex(transport.Building);
                    definition.TransportBuilding[i] = building;
                    definition.BuildingIsTransport[building] = true;
                }
            }
        }

        private static TransportKind ParseTransport(string key)
        {
            switch (key)
            {
                case "road": return TransportKind.Road;
                case "sea": return TransportKind.Sea;
                case "air": return TransportKind.Air;
                default: throw new ArgumentException("Bilinmeyen ulaşım türü: " + key);
            }
        }

        private static void BuildBuildings(EconomyDefinition definition, EconomyData data)
        {
            int count = data.Buildings.Count;
            definition.BuildingCount = count;
            definition.BuildingKeys = new string[count];
            definition.BuildingTabs = new string[count];
            definition.BuildingLocked = new bool[count];
            definition.BuildingCoastal = new bool[count];
            definition.BuildingNeedsDeposit = new bool[count];
            definition.BuildingEveryCity = new bool[count];
            definition.BuildingIsDefense = new bool[count];
            definition.BuildingMoneyMilli = new long[count];
            definition.BuildingUpgradeBaseDays = new int[count];
            definition.BuildingRecipeStart = new int[count + 1];
            definition.BuildingMaterialStart = new int[count + 1];
            definition._buildingIndex = new Dictionary<string, int>(StringComparer.Ordinal);

            var recipes = new List<int>();
            var materialResources = new List<int>();
            var materialAmounts = new List<long>();

            for (int recipe = 0; recipe < definition.RecipeCount; recipe++)
            {
                definition.RecipeBuilding[recipe] = WorldState.NoBuilding;
            }

            for (int i = 0; i < count; i++)
            {
                BuildingData building = data.Buildings[i];
                definition.BuildingKeys[i] = building.Key;
                definition.BuildingTabs[i] = building.Tab;
                definition.BuildingLocked[i] = building.Locked;
                definition.BuildingCoastal[i] = building.Coastal;
                definition.BuildingNeedsDeposit[i] = building.NeedsDeposit;
                definition.BuildingEveryCity[i] = building.EveryCity;
                definition.BuildingIsDefense[i] = building.IsDefense;
                definition.BuildingMoneyMilli[i] = building.Money * MilliPerUnit;
                definition.BuildingUpgradeBaseDays[i] = building.UpgradeBaseDays;
                definition._buildingIndex.Add(building.Key, i);

                definition.BuildingRecipeStart[i] = recipes.Count;
                if (building.Recipes != null)
                {
                    foreach (string recipeKey in building.Recipes)
                    {
                        int recipe = definition.RecipeIndex(recipeKey);
                        recipes.Add(recipe);
                        definition.RecipeBuilding[recipe] = i;
                    }
                }

                definition.BuildingMaterialStart[i] = materialResources.Count;
                if (building.Materials != null)
                {
                    foreach (RecipeAmount material in building.Materials)
                    {
                        materialResources.Add(definition.ResourceIndex(material.Key));
                        materialAmounts.Add(material.Amount * (long)MilliPerUnit);
                    }
                }
            }

            definition.BuildingRecipeStart[count] = recipes.Count;
            definition.BuildingMaterialStart[count] = materialResources.Count;
            definition.BuildingRecipes = recipes.ToArray();
            definition.BuildingMaterialResource = materialResources.ToArray();
            definition.BuildingMaterialMilli = materialAmounts.ToArray();
            BuildMaterialKeep(definition);
        }

        // Her malzemeden, onu en çok isteyen tesisin kurulumu; kilitli tesis sayılmaz.
        private static void BuildMaterialKeep(EconomyDefinition definition)
        {
            definition.MaterialKeepMilli = new long[definition.ResourceCount];
            for (int building = 0; building < definition.BuildingCount; building++)
            {
                if (definition.BuildingLocked[building])
                {
                    continue;
                }

                for (int i = definition.BuildingMaterialStart[building]; i < definition.BuildingMaterialStart[building + 1]; i++)
                {
                    int resource = definition.BuildingMaterialResource[i];
                    definition.MaterialKeepMilli[resource] = Math.Max(definition.MaterialKeepMilli[resource], definition.BuildingMaterialMilli[i]);
                }
            }

            for (int resource = 0; resource < definition.ResourceCount; resource++)
            {
                definition.MaterialKeepMilli[resource] *= definition.Balance.MarketKeepMaterialBuilds;
            }
        }

        // Reçetelerden kombina tablosunu çıkarır: biri diğerinin girdisini üreten iki fabrika birbirine bağlıdır;
        // maden ve kuyu yalnızca verir, hammaddesini kullanan fabrika alır.
        private static void BuildRecipeLinks(EconomyDefinition definition)
        {
            int count = definition.RecipeCount;
            definition.RecipeLinked = new bool[count * count];
            for (int a = 0; a < count; a++)
            {
                for (int b = 0; b < count; b++)
                {
                    definition.RecipeLinked[a * count + b] = definition.Kinds[a] == RecipeKind.Factory && definition.Feeds(b, a);
                }
            }
        }

        // recipe ürününü yapan tesise other ürününü yapan tesis kombina bonusu veriyor mu. Ürünü olmayan tesis (liman) bağlanmaz.
        public bool IsLinked(int recipe, int other)
        {
            return recipe != WorldState.NoRecipe && other != WorldState.NoRecipe && RecipeLinked[recipe * RecipeCount + other];
        }

        // Tesisin seçilebilecek birden çok ürünü var mı.
        public bool HasProductChoice(int building)
        {
            return BuildingRecipeStart[building + 1] - BuildingRecipeStart[building] > 1;
        }

        public bool IsFactory(int building)
        {
            return HasKind(building, RecipeKind.Factory);
        }

        public bool HasKind(int building, RecipeKind kind)
        {
            int recipe = BuildingDefaultRecipe(building);
            return recipe != WorldState.NoRecipe && Kinds[recipe] == kind;
        }

        private bool Feeds(int from, int to)
        {
            for (int output = OutputStart[from]; output < OutputStart[from + 1]; output++)
            {
                for (int input = InputStart[to]; input < InputStart[to + 1]; input++)
                {
                    if (InputResource[input] == OutputResource[output])
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void BuildExperienceTable(EconomyDefinition definition)
        {
            BalanceData balance = definition.Balance;
            definition.ExperienceToLevelUp = new long[balance.MaxFacilityLevel + 1];
            long need = (long)balance.ExperienceBaseDays * Permille;
            for (int level = 1; level < balance.MaxFacilityLevel; level++)
            {
                definition.ExperienceToLevelUp[level] = need;
                need = need * balance.ExperienceGrowthPermille / Permille;
            }
        }

        private static void AddAmounts(
            EconomyDefinition definition,
            List<RecipeAmount> amounts,
            int days,
            List<int> resources,
            List<long> perDay)
        {
            if (amounts == null)
            {
                return;
            }

            foreach (RecipeAmount amount in amounts)
            {
                resources.Add(definition.ResourceIndex(amount.Key));
                perDay.Add(PerDay(amount.Amount, days));
            }
        }

        private static long PerDay(int amount, int days)
        {
            return amount * (long)MilliPerUnit / days;
        }

        private static RecipeKind ParseKind(string kind)
        {
            switch (kind)
            {
                case "extraction": return RecipeKind.Extraction;
                case "factory": return RecipeKind.Factory;
                case "energy": return RecipeKind.Energy;
                default: throw new ArgumentException("Bilinmeyen reçete türü: " + kind);
            }
        }
    }
}
