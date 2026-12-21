using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Assets/Data/Resources/deposits.json dosyasının karşılığı: bilinen yatakların ülke ve il payları.
    // Hesap docs/BALANCE.md 3. kuraldadır.
    [Serializable]
    public sealed class DepositData
    {
        public List<DepositResourceData> Resources;
    }

    // Yatak isteyen bir tesisin yatakları. Dünya kapasitesi 1. seviyede günlük üretimdir; barajda enerjidir.
    [Serializable]
    public sealed class DepositResourceData
    {
        public string Building;
        public long WorldCapacity;
        public List<DepositCountryData> Countries;
    }

    [Serializable]
    public sealed class DepositCountryData
    {
        public string Country;
        public int SharePermille;
        public List<DepositProvinceData> Provinces;
    }

    // Ad yalnızca okuyan içindir; eşleşme kimlikle yapılır.
    [Serializable]
    public sealed class DepositProvinceData
    {
        public string Id;
        public string Name;
        public int SharePermille;
    }

    public static class DepositTable
    {
        private const int Permille = EconomyDefinition.Permille;
        private const int HalfPermille = Permille / 2;

        // Şehir başına yatak yoğunluğu (binde): [şehir * tesis türü sayısı + tesis türü]. 0 yatak yok demektir.
        // Yoğunluk küsüratsızdır: en yakın tam sayıya yuvarlanır, en az 1'dir.
        // Veri yanlışsa hata verir; oyun sessizce yanlış yatakla açılmaz.
        public static int[] ForCities(EconomyDefinition definition, DepositData data, string[] countries, byte[] provinceCountry, string[] provinceIds, int cityCount)
        {
            var cityById = new Dictionary<string, int>(cityCount, StringComparer.Ordinal);
            for (int city = 0; city < cityCount; city++)
            {
                cityById[provinceIds[city]] = city;
            }

            var densities = new int[cityCount * definition.BuildingCount];
            foreach (DepositResourceData resource in data.Resources)
            {
                int building = DepositBuilding(definition, resource.Building);
                long baseMilliPerDay = BaseMilliPerDay(definition, building);
                long worldMilliPerDay = WorldMilliPerDay(definition, resource);
                int countryShares = 0;

                foreach (DepositCountryData country in resource.Countries)
                {
                    int countryIndex = Array.IndexOf(countries, country.Country);
                    if (countryIndex < 0)
                    {
                        throw new InvalidOperationException("Yatak verisinde bilinmeyen ülke: " + resource.Building + " " + country.Country);
                    }

                    countryShares += country.SharePermille;
                    int provinceShares = 0;
                    foreach (DepositProvinceData province in country.Provinces)
                    {
                        int city;
                        if (!cityById.TryGetValue(province.Id, out city) || provinceCountry[city] != countryIndex)
                        {
                            throw new InvalidOperationException("Yatak ili bu ülkede değil: " + resource.Building + " " + country.Country + " " + province.Id);
                        }

                        int index = city * definition.BuildingCount + building;
                        if (densities[index] != 0)
                        {
                            throw new InvalidOperationException("Yatak iki kez yazılmış: " + resource.Building + " " + province.Id);
                        }

                        provinceShares += province.SharePermille;
                        long milliPerDay = worldMilliPerDay * country.SharePermille / Permille * province.SharePermille / Permille;
                        long exact = milliPerDay * Permille / baseMilliPerDay;
                        densities[index] = (int)Math.Max(Permille, (exact + HalfPermille) / Permille * Permille);
                    }

                    if (provinceShares != Permille)
                    {
                        throw new InvalidOperationException("İl payları bine tamamlanmıyor: " + resource.Building + " " + country.Country + " " + provinceShares);
                    }
                }

                if (countryShares != Permille)
                {
                    throw new InvalidOperationException("Ülke payları bine tamamlanmıyor: " + resource.Building + " " + countryShares);
                }
            }

            return densities;
        }

        // Tesisin 1. seviyede, yoğunluk 1'de bir günlük üretimi.
        public static long BaseMilliPerDay(EconomyDefinition definition, int building)
        {
            int recipe = definition.BuildingDefaultRecipe(building);
            return definition.Kinds[recipe] == RecipeKind.Energy
                ? definition.EnergyMilliPerDay[recipe]
                : definition.OutputMilliPerDay[definition.OutputStart[recipe]];
        }

        public static long WorldMilliPerDay(EconomyDefinition definition, DepositResourceData resource)
        {
            int recipe = definition.BuildingDefaultRecipe(definition.BuildingIndex(resource.Building));
            int scale = definition.Kinds[recipe] == RecipeKind.Energy
                ? definition.QuantityBase
                : definition.ResourceScale[definition.OutputResource[definition.OutputStart[recipe]]];
            return resource.WorldCapacity * EconomyDefinition.MilliPerUnit * scale;
        }

        private static int DepositBuilding(EconomyDefinition definition, string key)
        {
            for (int building = 0; building < definition.BuildingCount; building++)
            {
                if (definition.BuildingKeys[building] == key)
                {
                    if (!definition.BuildingNeedsDeposit[building] || definition.BuildingEveryCity[building])
                    {
                        throw new InvalidOperationException("Yatağı olamayacak tesis: " + key);
                    }

                    return building;
                }
            }

            throw new InvalidOperationException("Yatak verisinde bilinmeyen tesis: " + key);
        }
    }
}
