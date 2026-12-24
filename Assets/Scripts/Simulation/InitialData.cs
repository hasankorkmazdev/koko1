using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Ülkelerin oyuna neyle başladığı: Assets/Data/Resources/InitialData. Kurallar docs/INITIAL_DATA.md dosyasındadır.
    // default.json herkes içindir; ülke kodunu taşıyan dosya (ör. TR.json) yalnızca farklı olanı yazar.
    // Para ve stok 1'lik yazılır, dünyaya konurken QuantityBase ile çarpılır.
    [Serializable]
    public sealed class InitialCountryData
    {
        public const long NotSet = -1;

        // Çekirdek toprak: il kodları. Şehir oyun başında ülkenin olmayabilir. Yazılmazsa ülkenin başladığı bütün şehirler.
        public List<string> Core;

        public long Money = NotSet;

        // Ülkenin bütün şehirleri bu vergi ve memnuniyetle başlar.
        public int TaxPercent = (int)NotSet;
        public int SatisfactionPercent = (int)NotSet;

        // Stok ülkenin nüfusuna göredir: milyon kişi başına miktar. Yazılmayan kaynağın stoğu yoktur.
        public List<InitialStock> StockPerMillion;

        // Miktarı ülkeye özel yazılan kaynaklar; nüfusa bakılmaz, yukarıdakinin yerine geçer. Askeri ürünler buraya yazılır.
        public List<InitialStock> Stock;
        public List<UnitTemplateData> Templates;
        public List<InitialUnit> Units;

        // Her ülke için şarttır; yazılmazsa oyun açılmaz.
        public List<InitialFacility> Facilities;
    }

    [Serializable]
    public sealed class InitialStock
    {
        public string Key;
        public long Units;
    }

    // Eğitimi bitmiş ve ekipmanı tam birlikler. City il kodudur (ör. TR-06) veya "capital".
    [Serializable]
    public sealed class InitialUnit
    {
        public string Template;
        public string City;
        public int Count;
    }

    // Çalışır halde bir tesis. Recipe boşsa ilk ürün, Level yoksa 1. seviye. Progress sonraki seviyeye ilerlemedir, yüzde.
    [Serializable]
    public sealed class InitialFacility
    {
        public string City;
        public string Building;
        public string Recipe;
        public int Level;
        public int Progress;
    }

    // Veri yanlışsa hata verir; oyun sessizce yanlış başlangıçla açılmaz.
    public static class InitialData
    {
        public const string SharedName = "default";
        public const string CapitalCity = "capital";
        private const int FullPercent = 100;
        private const long PeoplePerMillion = 1000000;

        // Dosya adı -> içerik. Dönen dizinin sırası ülkelerinkiyle aynıdır.
        public static InitialCountryData[] ForCountries(Dictionary<string, InitialCountryData> files, string[] countries)
        {
            InitialCountryData shared;
            if (!files.TryGetValue(SharedName, out shared))
            {
                throw Error(SharedName, "dosya yok");
            }

            if (shared.Money < 0 || shared.TaxPercent < 0 || shared.SatisfactionPercent < 0 || !IsWritten(shared.StockPerMillion))
            {
                throw Error(SharedName, "Money, TaxPercent, SatisfactionPercent ve StockPerMillion yazılmalı");
            }

            foreach (string name in files.Keys)
            {
                if (name != SharedName && Array.IndexOf(countries, name) < 0)
                {
                    throw Error(name, "haritada böyle bir ülke yok");
                }
            }

            return Array.ConvertAll(countries, country =>
            {
                InitialCountryData own;
                InitialCountryData merged = Merge(shared, files.TryGetValue(country, out own) ? own : new InitialCountryData());
                if (!IsWritten(merged.Facilities))
                {
                    throw Error(country, "Facilities yazılmalı");
                }

                return merged;
            });
        }

        // Ülkenin yazdığı stok ve şemalar ortak olanların üstüne biner; birlik ve tesis listesi yazılmışsa bütünüyle onunki geçerlidir.
        // Stok ve şema listesi dosyalarda hiç yazılmamışsa boş gelir, null gelmez.
        public static InitialCountryData Merge(InitialCountryData shared, InitialCountryData own)
        {
            return new InitialCountryData
            {
                Core = IsWritten(own.Core) ? own.Core : shared.Core,
                Money = own.Money >= 0 ? own.Money : shared.Money,
                TaxPercent = own.TaxPercent != InitialCountryData.NotSet ? own.TaxPercent : shared.TaxPercent,
                SatisfactionPercent = own.SatisfactionPercent != InitialCountryData.NotSet ? own.SatisfactionPercent : shared.SatisfactionPercent,
                StockPerMillion = Overlaid(shared.StockPerMillion, own.StockPerMillion, stock => stock.Key),
                Stock = Overlaid(shared.Stock, own.Stock, stock => stock.Key),
                Templates = Overlaid(shared.Templates, own.Templates, template => template.Name),
                Units = IsWritten(own.Units) ? own.Units : shared.Units,
                Facilities = IsWritten(own.Facilities) ? own.Facilities : shared.Facilities
            };
        }

        // Başkentler ve kıyılar belli olduktan sonra, oyun başında bir kez çağrılır.
        public static void Apply(EconomyDefinition economy, MilitaryDefinition military, WorldState world, string[] countries, string[] cityIds, InitialCountryData[] data)
        {
            var cityById = new Dictionary<string, int>(world.CityCount, StringComparer.Ordinal);
            for (int city = 0; city < world.CityCount; city++)
            {
                cityById[cityIds[city]] = city;
            }

            for (int country = 0; country < countries.Length; country++)
            {
                SetCore(world, countries, country, cityById, data[country]);
                SetTaxAndSatisfaction(economy, world, countries, country, data[country]);
                SetMoneyAndStock(economy, world, countries, country, data[country]);
                UnitTemplateCommands.AddStarting(military, world, country, data[country].Templates);
                AddUnits(military, world, countries, country, cityById, data[country]);
                SetFacilities(economy, world, countries, country, cityById, data[country]);
            }
        }

        private static void SetCore(WorldState world, string[] countries, int country, Dictionary<string, int> cityById, InitialCountryData data)
        {
            if (!IsWritten(data.Core))
            {
                for (int i = world.CountryCityStart[country]; i < world.CountryCityStart[country + 1]; i++)
                {
                    world.CoreCities[country * world.CityCount + world.CountryCities[i]] = true;
                }

                return;
            }

            foreach (string id in data.Core)
            {
                int city;
                if (!cityById.TryGetValue(id, out city))
                {
                    throw Error(countries[country], "çekirdek şehir haritada yok: " + id);
                }

                world.CoreCities[country * world.CityCount + city] = true;
            }
        }

        private static void SetTaxAndSatisfaction(EconomyDefinition economy, WorldState world, string[] countries, int country, InitialCountryData data)
        {
            BalanceData balance = economy.Balance;
            if (data.TaxPercent < 0 || data.TaxPercent > balance.TaxMaxPercent || data.TaxPercent % balance.TaxStepPercent != 0)
            {
                throw Error(countries[country], "vergi geçersiz: " + data.TaxPercent);
            }

            if (data.SatisfactionPercent < 0 || data.SatisfactionPercent > FullPercent)
            {
                throw Error(countries[country], "memnuniyet geçersiz: " + data.SatisfactionPercent);
            }

            for (int i = world.CountryCityStart[country]; i < world.CountryCityStart[country + 1]; i++)
            {
                int city = world.CountryCities[i];
                world.CityTaxPercent[city] = data.TaxPercent;
                world.CityNextTaxPercent[city] = data.TaxPercent;
                world.Satisfaction[city] = data.SatisfactionPercent * EconomyDefinition.Permille / FullPercent;
            }
        }

        private static void SetMoneyAndStock(EconomyDefinition economy, WorldState world, string[] countries, int country, InitialCountryData data)
        {
            world.Money[country] = data.Money * economy.QuantityBase * EconomyDefinition.MilliPerUnit;
            for (int resource = 0; resource < economy.ResourceCount; resource++)
            {
                SetStock(economy, world, country, resource, 0);
            }

            foreach (InitialStock stock in data.StockPerMillion)
            {
                long units = stock.Units * world.CountryPopulation[country] / PeoplePerMillion;
                SetStock(economy, world, country, StockResource(economy, countries[country], stock), units);
            }

            foreach (InitialStock stock in data.Stock)
            {
                SetStock(economy, world, country, StockResource(economy, countries[country], stock), stock.Units);
            }
        }

        private static int StockResource(EconomyDefinition economy, string country, InitialStock stock)
        {
            int resource = Array.IndexOf(economy.ResourceKeys, stock.Key);
            if (resource < 0 || stock.Units < 0)
            {
                throw Error(country, "stok geçersiz: " + stock.Key);
            }

            return resource;
        }

        private static void SetStock(EconomyDefinition economy, WorldState world, int country, int resource, long units)
        {
            world.Stock[country * world.ResourceCount + resource] = units * economy.ResourceScale[resource] * EconomyDefinition.MilliPerUnit;
        }

        private static void AddUnits(MilitaryDefinition military, WorldState world, string[] countries, int country, Dictionary<string, int> cityById, InitialCountryData data)
        {
            if (data.Units == null)
            {
                return;
            }

            foreach (InitialUnit unit in data.Units)
            {
                int template = world.CountryTemplates[country].FindIndex(item => item.Name == unit.Template && !item.IsGarrison);
                if (template < 0 || unit.Count < 0)
                {
                    throw Error(countries[country], "birlik geçersiz: " + unit.Template);
                }

                int city = CityOf(world, countries, country, cityById, unit.City);
                for (int i = 0; i < unit.Count; i++)
                {
                    UnitCommands.AddReady(military, world, country, template, city);
                }
            }
        }

        private static void SetFacilities(EconomyDefinition economy, WorldState world, string[] countries, int country, Dictionary<string, int> cityById, InitialCountryData data)
        {
            foreach (InitialFacility facility in data.Facilities)
            {
                int city = CityOf(world, countries, country, cityById, facility.City);
                int building = Array.IndexOf(economy.BuildingKeys, facility.Building);
                int recipe = building < 0 ? WorldState.NoRecipe
                    : string.IsNullOrEmpty(facility.Recipe) ? economy.BuildingDefaultRecipe(building)
                    : Array.IndexOf(economy.RecipeKeys, facility.Recipe);
                int level = Math.Max(1, facility.Level);
                string name = facility.City + " " + facility.Building + " " + facility.Recipe;
                if (building < 0 || !FitsBuilding(economy, building, recipe, facility.Recipe) || level > economy.Balance.MaxFacilityLevel
                    || facility.Progress < 0 || facility.Progress > FullPercent)
                {
                    throw Error(countries[country], "tesis geçersiz: " + name);
                }

                BuildBlock block = FacilityCommands.PlaceReady(economy, world, city, building, recipe, level, facility.Progress);
                if (block != BuildBlock.None)
                {
                    throw Error(countries[country], "tesis kurulamaz (" + block + "): " + name);
                }
            }

            for (int i = world.CountryCityStart[country]; i < world.CountryCityStart[country + 1]; i++)
            {
                FacilityCommands.RecomputeKombina(economy, world, world.CountryCities[i]);
            }
        }

        // Liman ve havaalanının ürünü yoktur; onlara ürün yazılması hatadır.
        private static bool FitsBuilding(EconomyDefinition economy, int building, int recipe, string writtenRecipe)
        {
            if (economy.BuildingDefaultRecipe(building) == WorldState.NoRecipe)
            {
                return string.IsNullOrEmpty(writtenRecipe);
            }

            return recipe >= 0 && economy.RecipeBuilding[recipe] == building;
        }

        private static int CityOf(WorldState world, string[] countries, int country, Dictionary<string, int> cityById, string id)
        {
            int city;
            if (id == CapitalCity)
            {
                city = world.CountryCapital[country];
            }
            else if (id == null || !cityById.TryGetValue(id, out city))
            {
                city = WorldState.NoCity;
            }

            if (city == WorldState.NoCity || world.CityOwner[city] != country)
            {
                throw Error(countries[country], "şehir bu ülkede değil: " + id);
            }

            return city;
        }

        private static List<T> Overlaid<T>(List<T> shared, List<T> own, Func<T, string> keyOf)
        {
            List<T> result = shared != null ? new List<T>(shared) : new List<T>();
            if (own != null)
            {
                foreach (T item in own)
                {
                    int index = result.FindIndex(other => keyOf(other) == keyOf(item));
                    if (index < 0)
                    {
                        result.Add(item);
                    }
                    else
                    {
                        result[index] = item;
                    }
                }
            }

            return result;
        }

        // JsonUtility yazılmamış listeyi boş da getirebilir; ikisi aynı sayılır.
        private static bool IsWritten<T>(List<T> list)
        {
            return list != null && list.Count > 0;
        }

        private static InvalidOperationException Error(string file, string message)
        {
            return new InvalidOperationException("InitialData/" + file + ": " + message);
        }
    }
}
