using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Assets/Data/Resources/population.json dosyasının karşılığı: şehirlerin gerçek nüfusu ve verinin kaynağı.
    [Serializable]
    public sealed class PopulationData
    {
        public string GrowthSource;
        public List<PopulationSourceData> Sources;
        public List<CityPopulationData> Cities;
    }

    [Serializable]
    public sealed class PopulationSourceData
    {
        public string Country;
        public int GrowthPerMillionPerYear;
        public string Date;
        public string Source;
        public string Note;
    }

    [Serializable]
    public sealed class CityPopulationData
    {
        public string Id;
        public string Name;
        public long Population;
        public string Note;
    }

    public static class PopulationTable
    {
        private const long DaysPerYear = 365;

        // En yakın kişiye yuvarlanır; aşağı yuvarlansaydı küçük şehirler ülkesinin oranından yavaş büyürdü.
        public static long DailyGrowth(long people, long perMillionPerYear, long speedPermille)
        {
            const long Whole = EconomyDefinition.Million * EconomyDefinition.Permille * DaysPerYear;
            long change = people * perMillionPerYear * speedPermille;
            return (change + (change < 0 ? -Whole : Whole) / 2) / Whole;
        }

        // Nüfuslar şehir sırasıyla döner: haritadaki il sırası şehir sırasıdır.
        // Verisi eksik şehir hata verir; oyun sessizce yanlış sayıyla açılmaz.
        public static long[] ForCities(PopulationData data, string[] provinceIds, int cityCount)
        {
            var byId = new Dictionary<string, long>(data.Cities.Count);
            foreach (CityPopulationData city in data.Cities)
            {
                byId[city.Id] = city.Population;
            }

            var populations = new long[cityCount];
            for (int city = 0; city < cityCount; city++)
            {
                if (!byId.TryGetValue(provinceIds[city], out populations[city]))
                {
                    throw new InvalidOperationException("Nüfus verisi eksik: " + provinceIds[city]);
                }
            }

            return populations;
        }

        // Ülkelerin yıllık nüfus artışı, ülke sırasıyla; nüfusu azalan ülkede eksidir. Verisi eksik ülke hata verir.
        public static int[] GrowthForCountries(PopulationData data, string[] countries)
        {
            return Array.ConvertAll(countries, country =>
            {
                PopulationSourceData source = data.Sources.Find(item => item.Country == country);
                if (source == null || source.GrowthPerMillionPerYear == 0)
                {
                    throw new InvalidOperationException("Nüfus artış verisi eksik: " + country);
                }

                return source.GrowthPerMillionPerYear;
            });
        }
    }
}
