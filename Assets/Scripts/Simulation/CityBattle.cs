using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Bir şehirde süren savaş. Şehir başına tek savaş ve tek saldıran ülke vardır. Kurallar docs/WAR.md 4'tedir.
    public sealed class CityBattle
    {
        public int City;
        public int Attacker;
        public int Defender;

        // Hesaplanmış savaş günü; birliklerin vardığı gün 0'dır.
        public int Days;
        public readonly List<BattleUnit> Attackers = new List<BattleUnit>();
        public readonly List<BattleUnit> Defenders = new List<BattleUnit>();

        // Tarafların bu savaşta ele geçirdiği mallar, kaynak başına; bir şey alınmadıysa null. Yalnızca habere yazılır, hesaba girmez.
        public long[] AttackerLootMilli;
        public long[] DefenderLootMilli;
    }

    // Savaştaki birliğin savaşa girdiği andaki hali. Kayıp her gün buna göre baştan hesaplanır, yuvarlama birikmez.
    public sealed class BattleUnit
    {
        public MilitaryUnit Unit;
        public long StartPeople;
        public int[] StartEquipment;
        public int StartEndurance;

        // Taşıdığı sayılan mühimmat; ülkenin stoğundadır.
        public long CarriedAmmoMilli;

        // Dinlenmiş haliyle dayanıklılık skoru; vuruşlar buradan düşer.
        public long FullEnduranceMilli;
    }

    public enum BattleLead : byte
    {
        Even,
        Attacker,
        Defender
    }

    public enum BattleOutcome : byte
    {
        CityTaken,
        AttackFailed,
        CityHeld,
        CityLost,
        Retreated
    }

    // Biten savaşın bir tarafa göre özeti; yalnızca oyuncunun ülkesi için yazılır, arayüz okuyunca silinir.
    public sealed class BattleNews
    {
        public int Country;
        public int City;
        public BattleOutcome Outcome;
        public long LostPeople;

        // Sıra MilitaryDefinition.EquipmentKeys ile aynıdır.
        public int[] LostEquipment;

        // Ele geçirilen mallar, kaynak başına; yoksa null.
        public long[] LootMilli;
    }
}
