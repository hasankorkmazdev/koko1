using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Fabrikalar ekranının bölümleri, ekrandaki sırayla.
    public enum FacilitySection : byte
    {
        Stopped,
        Ready,
        Working
    }

    // Tesisleri durduran bir kaynak ve onu bekleyen tesis sayısı.
    public struct FacilityShortage
    {
        public int Resource;
        public int Facilities;
    }

    // Ülkedeki bir tesis türünün toplam durumu. Bir tesis birden çok sayıda yer alabilir: duran tesis geliştirmeye de hazır olabilir.
    public sealed class FacilityGroup
    {
        public int Building;
        public int Total;

        // Girdisi veya bakımı eksik olduğu için duranlar.
        public int Stopped;

        // Şehrinin üretimi durduğu için kendiliğinden geçecek olanlar.
        public int Waiting;
        public int Ready;
        public int Upgrading;
        public int Constructing;
        public int Demolishing;
        public int Paused;

        // Tesisleri durduran kaynaklar; en çok tesisi durduran önce.
        public readonly List<FacilityShortage> Missing = new List<FacilityShortage>();

        public FacilitySection Section
        {
            get { return Stopped > 0 ? FacilitySection.Stopped : Ready > 0 ? FacilitySection.Ready : FacilitySection.Working; }
        }

        // Türün bölümündeki sırasını belirleyen sayı.
        public int SectionCount
        {
            get { return Section == FacilitySection.Stopped ? Stopped : Section == FacilitySection.Ready ? Ready : Total; }
        }
    }

    // Tesisleri şehir şehir değil tür tür toplar. Ekran açıkken gün başına bir kez okunur; hesap döngüsünde çağrılmaz.
    public static class FacilityOverview
    {
        // Ülkede en az bir tesisi olan türler; önce bölüme, bölümün içinde sayıya göre.
        public static void Collect(EconomyDefinition definition, WorldState world, int country, List<FacilityGroup> groups)
        {
            groups.Clear();
            var byBuilding = new FacilityGroup[definition.BuildingCount];
            int end = world.CountryFacilityStart[country + 1];
            for (int i = world.CountryFacilityStart[country]; i < end; i++)
            {
                int slot = world.CountrySlots[i];
                int building = world.FacilityBuilding[slot];
                if (building == WorldState.NoBuilding)
                {
                    continue;
                }

                FacilityGroup group = byBuilding[building];
                if (group == null)
                {
                    group = new FacilityGroup { Building = building };
                    byBuilding[building] = group;
                    groups.Add(group);
                }

                group.Total++;
                group.Waiting += world.FacilityAlarm[slot] == WorldState.AlarmStopped ? 1 : 0;
                group.Ready += FacilityCommands.IsReadyToUpgrade(definition, world, slot) ? 1 : 0;
                group.Upgrading += world.FacilityUpgradeDays[slot] > 0 ? 1 : 0;
                bool isDemolishing = world.FacilityDemolishDays[slot] > 0;
                group.Demolishing += isDemolishing ? 1 : 0;
                group.Constructing += world.FacilityBuildDays[slot] > 0 && !isDemolishing ? 1 : 0;
                group.Paused += world.FacilityPaused[slot] ? 1 : 0;
                if (world.FacilityAlarm[slot] == WorldState.AlarmActive)
                {
                    group.Stopped++;
                    AddMissing(group.Missing, world.FacilityMissing[slot]);
                }
            }

            foreach (FacilityGroup group in groups)
            {
                group.Missing.Sort((a, b) => Order(b.Facilities - a.Facilities, a.Resource - b.Resource));
            }

            groups.Sort((a, b) => a.Section != b.Section
                ? a.Section.CompareTo(b.Section)
                : Order(b.SectionCount - a.SectionCount, a.Building - b.Building));
        }

        // Türün tesisleri: önce duranlar, sonra geliştirmeye hazır olanlar, sonra diğerleri; eşitlikte şehir sırası korunur.
        public static void CollectSlots(EconomyDefinition definition, WorldState world, int country, int building, List<int> slots)
        {
            slots.Clear();
            int end = world.CountryFacilityStart[country + 1];
            foreach (FacilitySection section in new[] { FacilitySection.Stopped, FacilitySection.Ready, FacilitySection.Working })
            {
                for (int i = world.CountryFacilityStart[country]; i < end; i++)
                {
                    int slot = world.CountrySlots[i];
                    if (world.FacilityBuilding[slot] == building && SectionOf(definition, world, slot) == section)
                    {
                        slots.Add(slot);
                    }
                }
            }
        }

        private static void AddMissing(List<FacilityShortage> missing, int resource)
        {
            int index = missing.FindIndex(item => item.Resource == resource);
            if (index < 0)
            {
                missing.Add(new FacilityShortage { Resource = resource, Facilities = 1 });
            }
            else
            {
                missing[index] = new FacilityShortage { Resource = resource, Facilities = missing[index].Facilities + 1 };
            }
        }

        private static FacilitySection SectionOf(EconomyDefinition definition, WorldState world, int slot)
        {
            if (world.FacilityAlarm[slot] == WorldState.AlarmActive)
            {
                return FacilitySection.Stopped;
            }

            return FacilityCommands.IsReadyToUpgrade(definition, world, slot) ? FacilitySection.Ready : FacilitySection.Working;
        }

        private static int Order(int first, int second)
        {
            return first != 0 ? first : second;
        }
    }
}
