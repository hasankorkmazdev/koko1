using System.Collections.Generic;
using GeoWar.Simulation;

namespace GeoWar.Game
{
    // Savaş penceresinin ve savaş haberinin ortak yazıları.
    public static class BattleText
    {
        private const int PercentDivisor = 10;

        // "320 asker, 2 tank"; kayıp yoksa "yok". Tüfek ve teçhizat askerle birlikte gittiği için ayrıca yazılmaz.
        public static string Losses(GameSession session, BattleNews losses)
        {
            MilitaryDefinition military = session.Military;
            var parts = new List<string>();
            for (int i = 0; i < military.Parts.Length; i++)
            {
                bool isPeople = military.Parts[i].People > 0;
                long lost = isPeople ? losses.LostPeople : LostOf(military, losses, military.Parts[i].Equipment[0].Key);
                if (lost > 0)
                {
                    parts.Add(NumberFormat.Grouped(lost) + " " + NumberFormat.Lower(session.UnitPartViews[i].Name));
                }
            }

            return parts.Count > 0 ? string.Join(", ", parts) : "yok";
        }

        public static string Outcome(GameSession session, BattleNews news)
        {
            string city = session.Map.ProvinceNames[news.City];
            switch (news.Outcome)
            {
                case BattleOutcome.CityTaken: return city + " alındı";
                case BattleOutcome.AttackFailed: return city + " saldırısı başarısız";
                case BattleOutcome.CityHeld: return city + " savunuldu";
                case BattleOutcome.CityLost: return city + " kaybedildi";
                default: return city + " savaşından çekildin";
            }
        }

        public static int EndurancePercent(MilitaryUnit unit)
        {
            return unit.EndurancePerMillion / EconomyDefinition.Permille / PercentDivisor;
        }

        // Haritadaki bir kutunun birliklerinin ortalaması: march verilirse o yürüyüştekiler, verilmezse şehirde duranlar.
        public static int AverageEndurancePercent(List<MilitaryUnit> units, int city, UnitMarch march)
        {
            int sum = 0;
            int count = 0;
            foreach (MilitaryUnit unit in units)
            {
                if (unit.March == march && (march != null || unit.City == city))
                {
                    sum += EndurancePercent(unit);
                    count++;
                }
            }

            return count > 0 ? sum / count : 0;
        }

        private static int LostOf(MilitaryDefinition military, BattleNews losses, string equipment)
        {
            return losses.LostEquipment == null ? 0 : losses.LostEquipment[System.Array.IndexOf(military.EquipmentKeys, equipment)];
        }
    }
}
