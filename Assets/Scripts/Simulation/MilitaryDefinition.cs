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
        public readonly int DisbandEquipmentPermille;
        public readonly BattleData Battle;

        // Battle.Bonuses ile aynı sırada.
        public readonly BattleBonus[] BonusKinds;

        // Birliklerin isteyebileceği bütün ekipman, veri dosyasındaki sırayla; her ürün bir kez.
        public readonly string[] EquipmentKeys;

        // Aynı sırayla, ekipmanın ekonomi verisindeki kaynak indeksi.
        public readonly int[] EquipmentResources;

        // Mühimmatın ekonomi verisindeki kaynak indeksi.
        public readonly int Ammunition;

        private readonly MilitaryData _data;

        // Bir milyon sivilin günlük gıdası, stokla aynı oranda çarpılmış halde.
        private readonly long _foodMilliPerMillion;

        // Yakıt ve mühimmat stoktan gider, stokla aynı oranda çarpılır.
        private readonly int _fuelScale;
        private readonly int _ammoScale;

        // [parça, ekipman]: parça başına istenen miktar.
        private readonly int[,] _equipmentPerPart;

        public MilitaryDefinition(MilitaryData data, EconomyDefinition economy)
        {
            _data = data;
            _foodMilliPerMillion = economy.Balance.FoodMilliPerMillion;
            _fuelScale = economy.ResourceScale[economy.Fuel];
            Ammunition = economy.Ammunition;
            _ammoScale = economy.ResourceScale[Ammunition];
            Parts = data.Parts.ToArray();
            UnitTypes = data.UnitTypes.ToArray();
            MaxNameLength = data.MaxNameLength;
            TrainingDays = data.TrainingDays;
            MaxUnitsPerOrder = data.MaxUnitsPerOrder;
            DisbandEquipmentPermille = data.DisbandEquipmentPermille;
            Battle = data.Battle;
            BonusKinds = data.Battle.Bonuses.ConvertAll(bonus => BattleBonuses.KindOf(bonus.Key)).ToArray();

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
            return StatsOf(counts, ArmySupply.Full);
        }

        // Sarfı eksik parça saldırı ve savunmaya karşılanan oranda katılır; dayanıklılık düşmez.
        public UnitStats StatsOf(int[] counts, ArmySupply supply)
        {
            var stats = new UnitStats { FoodMilli = FoodMilliOf(counts, 1) };
            for (int i = 0; i < Parts.Length; i++)
            {
                long count = counts[i];
                if (count == 0)
                {
                    continue;
                }

                UnitPartData part = Parts[i];
                int supplied = SupplyPermille(part, supply);
                stats.AttackMilli += count * supplied * part.AttackMilli / EconomyDefinition.Permille;
                stats.DefenseMilli += count * supplied * part.DefenseMilli / EconomyDefinition.Permille;
                stats.EnduranceMilli += count * part.EnduranceMilli;
                stats.FuelMovingMilli += count * part.FuelMilli * _fuelScale;
                stats.AmmoMilli += count * part.AmmoMilli * _ammoScale;
                stats.SpeedKmPerDay = stats.SpeedKmPerDay == 0 ? part.SpeedKmPerDay : Math.Min(stats.SpeedKmPerDay, part.SpeedKmPerDay);
            }

            stats.FuelIdleMilli = stats.FuelMovingMilli * _data.IdleFuelPermille / EconomyDefinition.Permille;
            return stats;
        }

        // Kurulmuş birliğin skorları elindeki asker ve ekipmana göredir: parça, bulunduğu oranda katılır.
        // Hız ve günlük ihtiyaç eksiksiz birliğinkiyle aynı yazılır.
        public UnitStats StatsOf(MilitaryUnit unit)
        {
            return StatsOf(unit, ArmySupply.Full);
        }

        public UnitStats StatsOf(MilitaryUnit unit, ArmySupply supply)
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
                long supplied = strength * SupplyPermille(part, supply) / EconomyDefinition.Permille;
                stats.AttackMilli += supplied * part.AttackMilli / EconomyDefinition.Permille;
                stats.DefenseMilli += supplied * part.DefenseMilli / EconomyDefinition.Permille;
                stats.EnduranceMilli += strength * part.EnduranceMilli / EconomyDefinition.Permille;
            }

            return stats;
        }

        // Aynı şemadan verilen sayıda birliğin günlük gıdası.
        public long FoodMilliOf(int[] counts, int units)
        {
            long civilians = 0;
            for (int i = 0; i < Parts.Length; i++)
            {
                civilians += (long)counts[i] * Parts[i].FoodCivilians;
            }

            return civilians * units * _foodMilliPerMillion / EconomyDefinition.Million;
        }

        // Savaşta ölen asker yemez.
        public long FoodMilliOf(MilitaryUnit unit)
        {
            return FoodMilliOf(unit.Template.Counts, 1) * PeoplePermille(unit) / EconomyDefinition.Permille;
        }

        // Savaşan birliğin günlük mühimmatı; elindeki asker ve araca göredir.
        public long AmmoMilliOf(MilitaryUnit unit)
        {
            long ammo = 0;
            for (int i = 0; i < Parts.Length; i++)
            {
                ammo += (long)unit.Template.Counts[i] * PartFillPermille(unit, i) * Parts[i].AmmoMilli * _ammoScale / EconomyDefinition.Permille;
            }

            return ammo;
        }

        // Yakıtı birliğin elindeki araçlar harcar, eksik araç harcamaz. Duran birlik daha az harcar; savaşan birlik duruyor sayılmaz.
        public long FuelMilliOf(MilitaryUnit unit)
        {
            long moving = 0;
            for (int i = 0; i < Parts.Length; i++)
            {
                int fuel = Parts[i].FuelMilli;
                if (fuel > 0)
                {
                    moving += (long)unit.Template.Counts[i] * PartFillPermille(unit, i) * fuel * _fuelScale / EconomyDefinition.Permille;
                }
            }

            return unit.March != null || unit.Battle != null ? moving : moving * _data.IdleFuelPermille / EconomyDefinition.Permille;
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

        // Parçanın kullandığı sarfların en az karşılananı: yakıtı eksik tank mühimmatı tam olsa da yakıtı kadar savaşır.
        private static int SupplyPermille(UnitPartData part, ArmySupply supply)
        {
            int supplied = EconomyDefinition.Permille;
            if (part.FoodCivilians > 0)
            {
                supplied = Math.Min(supplied, supply.FoodPermille);
            }

            if (part.FuelMilli > 0)
            {
                supplied = Math.Min(supplied, supply.FuelPermille);
            }

            return part.AmmoMilli > 0 ? Math.Min(supplied, supply.AmmoPermille) : supplied;
        }

        // Birliğin kalan askeri, şemadakine oranla.
        private int PeoplePermille(MilitaryUnit unit)
        {
            long full = PeopleOf(unit.Template.Counts);
            return full > 0 ? (int)(unit.People * EconomyDefinition.Permille / full) : EconomyDefinition.Permille;
        }

        // Birden fazla ürün isteyen parçada oranların ortalaması alınır: tüfeği olan ama teçhizatı olmayan asker yarım sayılır.
        // Ekipmanı tam olan asker de kalan asker sayısından fazla sayılmaz.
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

            int fill = need > 0 ? (int)(have / need) : EconomyDefinition.Permille;
            return Parts[part].People > 0 ? Math.Min(fill, PeoplePermille(unit)) : fill;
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
                Color = data.Color,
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
