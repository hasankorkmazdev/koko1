using System;
using System.Collections.Generic;

namespace GeoWar.Tools
{
    // Kaynağın tek il saydığı ama oyunda birden çok şehir olan yerler. Dış sınır aynı kalır, yalnızca içeriden kesilir.
    // KKTC 2000'deki beş ilçesine bölünür (Lefke Güzelyurt'tadır); iç sınırlar yaklaşıktır.
    public static class ProvinceSplits
    {
        public sealed class Cut
        {
            public string Source;
            public string NewId;
            public string NewName;
            public double[] NewCenter;

            // Kesiğin uçları ilin en yakın köşesine oturur, aradaki noktalar yeni sınırdır.
            public double[][] Line;
        }

        public sealed class Rename
        {
            public string Name;
            public double[] Center;
        }

        private static readonly double[] GirneGuzelyurtLefkosa = { 33.10, 35.255 };
        private static readonly double[] GirneLefkosaMagusa = { 33.57, 35.29 };

        // Kesikler sırayla uygulanır; sonraki kesik öncekinin köşesine oturabilir.
        public static readonly Cut[] Cuts =
        {
            new Cut
            {
                Source = "CYN+00?", NewId = "CYN-IS", NewName = "İskele", NewCenter = new[] { 33.97, 35.375 },
                Line = new[] { new[] { 33.784, 35.417 }, new[] { 33.80, 35.36 }, new[] { 33.79, 35.30 }, new[] { 33.83, 35.245 }, new[] { 33.907, 35.243 } }
            },
            new Cut
            {
                Source = "CYN+00?", NewId = "CYN-GM", NewName = "Gazimağusa", NewCenter = new[] { 33.77, 35.19 },
                Line = new[] { new[] { 33.66, 35.359 }, new[] { 33.655, 35.32 }, GirneLefkosaMagusa, new[] { 33.565, 35.20 }, new[] { 33.58, 35.12 }, new[] { 33.566, 35.043 } }
            },
            new Cut
            {
                Source = "CYN+00?", NewId = "CYN-GI", NewName = "Girne", NewCenter = new[] { 33.32, 35.315 },
                Line = new[] { new[] { 32.935, 35.271 }, new[] { 33.03, 35.262 }, GirneGuzelyurtLefkosa, new[] { 33.20, 35.268 }, new[] { 33.32, 35.275 }, new[] { 33.45, 35.28 }, GirneLefkosaMagusa }
            },
            new Cut
            {
                Source = "CYN+00?", NewId = "CYN-GZ", NewName = "Güzelyurt", NewCenter = new[] { 33.0, 35.2 },
                Line = new[] { GirneGuzelyurtLefkosa, new[] { 33.115, 35.21 }, new[] { 33.109, 35.159 } }
            }
        };

        // Kesiklerden geriye kalan parça.
        public static readonly Dictionary<string, Rename> Remainders = new Dictionary<string, Rename>
        {
            { "CYN+00?", new Rename { Name = "Kuzey Lefkoşa", Center = new[] { 33.34, 35.22 } } }
        };

        // Halkayı kesik boyunca ikiye ayırır; ilk parça noktayı içerendir.
        public static (double[][] Inside, double[][] Remainder) Split(double[][] ring, double[][] line, double[] inside)
        {
            int from = Nearest(ring, line[0]);
            int to = Nearest(ring, line[line.Length - 1]);
            double[][] first = Side(ring, from, to, line, false);
            double[][] second = Side(ring, to, from, line, true);
            bool isFirst = Contains(first, inside);
            if (isFirst == Contains(second, inside))
            {
                throw new InvalidOperationException("Kesik ili ikiye ayırmıyor: " + inside[0] + ", " + inside[1]);
            }

            return isFirst ? (first, second) : (second, first);
        }

        // Halkanın bir ucundan öbürüne kadar olan köşeleri, sonra kesiğin ara noktalarıyla başa dönüş.
        private static double[][] Side(double[][] ring, int start, int end, double[][] line, bool isLineForward)
        {
            var side = new List<double[]>();
            for (int i = start; ; i = (i + 1) % ring.Length)
            {
                side.Add(ring[i]);
                if (i == end)
                {
                    break;
                }
            }

            for (int i = 1; i < line.Length - 1; i++)
            {
                side.Add(line[isLineForward ? i : line.Length - 1 - i]);
            }

            return side.ToArray();
        }

        private static int Nearest(double[][] ring, double[] point)
        {
            int best = 0;
            double bestDistance = double.MaxValue;
            for (int i = 0; i < ring.Length; i++)
            {
                double dx = ring[i][0] - point[0];
                double dy = ring[i][1] - point[1];
                double distance = dx * dx + dy * dy;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            return best;
        }

        private static bool Contains(double[][] ring, double[] point)
        {
            bool isInside = false;
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
            {
                if (ring[i][1] > point[1] != ring[j][1] > point[1]
                    && point[0] < (ring[j][0] - ring[i][0]) * (point[1] - ring[i][1]) / (ring[j][1] - ring[i][1]) + ring[i][0])
                {
                    isInside = !isInside;
                }
            }

            return isInside;
        }
    }
}
