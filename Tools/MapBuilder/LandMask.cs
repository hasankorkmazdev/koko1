using System;
using System.Collections.Generic;
using System.IO;
using GeoWar.Map;

namespace GeoWar.Tools
{
    // Hazır haritadaki bütün karalar; bir noktanın karada olup olmadığını söyler.
    public sealed class LandMask
    {
        // İller arasındaki en uzun boşluk 0,42 harita birimi; nehir oradan geçerken kopmasın.
        private const double GapReach = 0.5;

        private readonly List<Land> _lands = new List<Land>();

        private sealed class Land
        {
            public double[] X;
            public double[] Y;
            public double MinX = double.MaxValue;
            public double MinY = double.MaxValue;
            public double MaxX = double.MinValue;
            public double MaxY = double.MinValue;
        }

        public static LandMask Read(string mapPath)
        {
            MapData map;
            using (FileStream stream = File.OpenRead(mapPath))
            {
                map = MapData.ReadFrom(stream);
            }

            var mask = new LandMask();
            for (int ring = 0; ring + 1 < map.RingStart.Length; ring++)
            {
                int start = map.RingStart[ring];
                int count = map.RingStart[ring + 1] - start;
                var land = new Land { X = new double[count], Y = new double[count] };
                for (int i = 0; i < count; i++)
                {
                    land.X[i] = map.VertexX[start + i];
                    land.Y[i] = map.VertexY[start + i];
                    land.MinX = Math.Min(land.MinX, land.X[i]);
                    land.MinY = Math.Min(land.MinY, land.Y[i]);
                    land.MaxX = Math.Max(land.MaxX, land.X[i]);
                    land.MaxY = Math.Max(land.MaxY, land.Y[i]);
                }

                mask._lands.Add(land);
            }

            return mask;
        }

        public bool Contains(double[] point)
        {
            return IsInside(point[0], point[1])
                || IsInside(point[0] - GapReach, point[1])
                || IsInside(point[0] + GapReach, point[1])
                || IsInside(point[0], point[1] - GapReach)
                || IsInside(point[0], point[1] + GapReach);
        }

        private bool IsInside(double x, double y)
        {
            foreach (Land land in _lands)
            {
                if (x < land.MinX || x > land.MaxX || y < land.MinY || y > land.MaxY)
                {
                    continue;
                }

                bool isInside = false;
                for (int i = 0, j = land.X.Length - 1; i < land.X.Length; j = i, i++)
                {
                    if (land.Y[i] > y != land.Y[j] > y && x < (land.X[j] - land.X[i]) * (y - land.Y[i]) / (land.Y[j] - land.Y[i]) + land.X[i])
                    {
                        isInside = !isInside;
                    }
                }

                if (isInside)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
