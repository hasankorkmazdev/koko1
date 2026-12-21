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
                    Stop(world, battle);
                    continue;
                }

                ownersChanged |= Fight(definition, military, world, battle);
            }

            if (ownersChanged)
            {
                CountryFalls.Apply(definition, world);
                CityOwnership.Refresh(world);
            }

            CityGarrisons.AdvanceDay(military, world);
        }

        // Ülkenin saldırdığı ve savunduğu bütün savaşlar kayıpsız biter.
        public static void StopAllOf(WorldState world, int country)
        {
            for (int i = world.Battles.Count - 1; i >= 0; i--)
            {
                CityBattle battle = world.Battles[i];
                if (battle.Attacker == country || battle.Defender == country)
                {
                    Stop(world, battle);
                }
            }
        }

        // Barış yapan iki ülkenin birbirine karşı savaşları kayıpsız biter.
        public static void StopBetween(WorldState world, int a, int b)
        {
            for (int i = world.Battles.Count - 1; i >= 0; i--)
            {
                CityBattle battle = world.Battles[i];
                if ((battle.Attacker == a && battle.Defender == b) || (battle.Attacker == b && battle.Defender == a))
                {
                    Stop(world, battle);
                }
            }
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
            if (country == battle.Attacker)
            {
                BattleLosses.Win(military, world, battle, battle.Defenders);
            }

            BattleLosses.Retreat(military, world, battle, side);
            WarScore.CountDefeated(world, country == battle.Attacker ? battle.Defender : battle.Attacker, country, side.Count);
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
            Hit(battle.Attackers, toAttacker, attackerLeft);
            Hit(battle.Defenders, toDefender, defenderLeft);
            BattleLosses.Wear(military, battle.Attackers);
            BattleLosses.Wear(military, battle.Defenders);
            world.CityGarrisonPerMillion[battle.City] = After(world.CityGarrisonPerMillion[battle.City], toDefender, defenderLeft);

            if (toAttacker >= attackerLeft)
            {
                world.Battles.Remove(battle);
                BattleLosses.Win(military, world, battle, battle.Defenders);
                BattleLosses.Defeat(military, world, battle, battle.Attackers);
                WarScore.CountDefeated(world, battle.Defender, battle.Attacker, battle.Attackers.Count);
                AddNews(world, battle, battle.Attacker, BattleOutcome.AttackFailed);
                AddNews(world, battle, battle.Defender, BattleOutcome.CityHeld);
                Release(battle.Defenders);
                SendAttackersBack(world, battle);
                return false;
            }

            if (toDefender >= defenderLeft)
            {
                world.Battles.Remove(battle);
                BattleLosses.Win(military, world, battle, battle.Attackers);
                BattleLosses.Defeat(military, world, battle, battle.Defenders);
                WarScore.CountDefeated(world, battle.Attacker, battle.Defender, battle.Defenders.Count);
                TakeCity(definition, world, battle);
                AddNews(world, battle, battle.Attacker, BattleOutcome.CityTaken);
                AddNews(world, battle, battle.Defender, BattleOutcome.CityLost);
                return true;
            }

            return false;
        }

        // Savunanlar ve şehirdeki öteki birlikler komşu şehre çekilir, saldıranlar şehre yerleşir.
        private static void TakeCity(EconomyDefinition definition, WorldState world, CityBattle battle)
        {
            int city = battle.City;
            CityLoot.Take(definition, world, battle.Defender, battle.Attacker, new[] { city }, definition.Balance.CityLootPermille, BattleLosses.LootOf(world, battle, battle.Attacker));
            CityHandover.TakeOver(definition, world, city, battle.Attacker);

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

        private static void Stop(WorldState world, CityBattle battle)
        {
            world.Battles.Remove(battle);
            Release(battle.Defenders);
            SendAttackersBack(world, battle);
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
                CarriedAmmoMilli = military.AmmoMilliOf(unit) * military.Battle.CarriedAmmoDays,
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
        private static void Hit(List<BattleUnit> side, long damage, long left)
        {
            foreach (BattleUnit entry in side)
            {
                entry.Unit.EndurancePerMillion = After(entry.Unit.EndurancePerMillion, damage, left);
            }
        }

        private static int After(int perMillion, long damage, long left)
        {
            return damage >= left ? 0 : (int)(perMillion - perMillion * damage / left);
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

        // Tarafın bu savaştaki kaybı ve ganimeti.
        public static BattleNews LossesOf(CityBattle battle, int country)
        {
            List<BattleUnit> side = SideOf(battle, country);
            var news = new BattleNews { Country = country, City = battle.City, LootMilli = country == battle.Attacker ? battle.AttackerLootMilli : battle.DefenderLootMilli };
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
