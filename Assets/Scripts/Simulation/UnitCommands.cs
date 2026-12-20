using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    public enum UnitBlock : byte
    {
        None,
        NoTemplate,
        NotOwnCity,
        CityInRebellion,
        NoPeople
    }

    // Birlik kurma ve günlük ekipman tamamlama: docs/MILITARY.md 4 ve 6.
    public static class UnitCommands
    {
        public static UnitBlock CheckRaise(MilitaryDefinition military, WorldState world, int country, int templateIndex, int city, int count)
        {
            List<UnitTemplate> templates = world.CountryTemplates[country];
            if (templateIndex < 0 || templateIndex >= templates.Count || templates[templateIndex].IsGarrison || count < 1 || count > military.MaxUnitsPerOrder)
            {
                return UnitBlock.NoTemplate;
            }

            if (city < 0 || city >= world.CityCount || world.CityOwner[city] != country)
            {
                return UnitBlock.NotOwnCity;
            }

            if (world.CityRebellionDays[city] > 0)
            {
                return UnitBlock.CityInRebellion;
            }

            // Şehir boşalmaz: en az bir kişi kalır.
            return military.PeopleOf(templates[templateIndex].Counts) * count < world.Population[city] ? UnitBlock.None : UnitBlock.NoPeople;
        }

        // Aynı şemadan istenen sayıda birlik kurar. Askerler şehrin nüfusundan düşer; ekipman stokta ne varsa o kadar alınır.
        public static bool TryRaise(MilitaryDefinition military, WorldState world, int country, int templateIndex, int city, int count)
        {
            if (CheckRaise(military, world, country, templateIndex, city, count) != UnitBlock.None)
            {
                return false;
            }

            UnitTemplate template = world.CountryTemplates[country][templateIndex];
            long people = military.PeopleOf(template.Counts) * count;
            world.Population[city] -= people;
            world.CountryPopulation[country] -= people;

            for (int i = 0; i < count; i++)
            {
                MilitaryUnit unit = Add(military, world, country, templateIndex, city);
                unit.TrainingDays = OrderCosts.TrainingDays(military, world, city);
                TakeEquipment(military, world, country, unit);
            }

            return true;
        }

        // Oyun başındaki birlik: eğitimi bitmiş, ekipmanı tamdır. Askeri nüfustan, ekipmanı stoktan düşmez.
        public static void AddReady(MilitaryDefinition military, WorldState world, int country, int templateIndex, int city)
        {
            MilitaryUnit unit = Add(military, world, country, templateIndex, city);
            for (int i = 0; i < unit.Equipment.Length; i++)
            {
                unit.Equipment[i] = (int)military.EquipmentOf(unit.Template.Counts, i);
            }
        }

        // Gün bitince, savaşlar hesaplandıktan sonra çağrılır: eğitim ve yürüyüş ilerler, duran birlik dinlenir.
        // Eksik ekipman stoktan tamamlanır, önce kurulan birlik önce alır. Savaşan birlik ne dinlenir ne tamamlanır.
        public static void AdvanceDay(MilitaryDefinition military, WorldState world)
        {
            for (int country = 0; country < world.CountryCount; country++)
            {
                List<MilitaryUnit> units = world.CountryUnits[country];
                for (int i = 0; i < units.Count; i++)
                {
                    MilitaryUnit unit = units[i];
                    unit.TrainingDays = Math.Max(0, unit.TrainingDays - 1);
                    if (unit.Battle != null)
                    {
                        continue;
                    }

                    if (unit.March == null)
                    {
                        ReturnFromLostCity(world, country, unit);
                        Rest(military, world, country, unit);
                    }

                    TakeEquipment(military, world, country, unit);
                }

                UnitMarchCommands.AdvanceDay(military, world, country);
            }

            CityBattles.GatherDefenders(military, world);
        }

        // Şemadan kurulmuş birlik sayısı.
        public static int CountOf(WorldState world, int country, int templateIndex)
        {
            int count = 0;
            foreach (MilitaryUnit unit in world.CountryUnits[country])
            {
                if (unit.TemplateIndex == templateIndex)
                {
                    count++;
                }
            }

            return count;
        }

        // Şehri elden çıkan birlik başkente çekilir. Ülkenin hiç şehri kalmadıysa olduğu yerde kalır.
        private static void ReturnFromLostCity(WorldState world, int country, MilitaryUnit unit)
        {
            int capital = world.CountryCapital[country];
            if (world.CityOwner[unit.City] != country && capital != WorldState.NoCity)
            {
                unit.City = capital;
            }
        }

        // Kendi şehrinde duran birlik dayanıklılık kazanır ve savaşta eksilen askerini o şehrin halkından tamamlar.
        private static void Rest(MilitaryDefinition military, WorldState world, int country, MilitaryUnit unit)
        {
            if (world.CityOwner[unit.City] != country)
            {
                return;
            }

            int step = military.Battle.RestPermillePerDay;
            unit.EndurancePerMillion = (int)Math.Min(EconomyDefinition.Million, unit.EndurancePerMillion + EconomyDefinition.Million * step / EconomyDefinition.Permille);

            long full = military.PeopleOf(unit.Template.Counts);
            if (unit.People >= full || world.CityRebellionDays[unit.City] > 0)
            {
                return;
            }

            long joining = Math.Min(full - unit.People, Math.Max(1, full * step / EconomyDefinition.Permille));
            joining = Math.Max(0, Math.Min(joining, world.Population[unit.City] - 1));
            unit.People += joining;
            world.Population[unit.City] -= joining;
            world.CountryPopulation[country] -= joining;
        }

        private static MilitaryUnit Add(MilitaryDefinition military, WorldState world, int country, int templateIndex, int city)
        {
            UnitTemplate template = world.CountryTemplates[country][templateIndex];
            template.LastNumber++;
            var unit = new MilitaryUnit
            {
                Template = template,
                TemplateIndex = templateIndex,
                Number = template.LastNumber,
                City = city,
                People = military.PeopleOf(template.Counts),
                EndurancePerMillion = (int)EconomyDefinition.Million,
                Equipment = new int[military.EquipmentKeys.Length]
            };
            world.CountryUnits[country].Add(unit);
            return unit;
        }

        // Yarım ürün verilmez: stoktan yalnızca tam adet alınır.
        private static void TakeEquipment(MilitaryDefinition military, WorldState world, int country, MilitaryUnit unit)
        {
            for (int i = 0; i < unit.Equipment.Length; i++)
            {
                long missing = military.EquipmentOf(unit.Template.Counts, i) - unit.Equipment[i];
                if (missing <= 0)
                {
                    continue;
                }

                int stock = country * world.ResourceCount + military.EquipmentResources[i];
                long taken = Math.Min(missing, world.Stock[stock] / EconomyDefinition.MilliPerUnit);
                world.Stock[stock] -= taken * EconomyDefinition.MilliPerUnit;
                unit.Equipment[i] += (int)taken;
            }
        }
    }
}
