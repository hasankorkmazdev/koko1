using System.Collections.Generic;

namespace GeoWar.Simulation
{
    public struct ArmyNeeds
    {
        public long FoodMilli;
        public long FuelMilli;
        public long AmmoMilli;
    }

    // Ordunun o günkü ihtiyacının karşılanan oranları; savaştaki güç buna göre düşer.
    public struct ArmySupply
    {
        public static readonly ArmySupply Full = new ArmySupply
        {
            FoodPermille = EconomyDefinition.Permille,
            FuelPermille = EconomyDefinition.Permille,
            AmmoPermille = EconomyDefinition.Permille
        };

        public int FoodPermille;
        public int FuelPermille;
        public int AmmoPermille;
    }

    // Ordunun günlük sarfı: docs/MILITARY.md 5 ve docs/WAR.md 6. Mühimmatı yalnızca savaşan birlik ve garnizon harcar.
    public static class UnitSupply
    {
        // Eğitimdeki birlik de yer ve yakar. Garnizon her şehirde durur ve yalnızca gıda harcar.
        public static ArmyNeeds DailyNeeds(MilitaryDefinition military, WorldState world, int country)
        {
            var needs = new ArmyNeeds();
            List<MilitaryUnit> units = world.CountryUnits[country];
            for (int i = 0; i < units.Count; i++)
            {
                needs.FoodMilli += military.FoodMilliOf(units[i]);
                needs.FuelMilli += military.FuelMilliOf(units[i]);
                needs.AmmoMilli += units[i].Battle != null ? military.AmmoMilliOf(units[i]) : 0;
            }

            for (int i = 0; i < world.Battles.Count; i++)
            {
                if (world.Battles[i].Defender == country)
                {
                    needs.AmmoMilli += CityGarrisons.StatsOf(military, world, world.Battles[i].City, ArmySupply.Full).AmmoMilli;
                }
            }

            int cities = world.CountryCityStart[country + 1] - world.CountryCityStart[country];
            List<UnitTemplate> templates = world.CountryTemplates[country];
            for (int i = 0; i < templates.Count; i++)
            {
                if (templates[i].IsGarrison)
                {
                    needs.FoodMilli += military.FoodMilliOf(templates[i].Counts, cities);
                }
            }

            return needs;
        }
    }
}
