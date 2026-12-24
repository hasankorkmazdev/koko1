using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Bir şehrin vergisi: bugün uygulanan oran ve o orandan günlük gelir. Tavizdeki şehirde ikisi de sıfırdır.
    public struct CityTax
    {
        public int City;
        public int Percent;
        public int NextPercent;
        public int ConcessionDays;
        public long People;
        public long IncomeMilli;
    }

    // Hazine ekranının sorgusu. Ekran açıkken gün başına bir kez okunur; hesap döngüsünde çağrılmaz.
    public static class TaxReport
    {
        private static readonly Comparison<CityTax> HighestIncomeFirst = CompareRows;

        // Ülkenin şehirlerini en çok vergi verenden başlayarak listeler.
        public static void CollectCities(EconomyDefinition definition, WorldState world, int country, List<CityTax> rows)
        {
            rows.Clear();
            int end = world.CountryCityStart[country + 1];
            for (int i = world.CountryCityStart[country]; i < end; i++)
            {
                int city = world.CountryCities[i];
                if (world.CityOwner[city] != country)
                {
                    continue;
                }

                int percent = TaxCommands.EffectivePercent(world, city);
                long people = world.Population[city];
                rows.Add(new CityTax
                {
                    City = city,
                    Percent = percent,
                    NextPercent = world.CityNextTaxPercent[city],
                    ConcessionDays = world.CityConcessionDays[city],
                    People = people,
                    IncomeMilli = TaxCommands.DailyIncomeMilli(definition.Balance, people, percent)
                });
            }

            rows.Sort(HighestIncomeFirst);
        }

        // Gelirler eşitse kalabalık şehir önce gelir; o da eşitse sıra şehir numarasıyla sabit kalır.
        private static int CompareRows(CityTax a, CityTax b)
        {
            int byIncome = b.IncomeMilli.CompareTo(a.IncomeMilli);
            if (byIncome != 0)
            {
                return byIncome;
            }

            int byPeople = b.People.CompareTo(a.People);
            return byPeople != 0 ? byPeople : a.City.CompareTo(b.City);
        }
    }
}
