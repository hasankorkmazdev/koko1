using System.Collections.Generic;
using GeoWar.Simulation;

namespace GeoWar.Game
{
    // Şehir panelindeki tesis kutularının görüntü sırası: aynı tür tesisler yan yana, boş slotlar sonda.
    // Slotların simülasyondaki yeri değişmez.
    public static class SlotOrder
    {
        public static void Collect(WorldState world, int city, List<int> slots)
        {
            slots.Clear();
            for (int slot = world.CitySlotStart[city]; slot < world.CitySlotStart[city + 1]; slot++)
            {
                slots.Add(slot);
            }

            slots.Sort((a, b) => Compare(world, a, b));
        }

        private static int Compare(WorldState world, int a, int b)
        {
            int buildingA = world.FacilityBuilding[a];
            int buildingB = world.FacilityBuilding[b];
            if (buildingA == buildingB)
            {
                return a.CompareTo(b);
            }

            if (buildingA == WorldState.NoBuilding || buildingB == WorldState.NoBuilding)
            {
                return buildingA == WorldState.NoBuilding ? 1 : -1;
            }

            return buildingA.CompareTo(buildingB);
        }
    }
}
