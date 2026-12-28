using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Assets/Data/Resources/map_dams.json dosyasının karşılığı: akarsulu şehirde barajın haritadaki yeri. Yalnızca görüntüdür.
    [Serializable]
    public sealed class DamSiteData
    {
        public string Building;
        public List<DamSite> Dams;
    }

    // Yer, gerçek barajın şehir içinde çizili en yakın nehre veya göle oturtulmuş halidir. Name ve Dam yalnızca okuyan içindir.
    [Serializable]
    public sealed class DamSite
    {
        public string Id;
        public string Name;
        public string Dam;
        public float Lon;
        public float Lat;
    }

    public static class DamSites
    {
        public static int[] Cities(DamSiteData data, string[] cityIds)
        {
            var cities = new int[data.Dams.Count];
            for (int i = 0; i < cities.Length; i++)
            {
                cities[i] = Array.IndexOf(cityIds, data.Dams[i].Id);
                if (cities[i] < 0)
                {
                    throw new InvalidOperationException("Baraj yeri bilinmeyen şehirde: " + data.Dams[i].Id);
                }
            }

            return cities;
        }

        // Yapımı bitmiş barajları işaretler; değişen varsa true döner.
        public static bool Refresh(WorldState world, int building, int[] cities, bool[] isBuilt)
        {
            bool isChanged = false;
            for (int i = 0; i < cities.Length; i++)
            {
                bool isBuiltNow = HasFinished(world, cities[i], building);
                isChanged |= isBuiltNow != isBuilt[i];
                isBuilt[i] = isBuiltNow;
            }

            return isChanged;
        }

        private static bool HasFinished(WorldState world, int city, int building)
        {
            for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
            {
                if (world.FacilityBuilding[slot] == building && world.FacilityBuildDays[slot] == 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
