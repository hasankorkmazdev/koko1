using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Bir santral türünün ülkedeki durumu. Üretim, son biten günün gerçek üretimidir.
    public struct EnergyPlantRow
    {
        public int Building;
        public int Working;
        public int Stopped;
        public int Upgrading;
        public int UnderConstruction;
        public int Demolishing;
        public long ProducedMilli;
    }

    // Enerji ekranının sorguları. Ekran açıkken gün başına bir kez okunur; hesap döngüsünde çağrılmaz.
    public static class EnergyReport
    {
        private const int Permille = EconomyDefinition.Permille;

        // Kapasitenin üstünde kalıp boşa giden enerji.
        public static long WastedMilli(WorldState world, int country)
        {
            return Math.Max(0, world.EnergyProducedMilli[country] - world.GridCapacityMilli[country]);
        }

        // Kapasiteden geçip yolda kaybolan enerji.
        public static long LostMilli(WorldState world, int country)
        {
            return Math.Max(0, world.EnergyProducedMilli[country] - WastedMilli(world, country) - world.EnergyDeliveredMilli[country]);
        }

        public static int[] EnergyBuildings(EconomyDefinition definition)
        {
            var buildings = new List<int>();
            for (int building = 0; building < definition.BuildingKeys.Length; building++)
            {
                int recipe = definition.BuildingDefaultRecipe(building);
                if (recipe != WorldState.NoRecipe && definition.Kinds[recipe] == RecipeKind.Energy)
                {
                    buildings.Add(building);
                }
            }

            return buildings.ToArray();
        }

        // Satırlar verilen tür sırasıyla döner; hiç kurulmamış tür de satırda kalır.
        public static void CollectPlants(EconomyDefinition definition, WorldState world, int country, int[] buildings, EnergyPlantRow[] rows)
        {
            for (int i = 0; i < buildings.Length; i++)
            {
                rows[i] = new EnergyPlantRow { Building = buildings[i] };
            }

            int end = world.CountryFacilityStart[country + 1];
            for (int i = world.CountryFacilityStart[country]; i < end; i++)
            {
                int facility = world.CountrySlots[i];
                int row = Array.IndexOf(buildings, world.FacilityBuilding[facility]);
                if (row >= 0)
                {
                    AddPlant(definition, world, facility, ref rows[row]);
                }
            }
        }

        // Çok üreten üstte durur; üretmeyenlerden kurulu olanlar önce gelir, eşitlikte sıra korunur.
        public static void SortByOutput(EnergyPlantRow[] rows)
        {
            for (int i = 1; i < rows.Length; i++)
            {
                EnergyPlantRow row = rows[i];
                int at = i;
                while (at > 0 && ComesBefore(row, rows[at - 1]))
                {
                    rows[at] = rows[at - 1];
                    at--;
                }

                rows[at] = row;
            }
        }

        private static bool ComesBefore(EnergyPlantRow row, EnergyPlantRow other)
        {
            return row.ProducedMilli != other.ProducedMilli
                ? row.ProducedMilli > other.ProducedMilli
                : IsBuilt(row) && !IsBuilt(other);
        }

        private static bool IsBuilt(EnergyPlantRow row)
        {
            return row.Working + row.Stopped + row.Upgrading + row.UnderConstruction + row.Demolishing > 0;
        }

        private static void AddPlant(EconomyDefinition definition, WorldState world, int facility, ref EnergyPlantRow row)
        {
            if (world.FacilityDemolishDays[facility] > 0)
            {
                row.Demolishing++;
                return;
            }

            if (world.FacilityBuildDays[facility] > 0)
            {
                row.UnderConstruction++;
                return;
            }

            if (FacilityCommands.IsUpgrading(world, facility))
            {
                row.Upgrading++;
                return;
            }

            if (world.FacilityAlarm[facility] != WorldState.AlarmNone || world.FacilityPaused[facility])
            {
                row.Stopped++;
                return;
            }

            row.Working++;
            int speed = EconomySimulator.InputSpeedPermille(definition, world, world.FacilityCity[facility], world.FacilityBuilding[facility], world.FacilityLevel[facility], Permille);
            row.ProducedMilli += definition.EnergyMilliPerDay[world.FacilityRecipe[facility]] * speed / Permille;
        }
    }
}
