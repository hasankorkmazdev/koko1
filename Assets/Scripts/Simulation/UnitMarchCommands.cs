using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    public enum MarchBlock : byte
    {
        None,
        NoUnits,
        InTraining,
        NotTogether,
        NotOwnCity,
        SameCity,
        NoRoad
    }

    // Emir verilmeden önce gösterilen yol.
    public sealed class MarchPlan
    {
        public MarchBlock Block;

        // Yola çıkacak birlikler; eğitimdekiler yerinde kalır.
        public readonly List<MilitaryUnit> Units = new List<MilitaryUnit>();
        public int InTraining;

        public int[] Route;
        public int LegKm;

        // Kalan yol ve süresi. Henüz ilerlememiş birlik çıktığı şehre dönüyorsa ikisi de 0'dır.
        public int Km;
        public int KmPerDay;
        public int Days;
    }

    // Birlikleri bir şehre gönderme ve günlük ilerleme: docs/MILITARY.md 8.
    public static class UnitMarchCommands
    {
        public static MarchPlan Plan(MilitaryDefinition military, WorldState world, int country, List<MilitaryUnit> units, int target)
        {
            var plan = new MarchPlan { KmPerDay = int.MaxValue };
            foreach (MilitaryUnit unit in units)
            {
                if (unit.TrainingDays > 0)
                {
                    plan.InTraining++;
                    continue;
                }

                plan.Units.Add(unit);
                plan.KmPerDay = Math.Min(plan.KmPerDay, Math.Max(1, military.StatsOf(unit.Template.Counts).SpeedKmPerDay));
            }

            plan.Block = Check(world, country, plan, target);
            if (plan.Block == MarchBlock.None)
            {
                plan.Days = DaysFor(plan.Km, plan.KmPerDay);
            }

            return plan;
        }

        // Yürüyen birliğe yeni emir verilebilir; ayrılan birlik eski grubundan çıkar.
        public static bool TryStart(MilitaryDefinition military, WorldState world, int country, List<MilitaryUnit> units, int target)
        {
            MarchPlan plan = Plan(military, world, country, units, target);
            if (plan.Block != MarchBlock.None)
            {
                return false;
            }

            foreach (MilitaryUnit unit in plan.Units)
            {
                Leave(world, country, unit);
            }

            if (plan.Km == 0)
            {
                return true;
            }

            var march = new UnitMarch { Route = plan.Route, LegKm = plan.LegKm, KmPerDay = plan.KmPerDay };
            march.Units.AddRange(plan.Units);
            foreach (MilitaryUnit unit in plan.Units)
            {
                unit.March = march;
            }

            world.CountryMarches[country].Add(march);
            return true;
        }

        public static int DaysLeft(WorldState world, UnitMarch march)
        {
            int km = -march.LegKm;
            for (int i = march.Leg + 1; i < march.Route.Length; i++)
            {
                km += UnitRoutes.KmBetween(world, march.Route[i - 1], march.Route[i]);
            }

            return DaysFor(km, march.KmPerDay);
        }

        // Gün bitince çağrılır. Yoldaki bir şehir elden çıkarsa yeni yol aranır; hedefe yol kalmadıysa son geçilen şehre dönülür.
        // O da olmazsa yürüyüş biter ve birlik, şehri elden çıkmış birlik gibi başkente çekilir.
        public static void AdvanceDay(WorldState world, int country)
        {
            List<UnitMarch> marches = world.CountryMarches[country];
            for (int i = marches.Count - 1; i >= 0; i--)
            {
                UnitMarch march = marches[i];
                if (!IsRoadOpen(world, country, march)
                    && !TryTurn(world, country, march, march.Target)
                    && !TryTurn(world, country, march, march.Units[0].City))
                {
                    Finish(marches, i);
                    continue;
                }

                Advance(world, march);
                if (march.Leg == march.Route.Length - 1)
                {
                    Finish(marches, i);
                }
            }
        }

        private static MarchBlock Check(WorldState world, int country, MarchPlan plan, int target)
        {
            if (target < 0 || target >= world.CityCount || world.CityOwner[target] != country)
            {
                return MarchBlock.NotOwnCity;
            }

            if (plan.Units.Count == 0)
            {
                return plan.InTraining > 0 ? MarchBlock.InTraining : MarchBlock.NoUnits;
            }

            MilitaryUnit first = plan.Units[0];
            foreach (MilitaryUnit unit in plan.Units)
            {
                if (unit.March != first.March || (unit.March == null && unit.City != first.City))
                {
                    return MarchBlock.NotTogether;
                }
            }

            if (first.March == null && first.City == target)
            {
                return MarchBlock.SameCity;
            }

            return TryRoute(world, country, first, target, plan) ? MarchBlock.None : MarchBlock.NoRoad;
        }

        // İki şehrin arasındaki birlik için ileri gitmek ve geri dönmek ayrı ayrı ölçülür, kısa olan seçilir.
        private static bool TryRoute(WorldState world, int country, MilitaryUnit unit, int target, MarchPlan plan)
        {
            UnitMarch march = unit.March;
            if (march == null || march.LegKm == 0)
            {
                plan.Route = UnitRoutes.Find(world, country, unit.City, target);
                plan.LegKm = 0;
                plan.Km = plan.Route == null ? 0 : UnitRoutes.Km(world, plan.Route);
                return plan.Route != null;
            }

            int behind = march.Route[march.Leg];
            int ahead = march.Route[march.Leg + 1];
            int legLength = UnitRoutes.KmBetween(world, behind, ahead);
            int[] forward = UnitRoutes.Find(world, country, ahead, target);
            int[] back = UnitRoutes.Find(world, country, behind, target);
            int forwardKm = forward == null ? int.MaxValue : legLength - march.LegKm + UnitRoutes.Km(world, forward);
            int backKm = back == null ? int.MaxValue : march.LegKm + UnitRoutes.Km(world, back);
            if (forward == null && back == null)
            {
                return false;
            }

            bool goesOn = forwardKm <= backKm;
            plan.Route = goesOn ? Prepend(behind, forward) : Prepend(ahead, back);
            plan.LegKm = goesOn ? march.LegKm : legLength - march.LegKm;
            plan.Km = goesOn ? forwardKm : backKm;
            return true;
        }

        private static int[] Prepend(int city, int[] route)
        {
            var result = new int[route.Length + 1];
            result[0] = city;
            route.CopyTo(result, 1);
            return result;
        }

        private static bool IsRoadOpen(WorldState world, int country, UnitMarch march)
        {
            for (int i = march.Leg + 1; i < march.Route.Length; i++)
            {
                if (world.CityOwner[march.Route[i]] != country)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool TryTurn(WorldState world, int country, UnitMarch march, int target)
        {
            var plan = new MarchPlan();
            if (!TryRoute(world, country, march.Units[0], target, plan))
            {
                return false;
            }

            march.Route = plan.Route;
            march.Leg = 0;
            march.LegKm = plan.LegKm;
            return true;
        }

        private static void Advance(WorldState world, UnitMarch march)
        {
            march.LegKm += march.KmPerDay;
            while (march.Leg < march.Route.Length - 1)
            {
                int length = UnitRoutes.KmBetween(world, march.Route[march.Leg], march.Route[march.Leg + 1]);
                if (march.LegKm < length)
                {
                    return;
                }

                march.LegKm -= length;
                march.Leg++;
                foreach (MilitaryUnit unit in march.Units)
                {
                    unit.City = march.Route[march.Leg];
                }
            }
        }

        private static void Finish(List<UnitMarch> marches, int index)
        {
            foreach (MilitaryUnit unit in marches[index].Units)
            {
                unit.March = null;
            }

            marches.RemoveAt(index);
        }

        private static void Leave(WorldState world, int country, MilitaryUnit unit)
        {
            UnitMarch march = unit.March;
            if (march == null)
            {
                return;
            }

            unit.March = null;
            march.Units.Remove(unit);
            if (march.Units.Count == 0)
            {
                world.CountryMarches[country].Remove(march);
            }
        }

        private static int DaysFor(int km, int kmPerDay)
        {
            return (km + kmPerDay - 1) / kmPerDay;
        }
    }
}
