namespace GeoWar.Tools
{
    // Natural Earth'te bulunmayan ama üstünde oyundaki bir baraj duran nehirler. Yatakları elle, yaklaşık yazılmıştır: ağızdan kaynağa, boylam ve enlem.
    public static class ExtraRivers
    {
        // Kaynağın önem sırasında (scalerank) küçük nehir sayılır; son kademede çizilir.
        public const double Rank = 9;

        public static readonly double[][][] Lines =
        {
            // Manavgat Çayı, Antalya: Oymapınar Barajı
            new[]
            {
                new[] { 31.494, 36.738 }, new[] { 31.443, 36.787 }, new[] { 31.490, 36.845 }, new[] { 31.532, 36.909 },
                new[] { 31.570, 36.955 }, new[] { 31.650, 37.030 }, new[] { 31.710, 37.100 }, new[] { 31.740, 37.170 }
            },

            // Arahthos, Epir: Pournari Barajı
            new[]
            {
                new[] { 21.050, 39.030 }, new[] { 21.010, 39.100 }, new[] { 20.985, 39.160 }, new[] { 21.030, 39.172 },
                new[] { 21.060, 39.250 }, new[] { 21.090, 39.350 }, new[] { 21.030, 39.460 }, new[] { 20.990, 39.560 },
                new[] { 20.980, 39.650 }, new[] { 21.050, 39.720 }, new[] { 21.170, 39.770 }
            },

            // Enguri, Samegrelo-Zemo Svaneti: Enguri Barajı
            new[]
            {
                new[] { 41.560, 42.390 }, new[] { 41.750, 42.500 }, new[] { 41.930, 42.620 }, new[] { 42.020, 42.710 },
                new[] { 42.032, 42.759 }, new[] { 42.080, 42.850 }, new[] { 42.190, 42.950 }, new[] { 42.350, 43.030 },
                new[] { 42.630, 43.020 }, new[] { 42.800, 42.980 }, new[] { 43.010, 42.920 }
            }
        };
    }
}
