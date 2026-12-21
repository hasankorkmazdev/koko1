using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Birliği olan bir şehir.
    public sealed class UnitPlace
    {
        public int City;
        public int Count;

        // Şehirde sayısı en çok olan şemanın simgesi ve rengi; eşitlikte o sayıya önce ulaşanın.
        public string Icon;
        public string Color;

        internal int MostUnits;
    }

    // Bir ülkenin birliklerinin şehirlere dağılımı; haritadaki kutular buradan çizilir. Eğitimdeki ve savaşan birlik de sayılır, yürüyen sayılmaz.
    public static class UnitPlaces
    {
        // Sıra, şehirdeki en eski birliğin kuruluş sırasıdır.
        public static List<UnitPlace> Of(WorldState world, int country)
        {
            var places = new List<UnitPlace>();
            var placeOfCity = new Dictionary<int, UnitPlace>();
            var countOfTemplate = new Dictionary<(int City, int Template), int>();
            foreach (MilitaryUnit unit in world.CountryUnits[country])
            {
                if (unit.March != null)
                {
                    continue;
                }

                UnitPlace place;
                if (!placeOfCity.TryGetValue(unit.City, out place))
                {
                    place = new UnitPlace { City = unit.City };
                    placeOfCity.Add(unit.City, place);
                    places.Add(place);
                }

                int same;
                countOfTemplate.TryGetValue((unit.City, unit.TemplateIndex), out same);
                same++;
                countOfTemplate[(unit.City, unit.TemplateIndex)] = same;
                place.Count++;
                if (same > place.MostUnits)
                {
                    place.MostUnits = same;
                    place.Icon = unit.Template.Icon;
                    place.Color = unit.Template.Color;
                }
            }

            return places;
        }
    }
}
