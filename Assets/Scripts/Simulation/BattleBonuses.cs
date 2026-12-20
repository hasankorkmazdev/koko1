using System;

namespace GeoWar.Simulation
{
    public enum BattleBonus : byte
    {
        // Şehri savunan taraf.
        Defender,

        // Şehir, tarafın çekirdek toprağıdır.
        Core
    }

    // Savaş bonuslarının koşulları. Oranları military.json içindedir; yeni bonus oraya bir satır, buraya bir koşul ekler.
    public static class BattleBonuses
    {
        public static BattleBonus KindOf(string key)
        {
            switch (key)
            {
                case "defender": return BattleBonus.Defender;
                case "core": return BattleBonus.Core;
                default: throw new ArgumentException("Bilinmeyen savaş bonusu: " + key);
            }
        }

        // Tarafın saldırı skoruna eklenen toplam oran.
        public static int AttackPermille(MilitaryDefinition military, WorldState world, int country, int city, bool isDefender)
        {
            int total = 0;
            for (int i = 0; i < military.BonusKinds.Length; i++)
            {
                total += Applies(military.BonusKinds[i], world, country, city, isDefender) ? military.Battle.Bonuses[i].AttackPermille : 0;
            }

            return total;
        }

        // Tarafın savunma skoruna eklenen toplam oran.
        public static int DefensePermille(MilitaryDefinition military, WorldState world, int country, int city, bool isDefender)
        {
            int total = 0;
            for (int i = 0; i < military.BonusKinds.Length; i++)
            {
                total += Applies(military.BonusKinds[i], world, country, city, isDefender) ? military.Battle.Bonuses[i].DefensePermille : 0;
            }

            return total;
        }

        private static bool Applies(BattleBonus kind, WorldState world, int country, int city, bool isDefender)
        {
            switch (kind)
            {
                case BattleBonus.Defender: return isDefender;
                case BattleBonus.Core: return world.IsCore(country, city);
                default: return false;
            }
        }
    }
}
