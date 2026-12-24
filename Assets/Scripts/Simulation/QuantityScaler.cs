using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Oyundaki bütün miktar ve para değerlerinin tek çarpanı: economy.json, QuantityBase. docs/RESOURCES.md 11.
    // Veri dosyasında değerler 1'lik yazılır, oyun açılırken burada bir kez çarpılır; sonraki hesaplar çarpılmış değeri görür.
    // Tane ile sayılan ürünün (Counted) miktarı çarpılmaz, birim fiyatı çarpılır; böylece değeri diğerleriyle aynı oranda kalır.
    // Başlangıç parası ve stoğu InitialData'da (örnek dünyada WorldGenerator'da), sefer kapasitesi EconomyDefinition.TripMilli'de çarpılır.
    public static class QuantityScaler
    {
        public const int NoScale = 1;

        public static int BaseOf(EconomyData data)
        {
            return Math.Max(NoScale, data.QuantityBase);
        }

        public static int ScaleOf(EconomyData data, ResourceData resource)
        {
            return resource.Counted ? NoScale : BaseOf(data);
        }

        // Verinin çarpılmış kopyasını döndürür; verilen veri değişmez.
        public static EconomyData Apply(EconomyData data)
        {
            int factor = BaseOf(data);
            var scales = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (ResourceData resource in data.Resources)
            {
                scales[resource.Key] = ScaleOf(data, resource);
            }

            return new EconomyData
            {
                QuantityBase = factor,
                Resources = data.Resources.ConvertAll(resource => new ResourceData
                {
                    Key = resource.Key,
                    BasePrice = resource.BasePrice * factor / scales[resource.Key],
                    Counted = resource.Counted
                }),
                Recipes = data.Recipes.ConvertAll(recipe => new RecipeData
                {
                    Key = recipe.Key,
                    Kind = recipe.Kind,
                    Inputs = Scaled(recipe.Inputs, scales),
                    Outputs = Scaled(recipe.Outputs, scales),
                    EnergyOutput = recipe.EnergyOutput * factor,
                    Days = recipe.Days
                }),
                Buildings = data.Buildings.ConvertAll(building => new BuildingData
                {
                    Key = building.Key,
                    Tab = building.Tab,
                    Recipes = building.Recipes,
                    Money = building.Money * factor,
                    UpgradeBaseDays = building.UpgradeBaseDays,
                    Materials = Scaled(building.Materials, scales),
                    Coastal = building.Coastal,
                    NeedsDeposit = building.NeedsDeposit,
                    Locked = building.Locked,
                    EveryCity = building.EveryCity,
                    IsDefense = building.IsDefense
                }),
                Transport = data.Transport,
                GridLevels = data.GridLevels.ConvertAll(level => new GridLevelData
                {
                    CapacityUnits = level.CapacityUnits * factor,
                    LossPermille = level.LossPermille,
                    DaysPermille = level.DaysPermille,
                    Money = level.Money * factor,
                    Materials = Scaled(level.Materials, scales)
                }),
                Balance = Scaled(data.Balance, factor)
            };
        }

        private static List<RecipeAmount> Scaled(List<RecipeAmount> amounts, Dictionary<string, int> scales)
        {
            return amounts == null
                ? null
                : amounts.ConvertAll(amount => new RecipeAmount { Key = amount.Key, Amount = amount.Amount * scales[amount.Key] });
        }

        // Dengeye yeni bir para veya miktar alanı eklenirse buraya da yazılır.
        private static BalanceData Scaled(BalanceData source, int factor)
        {
            BalanceData balance = source.Copy();
            balance.SurveyMoney *= factor;
            balance.MarketMinOfferValue *= factor;
            balance.TaxIncomePerMillionPerPercent *= factor;
            balance.AidCostMilliPerMillion *= factor;
            balance.FoodMilliPerMillion *= factor;
            balance.GoodsMilliPerMillion *= factor;
            balance.FactorySpareMilli *= factor;
            balance.FactoryEnergyNeedMilli *= factor;
            balance.PopulationEnergyMilliPerMillion *= factor;
            return balance;
        }
    }
}
