using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Savaşan birliklerin asker, ekipman ve mühimmat kaybı ile ganimet: docs/WAR.md 4 ve 10. Sayılar military.json içindedir.
    // Ekipman tarafın toplamından hesaplanır: dörder topu olan birlikler de kayıp verir.
    internal static class BattleLosses
    {
        private const int Permille = EconomyDefinition.Permille;
        private const long Full = EconomyDefinition.Million;

        // Savaşın her günü çağrılır: kayıp, savaşa girildiğinden beri giden dayanıklılıkla orantılıdır.
        public static void Wear(MilitaryDefinition military, List<BattleUnit> side)
        {
            BattleData data = military.Battle;
            foreach (BattleUnit entry in side)
            {
                LosePeople(entry, EnduranceLost(entry) * data.DefeatLossPermille / Permille);
            }

            for (int i = 0; i < military.EquipmentKeys.Length; i++)
            {
                long worn = 0;
                foreach (BattleUnit entry in side)
                {
                    worn += entry.StartEquipment[i] * EnduranceLost(entry);
                }

                TakeEquipment(side, i, Rounded(worn * data.EquipmentWearPermille / Permille) - LostEquipment(side, i));
            }
        }

        // Kazanan ganimet bırakmaz, yalnızca yıprandığı kadar mühimmatı gider. Karşı tarafınkinden önce çağrılır: kayıp yeni alınan ganimetten düşmesin.
        public static void Win(MilitaryDefinition military, WorldState world, CityBattle battle, List<BattleUnit> side)
        {
            SpendAmmo(military, world, battle, side, WornAmmo(military, side), 0);
        }

        public static void Defeat(MilitaryDefinition military, WorldState world, CityBattle battle, List<BattleUnit> side)
        {
            int capturePermille = military.Battle.DefeatCapturePermille;
            CaptureEquipment(military, world, battle, side, capturePermille);
            SpendAmmo(military, world, battle, side, WornAmmo(military, side), CarriedAmmo(side) * capturePermille / Permille);
        }

        // Geri çekilenin kaybı, ne kadar yıprandığına bakılmadan tamamlanır.
        public static void Retreat(MilitaryDefinition military, WorldState world, CityBattle battle, List<BattleUnit> side)
        {
            BattleData data = military.Battle;
            foreach (BattleUnit entry in side)
            {
                LosePeople(entry, data.RetreatLossPermille * Full / Permille);
            }

            for (int i = 0; i < military.EquipmentKeys.Length; i++)
            {
                TakeEquipment(side, i, ShareOf(StartEquipment(side, i), data.EquipmentWearPermille) - LostEquipment(side, i));
            }

            CaptureEquipment(military, world, battle, side, data.RetreatCapturePermille);
            long carried = CarriedAmmo(side);
            SpendAmmo(military, world, battle, side, carried * data.EquipmentWearPermille / Permille, carried * data.RetreatCapturePermille / Permille);
        }

        // Savaşta ele geçirilen malların yazıldığı dizi.
        public static long[] LootOf(WorldState world, CityBattle battle, int country)
        {
            if (country == battle.Attacker)
            {
                return battle.AttackerLootMilli = battle.AttackerLootMilli ?? new long[world.ResourceCount];
            }

            return battle.DefenderLootMilli = battle.DefenderLootMilli ?? new long[world.ResourceCount];
        }

        private static void CaptureEquipment(MilitaryDefinition military, WorldState world, CityBattle battle, List<BattleUnit> side, int permille)
        {
            for (int i = 0; i < military.EquipmentKeys.Length; i++)
            {
                long captured = TakeEquipment(side, i, ShareOf(StartEquipment(side, i), permille));
                Give(world, battle, OpponentOf(battle, side), military.EquipmentResources[i], captured * EconomyDefinition.MilliPerUnit);
            }
        }

        // Stok yetmezse eldeki, yok olan ve geçen arasında aynı oranda bölünür.
        private static void SpendAmmo(MilitaryDefinition military, WorldState world, CityBattle battle, List<BattleUnit> side, long lost, long captured)
        {
            int index = CountryOf(battle, side) * world.ResourceCount + military.Ammunition;
            long wanted = lost + captured;
            long spent = Math.Min(Math.Max(0, world.Stock[index]), wanted);
            if (spent <= 0)
            {
                return;
            }

            world.Stock[index] -= spent;
            Give(world, battle, OpponentOf(battle, side), military.Ammunition, spent == wanted ? captured : spent * (captured * Permille / wanted) / Permille);
        }

        private static void Give(WorldState world, CityBattle battle, int country, int resource, long milli)
        {
            if (milli > 0)
            {
                world.Stock[country * world.ResourceCount + resource] += milli;
                LootOf(world, battle, country)[resource] += milli;
            }
        }

        private static int CountryOf(CityBattle battle, List<BattleUnit> side)
        {
            return side == battle.Attackers ? battle.Attacker : battle.Defender;
        }

        private static int OpponentOf(CityBattle battle, List<BattleUnit> side)
        {
            return side == battle.Attackers ? battle.Defender : battle.Attacker;
        }

        private static void LosePeople(BattleUnit entry, long lossPerMillion)
        {
            entry.Unit.People = Math.Min(entry.Unit.People, entry.StartPeople - Rounded(entry.StartPeople * lossPerMillion));
        }

        // İstenen adedi birliklerden ellerindekiyle orantılı alır, alınan adedi döndürür.
        private static long TakeEquipment(List<BattleUnit> side, int equipment, long amount)
        {
            long total = 0;
            foreach (BattleUnit entry in side)
            {
                total += entry.Unit.Equipment[equipment];
            }

            amount = Math.Min(amount, total);
            if (amount <= 0)
            {
                return 0;
            }

            long seen = 0;
            long taken = 0;
            foreach (BattleUnit entry in side)
            {
                seen += entry.Unit.Equipment[equipment];
                long due = seen * amount / total;
                entry.Unit.Equipment[equipment] -= (int)(due - taken);
                taken = due;
            }

            return taken;
        }

        private static long StartEquipment(List<BattleUnit> side, int equipment)
        {
            long start = 0;
            foreach (BattleUnit entry in side)
            {
                start += entry.StartEquipment[equipment];
            }

            return start;
        }

        private static long LostEquipment(List<BattleUnit> side, int equipment)
        {
            long lost = 0;
            foreach (BattleUnit entry in side)
            {
                lost += entry.StartEquipment[equipment] - entry.Unit.Equipment[equipment];
            }

            return lost;
        }

        private static long CarriedAmmo(List<BattleUnit> side)
        {
            long carried = 0;
            foreach (BattleUnit entry in side)
            {
                carried += entry.CarriedAmmoMilli;
            }

            return carried;
        }

        private static long WornAmmo(MilitaryDefinition military, List<BattleUnit> side)
        {
            long worn = 0;
            foreach (BattleUnit entry in side)
            {
                worn += entry.CarriedAmmoMilli * military.Battle.EquipmentWearPermille / Permille * EnduranceLost(entry) / Full;
            }

            return worn;
        }

        private static long EnduranceLost(BattleUnit entry)
        {
            return entry.StartEndurance - entry.Unit.EndurancePerMillion;
        }

        private static long ShareOf(long amount, int permille)
        {
            return (amount * permille + Permille / 2) / Permille;
        }

        private static long Rounded(long perMillion)
        {
            return (perMillion + Full / 2) / Full;
        }
    }
}
