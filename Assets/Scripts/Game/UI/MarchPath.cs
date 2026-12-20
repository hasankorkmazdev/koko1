using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;

namespace GeoWar.Game
{
    // Yürüyen birliğin haritadaki yeri ve önündeki yol, harita biriminde.
    public static class MarchPath
    {
        private const int CurveSteps = 12;
        private const float MinKnotGap = 0.001f;

        // İlk nokta birliğin yeridir, kalanı sırayla önündeki il merkezleridir. Birlik düşman şehrine girmez, yol oraya kadar çizilir.
        public static void Fill(GameSession session, int[] route, int leg, float legKm, List<Vector2> points)
        {
            points.Clear();
            int last = route.Length - 1;
            int end = UnitRoutes.WalkEnd(session.World, session.Player, route);
            while (leg < end)
            {
                int length = UnitRoutes.KmBetween(session.World, route[leg], route[leg + 1]);
                if (legKm < length)
                {
                    points.Add(Vector2.Lerp(Center(session, route[leg]), Center(session, route[leg + 1]), legKm / length));
                    break;
                }

                legKm -= length;
                leg++;
            }

            if (leg == end)
            {
                points.Add(Center(session, route[end]));
            }

            for (int i = leg + 1; i <= last; i++)
            {
                points.Add(Center(session, route[i]));
            }
        }

        // Hesap günde bir ilerler; günün geçen kısmı da sayılır ki kutu haritada zıplamadan yürüsün.
        public static void Fill(GameSession session, UnitMarch march, List<Vector2> points)
        {
            Fill(session, march.Route, march.Leg, march.LegKm + march.KmPerDay * session.DayProgress, points);
        }

        // Savaşan birliklerin durduğu şehirler; aynı şehir bir kez yazılır.
        public static void FillOrigins(CityBattle battle, List<int> cities)
        {
            cities.Clear();
            foreach (BattleUnit entry in battle.Attackers)
            {
                if (!cities.Contains(entry.Unit.City))
                {
                    cities.Add(entry.Unit.City);
                }
            }
        }

        // Savaş işaretinin yeri: saldırılan şehir ile saldıranların durduğu şehirlerin ortası.
        public static Vector2 BattlePoint(GameSession session, CityBattle battle, List<int> origins)
        {
            FillOrigins(battle, origins);
            Vector2 sum = Vector2.zero;
            foreach (int city in origins)
            {
                sum += Center(session, city);
            }

            Vector2 target = Center(session, battle.City);
            return origins.Count > 0 ? (target + sum / origins.Count) * 0.5f : target;
        }

        // Noktaların hepsinden geçen kıvrımlı hat. Merkezcil Catmull-Rom: kısa ve uzun adımlar yan yana gelince halka yapmaz.
        public static void Smooth(List<Vector2> points, List<Vector2> curve)
        {
            curve.Clear();
            int last = points.Count - 1;
            for (int i = 0; i < last; i++)
            {
                Vector2 from = points[i];
                Vector2 to = points[i + 1];
                Vector2 before = i > 0 ? points[i - 1] : from * 2f - to;
                Vector2 after = i + 1 < last ? points[i + 2] : to * 2f - from;
                float t1 = KnotGap(before, from);
                float t2 = t1 + KnotGap(from, to);
                float t3 = t2 + KnotGap(to, after);
                for (int step = 0; step < CurveSteps; step++)
                {
                    float t = Mathf.Lerp(t1, t2, (float)step / CurveSteps);
                    Vector2 a = Between(before, from, 0f, t1, t);
                    Vector2 b = Between(from, to, t1, t2, t);
                    Vector2 c = Between(to, after, t2, t3, t);
                    curve.Add(Between(Between(a, b, 0f, t2, t), Between(b, c, t1, t3, t), t1, t2, t));
                }
            }

            curve.Add(points[last]);
        }

        private static float KnotGap(Vector2 a, Vector2 b)
        {
            return Mathf.Max(MinKnotGap, Mathf.Sqrt((b - a).magnitude));
        }

        private static Vector2 Between(Vector2 a, Vector2 b, float from, float to, float t)
        {
            return Vector2.LerpUnclamped(a, b, (t - from) / (to - from));
        }

        public static Vector2 Center(GameSession session, int city)
        {
            return new Vector2(session.Map.CenterX[city], session.Map.CenterY[city]);
        }
    }
}
