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

        // Birliklerin isteyebileceği bütün ekipman, veri dosyasındaki sırayla; her ürün bir kez.
        public readonly string[] EquipmentKeys;

        private readonly MilitaryData _data;

        // [parça, ekipman]: parça başına istenen miktar.
        private readonly int[,] _equipmentPerPart;

        public MilitaryDefinition(MilitaryData data)
        {
            _data = data;
            Parts = data.Parts.ToArray();
            UnitTypes = data.UnitTypes.ToArray();
            MaxNameLength = data.MaxNameLength;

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
            _equipmentPerPart = new int[Parts.Length, EquipmentKeys.Length];
            for (int part = 0; part < Parts.Length; part++)
            {
                foreach (UnitPartAmount equipment in Parts[part].Equipment)
                {
                    _equipmentPerPart[part, keys.IndexOf(equipment.Key)] += equipment.Amount;
                }
            }
        }

        public int StartingTemplateCount
        {
            get { return _data.StartingTemplates.Count; }
        }

        public UnitTemplate StartingTemplate(int index)
        {
            return Build(_data.StartingTemplates[index]);
        }

        public UnitTemplate NewTemplate()
        {
            return Build(_data.NewTemplate);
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
                stats.FoodMilli += count * part.FoodMilli;
                stats.FuelMovingMilli += count * part.FuelMilli;
                stats.AmmoMilli += count * part.AmmoMilli;
                stats.SpeedKmPerDay = stats.SpeedKmPerDay == 0 ? part.SpeedKmPerDay : Math.Min(stats.SpeedKmPerDay, part.SpeedKmPerDay);
            }

            stats.FuelIdleMilli = stats.FuelMovingMilli * _data.IdleFuelPermille / EconomyDefinition.Permille;
            return stats;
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

        private UnitTemplate Build(UnitTemplateData data)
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
