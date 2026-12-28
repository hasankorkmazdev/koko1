using System;
using System.Collections.Generic;
using System.IO;
using GeoWar.Map;

namespace GeoWar.Tools
{
    // Denizin her noktasını SeaShare kuralıyla bir kıyı iline bağlar ve bölgelerin arasındaki sınır çizgilerini çıkarır.
    // Anakara, haritadaki en büyük bitişik karadır; ona bağlı olmayan her kara adadır.
    public static class SeaBuilder
    {
        // Hesaplanan alan, harita biriminde; oyundaki MapLayout.ReliefBounds ile aynıdır.
        private const double MinX = 120;
        private const double MinY = 270.2;
        private const double MaxX = 5760;
        private const double MaxY = 3203.8;
        private const double LonScale = 30;
        private const double LatScale = 38.6;
        private const double KmPerDegree = 111.2;

        // Hesap ince gözlerle yapılır, dosyaya kaba gözler yazılır.
        private const int Width = 8192;
        private const int Height = 4096;
        private const int BlockSize = 8;
        private const double CellX = (MaxX - MinX) / Width;
        private const double CellY = (MaxY - MinY) / Height;

        // İllerin arasındaki ince boşluk ve küçük iç su deniz sayılmaz.
        private const int MinSeaCells = 1000;

        // Bazı komşu ülkelerin köşeleri birebir çakışmaz. Bu kadar yakın duran kenarları toplamda bu uzunluğu bulan karalar bitişiktir;
        // dar bir boğazla ayrılan ada (ör. Eğriboz) o uzunluğa varmaz.
        private const double ContactReach = 0.45;
        private const double ContactStep = 0.25;
        private const double MinContactLength = 6;

        // Anakaraya bağlandığı yer haritanın dışında kalan karalar, üstlerindeki bir noktayla: İtalya.
        private static readonly double[][] JoinedOutsideMap = { new[] { 16.5, 40.8 } };

        // Kıyı tonu bu uzaklıkta biter.
        private const double NearKm = 60;

        // Enlem derecesi cinsinden: gözlerin basamağını düzleştirecek kadar.
        private const double LineTolerance = 0.03;

        private const int Nothing = -1;
        private const int HighSea = -2;

        private static readonly int[] StepX = { 1, 0, -1, 0 };
        private static readonly int[] StepY = { 0, 1, 0, -1 };

        public static void Build(string mapPath, string outputPath)
        {
            MapData map;
            using (FileStream stream = File.OpenRead(mapPath))
            {
                map = MapData.ReadFrom(stream);
            }

            bool[] isMainlandRing = FindMainland(map);
            var land = new int[Width * Height];
            var isMainland = new bool[land.Length];
            Array.Fill(land, Nothing);
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                for (int ring = map.ProvinceRingStart[province]; ring < map.ProvinceRingStart[province + 1]; ring++)
                {
                    StampRing(map, ring, province, isMainlandRing[ring], land, isMainland);
                }
            }

            bool[] isSea = FindSeas(land);
            int[] toMainland = FindNearest(i => land[i] != Nothing && isMainland[i]);
            int[] toIsland = FindNearest(i => land[i] != Nothing && !isMainland[i]);

            // Denizde bağlı olunan il, 200 milin ötesinde HighSea; karada ve sayılmayan suda Nothing.
            var claim = new int[land.Length];
            for (int i = 0; i < claim.Length; i++)
            {
                claim[i] = Nothing;
                if (isSea[i])
                {
                    SeaShare.Side side = SeaShare.Of(DistanceKm(i, toMainland[i]), DistanceKm(i, toIsland[i]));
                    claim[i] = side == SeaShare.Side.None ? HighSea : land[side == SeaShare.Side.Mainland ? toMainland[i] : toIsland[i]];
                }
            }

            var sea = new SeaData
            {
                MinX = (float)MinX,
                MinY = (float)MinY,
                MaxX = (float)MaxX,
                MaxY = (float)MaxY,
                Width = Width / BlockSize,
                Height = Height / BlockSize
            };
            FillGrid(sea, land, claim, toMainland, toIsland);
            TraceLines(sea, claim);
            using (FileStream stream = File.Create(outputPath))
            {
                sea.WriteTo(stream);
            }

            PrintShares(map, claim);
            Console.WriteLine("Sınır: " + sea.LineSideA.Length + " çizgi, " + sea.LineX.Length + " köşe. Dosya: " + new FileInfo(outputPath).Length / 1024 + " KB");
        }

        // Ortak köşesi veya uzun ortak sınırı olan halkalar aynı karadadır.
        private static bool[] FindMainland(MapData map)
        {
            int ringCount = map.RingStart.Length - 1;
            var parent = new int[ringCount];
            for (int i = 0; i < ringCount; i++)
            {
                parent[i] = i;
            }

            var ringOf = new Dictionary<(float, float), int>();
            var area = new double[ringCount];
            for (int ring = 0; ring < ringCount; ring++)
            {
                for (int i = map.RingStart[ring], j = map.RingStart[ring + 1] - 1; i < map.RingStart[ring + 1]; j = i, i++)
                {
                    area[ring] += (double)map.VertexX[j] * map.VertexY[i] - (double)map.VertexX[i] * map.VertexY[j];
                    var key = (map.VertexX[i], map.VertexY[i]);
                    if (ringOf.TryGetValue(key, out int other))
                    {
                        parent[Find(parent, ring)] = Find(parent, other);
                    }
                    else
                    {
                        ringOf.Add(key, ring);
                    }
                }
            }

            JoinTouchingLands(map, parent);
            var landArea = new double[ringCount];
            for (int ring = 0; ring < ringCount; ring++)
            {
                landArea[Find(parent, ring)] += Math.Abs(area[ring]) / 2;
            }

            int mainland = Array.IndexOf(landArea, Max(landArea));
            var order = new List<int>();
            for (int ring = 0; ring < ringCount; ring++)
            {
                if (landArea[ring] > 0)
                {
                    order.Add(ring);
                }
            }

            order.Sort((a, b) => landArea[b].CompareTo(landArea[a]));
            Console.WriteLine("Kara parçası: " + order.Count + ". En büyükler:");
            foreach (int root in order.GetRange(0, Math.Min(6, order.Count)))
            {
                int vertex = map.RingStart[root];
                Console.WriteLine("  alan " + landArea[root].ToString("0") + ", boylam " + (map.VertexX[vertex] / LonScale).ToString("0.0") + ", enlem " + (map.VertexY[vertex] / LatScale).ToString("0.0"));
            }

            var mainlands = new HashSet<int> { mainland };
            foreach (double[] point in JoinedOutsideMap)
            {
                mainlands.Add(Find(parent, RingAt(map, point[0] * LonScale, point[1] * LatScale)));
            }

            var result = new bool[ringCount];
            for (int ring = 0; ring < ringCount; ring++)
            {
                result[ring] = mainlands.Contains(Find(parent, ring));
            }

            return result;
        }

        private static void JoinTouchingLands(MapData map, int[] parent)
        {
            var samples = new Dictionary<(int, int), List<(double X, double Y, int Land)>>();
            for (int ring = 0; ring < parent.Length; ring++)
            {
                int own = Find(parent, ring);
                foreach ((double x, double y) in Samples(map, ring))
                {
                    var key = ((int)Math.Floor(x / ContactReach), (int)Math.Floor(y / ContactReach));
                    if (!samples.TryGetValue(key, out List<(double, double, int)> cell))
                    {
                        cell = new List<(double, double, int)>();
                        samples.Add(key, cell);
                    }

                    cell.Add((x, y, own));
                }
            }

            var contact = new Dictionary<(int, int), double>();
            var touched = new HashSet<int>();
            for (int ring = 0; ring < parent.Length; ring++)
            {
                int own = Find(parent, ring);
                foreach ((double x, double y) in Samples(map, ring))
                {
                    touched.Clear();
                    int column = (int)Math.Floor(x / ContactReach);
                    int row = (int)Math.Floor(y / ContactReach);
                    for (int i = 0; i < 9; i++)
                    {
                        if (!samples.TryGetValue((column + i % 3 - 1, row + i / 3 - 1), out List<(double X, double Y, int Land)> cell))
                        {
                            continue;
                        }

                        foreach ((double otherX, double otherY, int other) in cell)
                        {
                            if (other != own && Math.Pow(otherX - x, 2) + Math.Pow(otherY - y, 2) <= ContactReach * ContactReach)
                            {
                                touched.Add(other);
                            }
                        }
                    }

                    foreach (int other in touched)
                    {
                        contact.TryGetValue((own, other), out double length);
                        contact[(own, other)] = length + ContactStep;
                    }
                }
            }

            foreach (KeyValuePair<(int A, int B), double> pair in contact)
            {
                if (pair.Value >= MinContactLength)
                {
                    parent[Find(parent, pair.Key.A)] = Find(parent, pair.Key.B);
                }
            }
        }

        // Halkanın kenarı boyunca eşit aralıklı noktalar.
        private static IEnumerable<(double X, double Y)> Samples(MapData map, int ring)
        {
            for (int i = map.RingStart[ring], j = map.RingStart[ring + 1] - 1; i < map.RingStart[ring + 1]; j = i, i++)
            {
                double dx = map.VertexX[i] - map.VertexX[j];
                double dy = map.VertexY[i] - map.VertexY[j];
                int steps = Math.Max((int)Math.Round(Math.Sqrt(dx * dx + dy * dy) / ContactStep), 1);
                for (int step = 0; step < steps; step++)
                {
                    yield return (map.VertexX[j] + dx * step / steps, map.VertexY[j] + dy * step / steps);
                }
            }
        }

        private static int RingAt(MapData map, double x, double y)
        {
            for (int ring = 0; ring + 1 < map.RingStart.Length; ring++)
            {
                bool isInside = false;
                for (int i = map.RingStart[ring], j = map.RingStart[ring + 1] - 1; i < map.RingStart[ring + 1]; j = i, i++)
                {
                    double iy = map.VertexY[i];
                    double jy = map.VertexY[j];
                    if (iy > y != jy > y && x < map.VertexX[i] + (map.VertexX[j] - map.VertexX[i]) * (y - iy) / (jy - iy))
                    {
                        isInside = !isInside;
                    }
                }

                if (isInside)
                {
                    return ring;
                }
            }

            throw new InvalidDataException("Noktada kara yok: " + x / LonScale + ", " + y / LatScale);
        }

        private static double Max(double[] values)
        {
            double best = double.MinValue;
            foreach (double value in values)
            {
                best = Math.Max(best, value);
            }

            return best;
        }

        private static int Find(int[] parent, int item)
        {
            while (parent[item] != item)
            {
                parent[item] = parent[parent[item]];
                item = parent[item];
            }

            return item;
        }

        // Halkanın içini ve kenarını işaretler; kenar, bir gözden küçük adalar da kaybolmasın diye ayrıca gezilir.
        private static void StampRing(MapData map, int ring, int province, bool isMainlandRing, int[] land, bool[] isMainland)
        {
            int start = map.RingStart[ring];
            int end = map.RingStart[ring + 1];
            double low = double.MaxValue;
            double high = double.MinValue;
            for (int i = start, j = end - 1; i < end; j = i, i++)
            {
                low = Math.Min(low, map.VertexY[i]);
                high = Math.Max(high, map.VertexY[i]);
                double dx = map.VertexX[i] - map.VertexX[j];
                double dy = map.VertexY[i] - map.VertexY[j];
                int steps = (int)(Math.Max(Math.Abs(dx) / CellX, Math.Abs(dy) / CellY) * 2) + 1;
                for (int step = 0; step <= steps; step++)
                {
                    Stamp((int)Math.Floor((map.VertexX[j] + dx * step / steps - MinX) / CellX), (int)Math.Floor((map.VertexY[j] + dy * step / steps - MinY) / CellY));
                }
            }

            var crossings = new List<double>();
            int lastRow = Math.Min((int)((high - MinY) / CellY), Height - 1);
            for (int row = Math.Max((int)((low - MinY) / CellY), 0); row <= lastRow; row++)
            {
                double y = MinY + (row + 0.5) * CellY;
                crossings.Clear();
                for (int i = start, j = end - 1; i < end; j = i, i++)
                {
                    double iy = map.VertexY[i];
                    double jy = map.VertexY[j];
                    if (iy > y != jy > y)
                    {
                        crossings.Add(map.VertexX[i] + (map.VertexX[j] - map.VertexX[i]) * (y - iy) / (jy - iy));
                    }
                }

                crossings.Sort();
                for (int i = 0; i + 1 < crossings.Count; i += 2)
                {
                    int to = (int)Math.Floor((crossings[i + 1] - MinX) / CellX - 0.5);
                    for (int column = (int)Math.Ceiling((crossings[i] - MinX) / CellX - 0.5); column <= to; column++)
                    {
                        Stamp(column, row);
                    }
                }
            }

            void Stamp(int column, int row)
            {
                if (column >= 0 && column < Width && row >= 0 && row < Height)
                {
                    land[row * Width + column] = province;
                    isMainland[row * Width + column] = isMainlandRing;
                }
            }
        }

        private static bool[] FindSeas(int[] land)
        {
            var isSea = new bool[land.Length];
            var isSeen = new bool[land.Length];
            var cells = new List<int>();
            for (int first = 0; first < land.Length; first++)
            {
                if (isSeen[first] || land[first] != Nothing)
                {
                    continue;
                }

                cells.Clear();
                cells.Add(first);
                isSeen[first] = true;
                for (int next = 0; next < cells.Count; next++)
                {
                    int column = cells[next] % Width;
                    int row = cells[next] / Width;
                    for (int side = 0; side < StepX.Length; side++)
                    {
                        int x = column + StepX[side];
                        int y = row + StepY[side];
                        int i = y * Width + x;
                        if (x >= 0 && x < Width && y >= 0 && y < Height && !isSeen[i] && land[i] == Nothing)
                        {
                            isSeen[i] = true;
                            cells.Add(i);
                        }
                    }
                }

                if (cells.Count >= MinSeaCells)
                {
                    foreach (int i in cells)
                    {
                        isSea[i] = true;
                    }
                }
            }

            return isSea;
        }

        // Her gözün en yakın kaynağı. Komşudan komşuya kaynağın yeri taşınır, uzaklık hep kaynağa ölçülür.
        private static int[] FindNearest(Predicate<int> isSource)
        {
            var nearest = new int[Width * Height];
            for (int i = 0; i < nearest.Length; i++)
            {
                nearest[i] = isSource(i) ? i : Nothing;
            }

            for (int row = 0; row < Height; row++)
            {
                SweepRow(row, -1);
            }

            for (int row = Height - 1; row >= 0; row--)
            {
                SweepRow(row, 1);
            }

            return nearest;

            void SweepRow(int row, int from)
            {
                for (int column = 0; column < Width; column++)
                {
                    Take(column, row, column - 1, row);
                    Take(column, row, column - 1, row + from);
                    Take(column, row, column, row + from);
                    Take(column, row, column + 1, row + from);
                }

                for (int column = Width - 1; column >= 0; column--)
                {
                    Take(column, row, column + 1, row);
                }
            }

            void Take(int column, int row, int otherColumn, int otherRow)
            {
                if (otherColumn < 0 || otherColumn >= Width || otherRow < 0 || otherRow >= Height)
                {
                    return;
                }

                int source = nearest[otherRow * Width + otherColumn];
                int i = row * Width + column;
                if (source != Nothing && source != nearest[i] && DistanceKm(i, source) < DistanceKm(i, nearest[i]))
                {
                    nearest[i] = source;
                }
            }
        }

        private static readonly double[] ColumnKm = BuildColumnKm();

        // Boylam derecesi kutba doğru kısalır.
        private static double[] BuildColumnKm()
        {
            var km = new double[Height];
            for (int row = 0; row < Height; row++)
            {
                double lat = (MinY + (row + 0.5) * CellY) / LatScale;
                km[row] = CellX / LonScale * KmPerDegree * Math.Cos(lat * Math.PI / 180);
            }

            return km;
        }

        private static double DistanceKm(int a, int b)
        {
            if (b == Nothing)
            {
                return double.MaxValue;
            }

            int rowA = a / Width;
            int rowB = b / Width;
            double dx = (a % Width - b % Width) * ColumnKm[(rowA + rowB) / 2];
            double dy = (rowA - rowB) * (CellY / LatScale * KmPerDegree);
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static void FillGrid(SeaData sea, int[] land, int[] claim, int[] toMainland, int[] toIsland)
        {
            sea.Province = new ushort[sea.Width * sea.Height];
            sea.Nearness = new byte[sea.Province.Length];
            for (int i = 0; i < sea.Province.Length; i++)
            {
                int cell = (i / sea.Width * BlockSize + BlockSize / 2) * Width + i % sea.Width * BlockSize + BlockSize / 2;
                int province = land[cell] != Nothing ? land[cell] : claim[cell];
                double coastKm = Math.Min(DistanceKm(cell, toMainland[cell]), DistanceKm(cell, toIsland[cell]));
                sea.Province[i] = province < 0 ? SeaData.NoProvince : (ushort)province;
                sea.Nearness[i] = (byte)(Math.Max(1 - coastKm / NearKm, 0) * byte.MaxValue);
            }
        }

        // Gözlerin köşelerinden geçen sınır kenarlarını, iki yanı aynı kalan çizgilere birleştirir.
        private static void TraceLines(SeaData sea, int[] claim)
        {
            var isUsed = new HashSet<(int, int)>();
            var x = new List<float>();
            var y = new List<float>();
            var starts = new List<int> { 0 };
            var sideA = new List<ushort>();
            var sideB = new List<ushort>();

            // Önce kavşaktan çıkanlar, sonra kavşağı olmayan kapalı halkalar.
            for (int pass = 0; pass < 2; pass++)
            {
                for (int row = 0; row <= Height; row++)
                {
                    for (int column = 0; column <= Width; column++)
                    {
                        for (int side = 0; side < StepX.Length; side++)
                        {
                            if (EdgeAt(claim, column, row, side, out _, out _) && (pass == 1 || IsNode(claim, column, row)) && !isUsed.Contains(EdgeKey(column, row, side)))
                            {
                                Trace(column, row, side);
                            }
                        }
                    }
                }
            }

            sea.LineX = x.ToArray();
            sea.LineY = y.ToArray();
            sea.LineStart = starts.ToArray();
            sea.LineSideA = sideA.ToArray();
            sea.LineSideB = sideB.ToArray();

            void Trace(int column, int row, int side)
            {
                EdgeAt(claim, column, row, side, out int a, out int b);
                var line = new List<double[]> { ToDegrees(column, row) };
                while (true)
                {
                    isUsed.Add(EdgeKey(column, row, side));
                    column += StepX[side];
                    row += StepY[side];
                    line.Add(ToDegrees(column, row));
                    if (IsNode(claim, column, row))
                    {
                        break;
                    }

                    int next = Nothing;
                    for (int candidate = 0; candidate < StepX.Length; candidate++)
                    {
                        if (EdgeAt(claim, column, row, candidate, out _, out _) && !isUsed.Contains(EdgeKey(column, row, candidate)))
                        {
                            next = candidate;
                        }
                    }

                    if (next < 0)
                    {
                        break;
                    }

                    side = next;
                }

                foreach (double[] point in RingSimplifier.SimplifyLine(line.ToArray(), LineTolerance, LonScale / LatScale))
                {
                    x.Add((float)(point[0] * LonScale));
                    y.Add((float)(point[1] * LatScale));
                }

                starts.Add(x.Count);
                sideA.Add(a < 0 ? SeaData.NoProvince : (ushort)a);
                sideB.Add(b < 0 ? SeaData.NoProvince : (ushort)b);
            }
        }

        private static double[] ToDegrees(int column, int row)
        {
            return new[] { (MinX + column * CellX) / LonScale, (MinY + row * CellY) / LatScale };
        }

        private static (int, int) EdgeKey(int column, int row, int side)
        {
            int otherColumn = column + StepX[side];
            int otherRow = row + StepY[side];
            return (Math.Min(row, otherRow) * (Width + 1) + Math.Min(column, otherColumn), StepX[side] != 0 ? 0 : 1);
        }

        // Köşeden verilen yöne giden kenarın iki yanındaki deniz ayrı illere mi bağlı?
        private static bool EdgeAt(int[] claim, int column, int row, int side, out int a, out int b)
        {
            int left = Math.Min(column, column + StepX[side]);
            int bottom = Math.Min(row, row + StepY[side]);
            bool isHorizontal = StepX[side] != 0;
            int first = ClaimAt(claim, isHorizontal ? left : left - 1, isHorizontal ? bottom - 1 : bottom);
            int second = ClaimAt(claim, left, bottom);
            a = Math.Min(first, second);
            b = Math.Max(first, second);
            return first != second && first != Nothing && second != Nothing;
        }

        private static int ClaimAt(int[] claim, int column, int row)
        {
            return column < 0 || column >= Width || row < 0 || row >= Height ? Nothing : claim[row * Width + column];
        }

        private static bool IsNode(int[] claim, int column, int row)
        {
            int count = 0;
            (int, int) pair = default;
            bool isMixed = false;
            for (int side = 0; side < StepX.Length; side++)
            {
                if (EdgeAt(claim, column, row, side, out int a, out int b))
                {
                    isMixed |= count > 0 && pair != (a, b);
                    pair = (a, b);
                    count++;
                }
            }

            return count > 0 && (count != 2 || isMixed);
        }

        private static void PrintShares(MapData map, int[] claim)
        {
            PrintShare(map, claim, "Ege", 23.0, 28.2, 36.0, 40.8);
            PrintShare(map, claim, "Karadeniz", 27.4, 41.8, 41.0, 46.8);
            PrintShare(map, claim, "Doğu Akdeniz", 28.0, 36.2, 31.0, 36.9);
        }

        private static void PrintShare(MapData map, int[] claim, string name, double minLon, double maxLon, double minLat, double maxLat)
        {
            var area = new SortedDictionary<string, double>();
            double total = 0;
            for (int row = (int)((minLat * LatScale - MinY) / CellY); row < (maxLat * LatScale - MinY) / CellY; row++)
            {
                for (int column = (int)((minLon * LonScale - MinX) / CellX); column < (maxLon * LonScale - MinX) / CellX; column++)
                {
                    int province = claim[row * Width + column];
                    if (province != Nothing)
                    {
                        byte country = province < 0 ? MapData.NoCountry : map.ProvinceCountry[province];
                        string key = country == MapData.NoCountry ? "sahipsiz" : map.Countries[country];
                        area.TryGetValue(key, out double sum);
                        area[key] = sum + ColumnKm[row];
                        total += ColumnKm[row];
                    }
                }
            }

            var parts = new List<string>();
            foreach (KeyValuePair<string, double> part in area)
            {
                parts.Add(part.Key + " %" + (part.Value / total * 100).ToString("0"));
            }

            Console.WriteLine(name + ": " + string.Join(", ", parts));
        }
    }
}
