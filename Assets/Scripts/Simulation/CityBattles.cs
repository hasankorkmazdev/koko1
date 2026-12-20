using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Şehir savaşı: başlaması, günlük hesabı, çekilme ve şehrin alınması. Kurallar docs/WAR.md 4'tedir, sayılar military.json içindedir.
    public static class CityBattles
    {
        private const int Permille = EconomyDefinition.Permille;
        private const int Full = (int)EconomyDefinition.Million;

        // Fark bundan azsa iki taraf denk sayılır.
        private const int EvenMarginPermille = 100;
        private const int EvenSharePermille = Permille / 2;

        // Şehirde savaş yoksa null.
        public static CityBattle At(WorldState world, int city)
        {
            for (int i = 0; i < world.Battles.Count; i++)
            {
                if (world.Battles[i].City == city)
                {
                    return world.Battles[i];
                }
            }

            return null;
        }

        // Savaşta olunan ülkenin şehrine girilir; orada başka bir ülke savaşıyorsa girilmez.
        public static bool CanAttack(WorldState world, int country, int city)
        {
            CityBattle battle = At(world, city);
            return world.CountryAtWar[country * world.CountryCount + world.CityOwner[city]] && (battle == null || battle.Attacker == country);
        }

        // Şehrin komşusundaki birlikler savaşı başlatır veya süren savaşa katılır; savaş sürerken kendi şehirlerinde kalırlar.
        public static bool TryJoin(MilitaryDefinition military, WorldState world, int country, List<MilitaryUnit> units, int city)
        {
            if (!CanAttack(world, country, city))
            {
                return false;
            }

            CityBattle battle = At(world, city);
            if (battle == null)
            {
                battle = new CityBattle { City = city, Attacker = country, Defender = world.CityOwner[city] };
                world.Battles.Add(battle);
            }

            foreach (MilitaryUnit unit in units)
            {
                Enter(military, battle, battle.Attackers, unit);
            }

            return true;
        }

        // Savaşan şehirde duran, eğitimi bitmiş ve dayanıklılığı kalmış birlikler savunmaya katılır. Saldırı emri verilince ve her gün birlikler yürüdükten sonra çağrılır.
        public static void GatherDefenders(MilitaryDefinition military, WorldState world)
        {
            foreach (CityBattle battle in world.Battles)
            {
                foreach (MilitaryUnit unit in world.CountryUnits[battle.Defender])
                {
                    if (unit.City == battle.City && unit.March == null && unit.Battle == null && unit.TrainingDays == 0 && unit.EndurancePerMillion > 0)
                    {
                        Enter(military, battle, battle.Defenders, unit);
                    }
                }
            }
        }

        // Gün bitince, birlikler yürümeden önce çağrılır: o günün mühimmatı ekonomi hesabında alınmıştır.
        public static void AdvanceDay(EconomyDefinition definition, MilitaryDefinition military, WorldState world)
        {
            bool ownersChanged = false;
            for (int i = world.Battles.Count - 1; i >= 0; i--)
            {
                CityBattle battle = world.Battles[i];
                if (!IsStillOn(world, battle))
                {
                    world.Battles.RemoveAt(i);
                    Release(battle.Defenders);
                    SendAttackersBack(world, battle);
                    continue;
                }

                ownersChanged |= Fight(definition, military, world, battle);
            }

            if (ownersChanged)
            {
                CityOwnership.Refresh(world);
            }

            CityGarrisons.AdvanceDay(military, world);
        }

        // Gidecek şehri olmayan birlik geri çekilemez.
        public static bool CanRetreat(WorldState world, int country, int city)
        {
            CityBattle battle = At(world, city);
            List<BattleUnit> side = SideOf(battle, country);
            return side != null && side.Count > 0 && side.TrueForAll(entry => RetreatCity(world, country, entry.Unit, battle) != WorldState.NoCity);
        }

        // Tarafın bütün birlikleri çekilir. Kaybı yenilmekten ağırdır ama kalan dayanıklılığını korur. Savunan çekilince garnizon savaşmayı sürdürür.
        public static bool TryRetreat(MilitaryDefinition military, WorldState world, int country, int city)
        {
            if (!CanRetreat(world, country, city))
            {
                return false;
            }

            CityBattle battle = At(world, city);
            List<BattleUnit> side = SideOf(battle, country);
            foreach (BattleUnit entry in side)
            {
                SetLoss(entry, (long)military.Battle.RetreatLossPermille * Full / Permille);
            }

            AddNews(world, battle, country, BattleOutcome.Retreated);
            foreach (BattleUnit entry in side)
            {
                Withdraw(world, country, entry.Unit, battle);
            }

            side.Clear();
            if (country == battle.Attacker)
            {
                world.Battles.Remove(battle);
                Release(battle.Defenders);
            }

            return true;
        }

        // Savaşın skoru: bugünkü güçlerle saldıranın payı, binde. Yarısı denkliktir. Oyuncuya yalnızca bu söylenir, düşmanın gücü söylenmez.
        public static int AttackerSharePermille(MilitaryDefinition military, WorldState world, CityBattle battle)
        {
            double attacker = (double)EnduranceLeft(battle.Attackers) * AttackScore(military, world, battle);
            double defender = (double)DefenderEnduranceLeft(military, world, battle) * DefenseScore(military, world, battle);
            double both = attacker + defender;
            return both <= 0 ? EvenSharePermille : (int)Math.Round(attacker * Permille / both);
        }

        public static BattleLead LeadOf(MilitaryDefinition military, WorldState world, CityBattle battle)
        {
            int ahead = 2 * AttackerSharePermille(military, world, battle) - Permille;
            return Math.Abs(ahead) <= EvenMarginPermille ? BattleLead.Even : ahead > 0 ? BattleLead.Attacker : BattleLead.Defender;
        }

        // Saldıranların saldırı skoru, sarf ve bonus dahil.
        public static long AttackScore(MilitaryDefinition military, WorldState world, CityBattle battle)
        {
            ArmySupply supply = world.CountrySupply[battle.Attacker];
            long score = 0;
            foreach (BattleUnit entry in battle.Attackers)
            {
                score += entry.Unit.EndurancePerMillion > 0 ? military.StatsOf(entry.Unit, supply).AttackMilli : 0;
            }

            return score * (Permille + BattleBonuses.AttackPermille(military, world, battle.Attacker, battle.City, false)) / Permille;
        }

        // Savunanların ve garnizonun savunma skoru, sarf ve bonus dahil.
        public static long DefenseScore(MilitaryDefinition military, WorldState world, CityBattle battle)
        {
            ArmySupply supply = world.CountrySupply[battle.Defender];
            long score = CityGarrisons.StatsOf(military, world, battle.City, supply).DefenseMilli;
            foreach (BattleUnit entry in battle.Defenders)
            {
                score += entry.Unit.EndurancePerMillion > 0 ? military.StatsOf(entry.Unit, supply).DefenseMilli : 0;
            }

            return score * (Permille + BattleBonuses.DefensePermille(military, world, battle.Defender, battle.City, true)) / Permille;
        }

        // Savaşın bir günü. Şehir el değiştirdiyse true döner. İki taraf aynı gün tükenirse şehir savunanda kalır.
        private static bool Fight(EconomyDefinition definition, MilitaryDefinition military, WorldState world, CityBattle battle)
        {
            long toDefender = AttackScore(military, world, battle) * military.Battle.DailyDamagePermille / Permille;
            long toAttacker = DefenseScore(military, world, battle) * military.Battle.DailyDamagePermille / Permille;
            long defenderLeft = DefenderEnduranceLeft(military, world, battle);
            long attackerLeft = EnduranceLeft(battle.Attackers);

            battle.Days++;
            LosePeople(military, world, battle.City);
            Hit(military, battle.Attackers, toAttacker, attackerLeft);
            Hit(military, battle.Defenders, toDefender, defenderLeft);
            world.CityGarrisonPerMillion[battle.City] = After(world.CityGarrisonPerMillion[battle.City], toDefender, defenderLeft);

            if (toAttacker >= attackerLeft)
            {
                world.Battles.Remove(battle);
                AddNews(world, battle, battle.Attacker, BattleOutcome.AttackFailed);
                AddNews(world, battle, battle.Defender, BattleOutcome.CityHeld);
                Release(battle.Defenders);
                SendAttackersBack(world, battle);
                return false;
            }

            if (toDefender >= defenderLeft)
            {
                world.Battles.Remove(battle);
                AddNews(world, battle, battle.Attacker, BattleOutcome.CityTaken);
                AddNews(world, battle, battle.Defender, BattleOutcome.CityLost);
                TakeCity(definition, world, battle);
                return true;
            }

            return false;
        }

        // Savunanlar ve şehirdeki öteki birlikler komşu şehre çekilir, saldıranlar şehre yerleşir. Garnizon yeni sahibinde sıfırdan dolar.
        private static void TakeCity(EconomyDefinition definition, WorldState world, CityBattle battle)
        {
            int city = battle.City;
            if (world.CityRebellionDays[city] > 0)
            {
                Rebellions.End(world, battle.Defender, city);
            }

            CityHandover.Move(definition, world, city, battle.Attacker, ProductionReport.CitySharePermille(definition, world, battle.Defender, city));
            world.CityGarrisonPerMillion[city] = 0;

            Release(battle.Defenders);
            List<MilitaryUnit> units = world.CountryUnits[battle.Defender];
            for (int i = units.Count - 1; i >= 0; i--)
            {
                if (units[i].City == city && units[i].March == null && units[i].Battle == null)
                {
                    Withdraw(world, battle.Defender, units[i], battle);
                }
            }

            Release(battle.Attackers);
            foreach (BattleUnit entry in battle.Attackers)
            {
                entry.Unit.City = city;
            }
        }

        // Savaş sürerken şehir isyancı devlete geçebilir; o zaman savaş kayıpsız biter.
        private static bool IsStillOn(WorldState world, CityBattle battle)
        {
            return world.CityOwner[battle.City] == battle.Defender && world.CountryAtWar[battle.Attacker * world.CountryCount + battle.Defender];
        }

        private static void Enter(MilitaryDefinition military, CityBattle battle, List<BattleUnit> side, MilitaryUnit unit)
        {
            unit.Battle = battle;
            side.Add(new BattleUnit
            {
                Unit = unit,
                StartPeople = unit.People,
                StartEquipment = (int[])unit.Equipment.Clone(),
                StartEndurance = unit.EndurancePerMillion,
                FullEnduranceMilli = military.StatsOf(unit).EnduranceMilli
            });
        }

        private static void Release(List<BattleUnit> side)
        {
            foreach (BattleUnit entry in side)
            {
                entry.Unit.Battle = null;
            }
        }

        private static void SendAttackersBack(WorldState world, CityBattle battle)
        {
            foreach (BattleUnit entry in battle.Attackers)
            {
                Withdraw(world, battle.Attacker, entry.Unit, battle);
            }
        }

        // Gidecek yeri kalmayan birlik dağılır.
        private static void Withdraw(WorldState world, int country, MilitaryUnit unit, CityBattle battle)
        {
            int target = RetreatCity(world, country, unit, battle);
            unit.Battle = null;
            if (target == WorldState.NoCity)
            {
                world.CountryUnits[country].Remove(unit);
                return;
            }

            unit.City = target;
        }

        // Saldıran, saldırdığı şehirde kalır. Şehri savunan, savaşın komşusu olan en yakın kendi şehrine gider; orada da savaş varsa ondan sonraki seçilir.
        private static int RetreatCity(WorldState world, int country, MilitaryUnit unit, CityBattle battle)
        {
            if (unit.City != battle.City && world.CityOwner[unit.City] == country)
            {
                return unit.City;
            }

            int best = WorldState.NoCity;
            int bestKm = 0;
            bool bestIsCalm = false;
            for (int i = world.CityNeighborStart[battle.City]; i < world.CityNeighborStart[battle.City + 1]; i++)
            {
                int next = world.CityNeighbors[i];
                if (world.CityOwner[next] != country)
                {
                    continue;
                }

                bool isCalm = At(world, next) == null;
                int km = world.CityNeighborKm[i];
                if (best == WorldState.NoCity || (isCalm && !bestIsCalm) || (isCalm == bestIsCalm && km < bestKm))
                {
                    best = next;
                    bestKm = km;
                    bestIsCalm = isCalm;
                }
            }

            return best;
        }

        private static long EnduranceLeft(List<BattleUnit> side)
        {
            long left = 0;
            foreach (BattleUnit entry in side)
            {
                left += entry.FullEnduranceMilli * entry.Unit.EndurancePerMillion / Full;
            }

            return left;
        }

        private static long DefenderEnduranceLeft(MilitaryDefinition military, WorldState world, CityBattle battle)
        {
            return EnduranceLeft(battle.Defenders) + CityGarrisons.StatsOf(military, world, battle.City, ArmySupply.Full).EnduranceMilli;
        }

        // Vuruş, tarafın birliklerine kalan dayanıklılıkları oranında dağılır: hepsi birlikte tükenir.
        private static void Hit(MilitaryDefinition military, List<BattleUnit> side, long damage, long left)
        {
            foreach (BattleUnit entry in side)
            {
                MilitaryUnit unit = entry.Unit;
                unit.EndurancePerMillion = After(unit.EndurancePerMillion, damage, left);
                SetLoss(entry, (long)(entry.StartEndurance - unit.EndurancePerMillion) * military.Battle.DefeatLossPermille / Permille);
            }
        }

        private static int After(int perMillion, long damage, long left)
        {
            return damage >= left ? 0 : (int)(perMillion - perMillion * damage / left);
        }

        // Birliğin kaybını savaşa girdiği andaki asker ve ekipmanından düşer.
        private static void SetLoss(BattleUnit entry, long lossPerMillion)
        {
            entry.Unit.People = Math.Min(entry.Unit.People, entry.StartPeople - Rounded(entry.StartPeople * lossPerMillion));
            for (int i = 0; i < entry.StartEquipment.Length; i++)
            {
                int left = entry.StartEquipment[i] - (int)Rounded(entry.StartEquipment[i] * lossPerMillion);
                entry.Unit.Equipment[i] = Math.Min(entry.Unit.Equipment[i], left);
            }
        }

        private static long Rounded(long perMillion)
        {
            return (perMillion + Full / 2) / Full;
        }

        private static void LosePeople(MilitaryDefinition military, WorldState world, int city)
        {
            long lost = world.Population[city] * military.Battle.PopulationLossPerMillionPerDay / Full;
            world.Population[city] -= lost;
            world.CountryPopulation[world.CityOwner[city]] -= lost;
        }

        private static List<BattleUnit> SideOf(CityBattle battle, int country)
        {
            return battle == null ? null : battle.Attacker == country ? battle.Attackers : battle.Defender == country ? battle.Defenders : null;
        }

        private static void AddNews(WorldState world, CityBattle battle, int country, BattleOutcome outcome)
        {
            if (!world.CountryPlayerControlled[country])
            {
                return;
            }

            BattleNews news = LossesOf(battle, country);
            news.Outcome = outcome;
            world.BattleNews.Add(news);
        }

        // Tarafın bu savaştaki kaybı.
        public static BattleNews LossesOf(CityBattle battle, int country)
        {
            List<BattleUnit> side = SideOf(battle, country);
            var news = new BattleNews { Country = country, City = battle.City };
            foreach (BattleUnit entry in side)
            {
                news.LostPeople += entry.StartPeople - entry.Unit.People;
                news.LostEquipment = news.LostEquipment ?? new int[entry.StartEquipment.Length];
                for (int i = 0; i < entry.StartEquipment.Length; i++)
                {
                    news.LostEquipment[i] += entry.StartEquipment[i] - entry.Unit.Equipment[i];
                }
            }

            return news;
        }
    }
}
