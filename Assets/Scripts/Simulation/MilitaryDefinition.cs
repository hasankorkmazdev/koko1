using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Askeri verinin hesapta kullanılan hali: parçalar ve türler indeksle okunur.
    public sealed class MilitaryDefinition
    {
        public readonly UnitPartData[] Parts;
        public readonly string[] UnitTypes;
        public readonly int MaxNameLength;
        public readonly int TrainingDays;
        public readonly int MaxUnitsPerOrder;

        // Birliklerin isteyebileceği bütün ekipman, veri dosyasındaki sırayla; her ürün bir kez.
        public readonly string[] EquipmentKeys;

        // Aynı sırayla, ekipmanın ekonomi verisindeki kaynak indeksi.
        public readonly int[] EquipmentResources;

        private readonly MilitaryData _data;

        // Gıda ve yakıt stoktan gider, stokla aynı oranda çarpılır. Mühimmat tane ile sayılır.
        private readonly int _foodScale;
        private readonly int _fuelScale;

        // [parça, ekipman]: parça başına istenen miktar.
        private readonly int[,] _equipmentPerPart;

        public MilitaryDefinition(MilitaryData data, EconomyDefinition economy)
        {
            _data = data;
            _foodScale = economy.ResourceScale[economy.Food];
            _fuelScale = economy.ResourceScale[economy.Fuel];
            Parts = data.Parts.ToArray();
            UnitTypes = data.UnitTypes.ToArray();
            MaxNameLength = data.MaxNameLength;
            TrainingDays = data.TrainingDays;
            MaxUnitsPerOrder = data.MaxUnitsPerOrder;

            var keys = new List<string>();
            foreach (UnitPartData part in Parts)
            {
                foreach (UnitPartAmount equipment in part.Equipment)
                {
                    if (!keys.Contains(equipment.Key))
                    {
                        keys.Add(equipment.Key);
                    }
                }
            }

            EquipmentKeys = keys.ToArray();
            EquipmentResources = Array.ConvertAll(EquipmentKeys, economy.ResourceIndex);
            _equipmentPerPart = new int[Parts.Length, EquipmentKeys.Length];
            for (int part = 0; part < Parts.Length; part++)
            {
                foreach (UnitPartAmount equipment in Parts[part].Equipment)
                {
                    _equipmentPerPart[part, keys.IndexOf(equipment.Key)] += equipment.Amount;
                }
            }
        }

        public UnitTemplate NewTemplate()
        {
            return TemplateOf(_data.NewTemplate);
        }

        public int PartIndex(string key)
        {
            int index = Array.FindIndex(Parts, part => part.Key == key);
            if (index < 0)
            {
                throw new ArgumentException("Bilinmeyen birlik parçası: " + key);
            }

            return index;
        }

        // Skorlar ve ihtiyaçlar parçaların toplamıdır; hızı en yavaş parça belirler.
        public UnitStats StatsOf(int[] counts)
        {
            var stats = new UnitStats();
            for (int i = 0; i < Parts.Length; i++)
            {
                long count = counts[i];
                if (count == 0)
                {
                    continue;
                }

                UnitPartData part = Parts[i];
                stats.AttackMilli += count * part.AttackMilli;
                stats.DefenseMilli += count * part.DefenseMilli;
                stats.EnduranceMilli += count * part.EnduranceMilli;
                stats.FoodMilli += count * part.FoodMilli * _foodScale;
                stats.FuelMovingMilli += count * part.FuelMilli * _fuelScale;
                stats.AmmoMilli += count * part.AmmoMilli;
                stats.SpeedKmPerDay = stats.SpeedKmPerDay == 0 ? part.SpeedKmPerDay : Math.Min(stats.SpeedKmPerDay, part.SpeedKmPerDay);
            }

            stats.FuelIdleMilli = stats.FuelMovingMilli * _data.IdleFuelPermille / EconomyDefinition.Permille;
            return stats;
        }

        // Kurulmuş birliğin skorları elindeki ekipmana göredir: parça, ekipmanının bulunduğu oranda katılır.
        // Hız ve günlük ihtiyaç eksiksiz birliğinkiyle aynı yazılır.
        public UnitStats StatsOf(MilitaryUnit unit)
        {
            int[] counts = unit.Template.Counts;
            UnitStats stats = StatsOf(counts);
            stats.AttackMilli = 0;
            stats.DefenseMilli = 0;
            stats.EnduranceMilli = 0;
            for (int i = 0; i < Parts.Length; i++)
            {
                UnitPartData part = Parts[i];
                long strength = (long)counts[i] * PartFillPermille(unit, i);
                stats.AttackMilli += strength * part.AttackMilli / EconomyDefinition.Permille;
                stats.DefenseMilli += strength * part.DefenseMilli / EconomyDefinition.Permille;
                stats.EnduranceMilli += strength * part.EnduranceMilli / EconomyDefinition.Permille;
            }

            return stats;
        }

        // Ekipman doluluğu: istenen her ürünün bulunma oranının ortalaması. Bir tankın eksiği bin tüfeğin yanında kaybolmaz.
        public int FillPermille(MilitaryUnit unit)
        {
            int total = 0;
            int wanted = 0;
            for (int i = 0; i < EquipmentKeys.Length; i++)
            {
                if (EquipmentOf(unit.Template.Counts, i) > 0)
                {
                    total += EquipmentFillPermille(unit, i);
                    wanted++;
                }
            }

            return wanted > 0 ? total / wanted : EconomyDefinition.Permille;
        }

        public long PeopleOf(int[] counts)
        {
            long people = 0;
            for (int i = 0; i < Parts.Length; i++)
            {
                people += (long)counts[i] * Parts[i].People;
            }

            return people;
        }

        // Birden fazla ürün isteyen parçada oranların ortalaması alınır: tüfeği olan ama teçhizatı olmayan asker yarım sayılır.
        private int PartFillPermille(MilitaryUnit unit, int part)
        {
            long have = 0;
            long need = 0;
            for (int i = 0; i < EquipmentKeys.Length; i++)
            {
                int amount = _equipmentPerPart[part, i];
                if (amount > 0)
                {
                    have += (long)amount * EquipmentFillPermille(unit, i);
                    need += amount;
                }
            }

            return need > 0 ? (int)(have / need) : EconomyDefinition.Permille;
        }

        private int EquipmentFillPermille(MilitaryUnit unit, int equipment)
        {
            long need = EquipmentOf(unit.Template.Counts, equipment);
            return need > 0 ? (int)(unit.Equipment[equipment] * (long)EconomyDefinition.Permille / need) : EconomyDefinition.Permille;
        }

        // Şemadan birlik kurmak için gereken ekipman; sıra EquipmentKeys ile aynıdır.
        public long EquipmentOf(int[] counts, int equipment)
        {
            long total = 0;
            for (int part = 0; part < Parts.Length; part++)
            {
                total += (long)counts[part] * _equipmentPerPart[part, equipment];
            }

            return total;
        }

        public UnitTemplate TemplateOf(UnitTemplateData data)
        {
            var template = new UnitTemplate
            {
                Name = data.Name,
                Type = Array.IndexOf(UnitTypes, data.Type),
                Icon = data.Icon,
                IsGarrison = data.IsGarrison,
                Counts = new int[Parts.Length]
            };

            foreach (UnitPartAmount part in data.Parts)
            {
                template.Counts[PartIndex(part.Key)] = part.Amount;
            }

            return template;
        }
    }
}
