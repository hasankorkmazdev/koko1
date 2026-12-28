using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using GeoWar.Map;

namespace GeoWar.Tools
{
    // Natural Earth göl ve nehir dosyalarından çizime hazır su dosyası üretir. Karanın dışına taşan nehir kıyıda kesilir.
    // Kaynak: github.com/nvkelso/natural-earth-vector, geojson klasörü (kamu malı).
    public static class WaterBuilder
    {
        private const float LonScale = 30f;
        private const float LatScale = 38.6f;
        private const double MapXScale = (double)LonScale / LatScale;

        // Enlem derecesi cinsinden en büyük sapma; en yakın zoomda birkaç pikseldir.
        private const double Tolerance = 0.01;

        private const int ShoreSteps = 12;
        private const int MinLakePoints = 3;

        // Rusya'nın doğu ucu 180. boylamı geçer; oradaki sular da haritadaki gibi sağa taşınır.
        private const double WestmostRussiaLon = -168;
        private const double FullCircle = 360;

        private static readonly string[] LakeFiles = { "ne_10m_lakes.geojson", "ne_10m_lakes_europe.geojson" };
        private static readonly string[] RiverFiles = { "ne_10m_rivers_lake_centerlines.geojson", "ne_10m_rivers_europe.geojson" };

        // Kaynağın önem sırası (scalerank) bu değere kadar olanlar o kademeye girer; kalanı son kademededir.
        private static readonly double[] LakeTierRanks = { 4, 7 };
        private static readonly double[] RiverTierRanks = { 4, 8 };

        public static void Build(string sourceFolder, string mapPath, string outputPath)
        {
            LandMask lands = LandMask.Read(mapPath);
            int tierCount = LakeTierRanks.Length + 1;
            var lakes = new List<double[][]>[tierCount];
            var rivers = new List<double[][]>[tierCount];
            for (int i = 0; i < tierCount; i++)
            {
                lakes[i] = new List<double[][]>();
                rivers[i] = new List<double[][]>();
            }

            foreach (string file in LakeFiles)
            {
                foreach ((double[][] ring, double rank) in ReadLines(Path.Combine(sourceFolder, file)))
                {
                    double[][] lake = Array.ConvertAll(RingSimplifier.Simplify(new[] { ring }, Tolerance, MapXScale, null)[0], ToMap);
                    if (lake.Length >= MinLakePoints && Array.Exists(lake, point => lands.Contains(point)))
                    {
                        lakes[TierOf(rank, LakeTierRanks)].Add(lake);
                    }
                }
            }

            foreach (string file in RiverFiles)
            {
                foreach ((double[][] line, double rank) in ReadLines(Path.Combine(sourceFolder, file)))
                {
                    AddRiver(line, rank);
                }
            }

            foreach (double[][] line in ExtraRivers.Lines)
            {
                AddRiver(line, ExtraRivers.Rank);
            }

            void AddRiver(double[][] line, double rank)
            {
                double[][] river = Array.ConvertAll(RingSimplifier.SimplifyLine(line, Tolerance, MapXScale), ToMap);
                rivers[TierOf(rank, RiverTierRanks)].AddRange(KeepOnLand(river, lands));
            }

            var water = new WaterData { Tiers = new WaterTier[tierCount] };
            for (int i = 0; i < tierCount; i++)
            {
                water.Tiers[i] = BuildTier(lakes[i], rivers[i], out int failedLakes);
                Console.WriteLine("Kademe " + i + ": " + lakes[i].Count + " göl, " + water.Tiers[i].LakeX.Length + " köşe, temiz kesilemeyen " + failedLakes
                    + "; " + rivers[i].Count + " nehir parçası, " + water.Tiers[i].RiverX.Length + " köşe");
            }

            using (FileStream stream = File.Create(outputPath))
            {
                water.WriteTo(stream);
            }

            Console.WriteLine("Dosya: " + new FileInfo(outputPath).Length / 1024 + " KB");
        }

        private static int TierOf(double rank, double[] tierRanks)
        {
            int tier = Array.FindIndex(tierRanks, last => rank <= last);
            return tier < 0 ? tierRanks.Length : tier;
        }

        private static WaterTier BuildTier(List<double[][]> lakes, List<double[][]> rivers, out int failedLakes)
        {
            var tier = new WaterTier();
            Flatten(lakes, out double[] lakeX, out double[] lakeY, out tier.LakeStart);
            Flatten(rivers, out double[] riverX, out double[] riverY, out tier.RiverStart);

            failedLakes = 0;
            var triangles = new List<int>();
            for (int lake = 0; lake < lakes.Count; lake++)
            {
                int start = tier.LakeStart[lake];
                if (!PolygonTriangulator.Triangulate(lakeX, lakeY, start, tier.LakeStart[lake + 1] - start, start, triangles))
                {
                    failedLakes++;
                }
            }

            tier.LakeTriangles = triangles.ToArray();
            tier.LakeX = Array.ConvertAll(lakeX, value => (float)value);
            tier.LakeY = Array.ConvertAll(lakeY, value => (float)value);
            tier.RiverX = Array.ConvertAll(riverX, value => (float)value);
            tier.RiverY = Array.ConvertAll(riverY, value => (float)value);
            return tier;
        }

        private static void Flatten(List<double[][]> lines, out double[] x, out double[] y, out int[] start)
        {
            var allX = new List<double>();
            var allY = new List<double>();
            start = new int[lines.Count + 1];
            for (int i = 0; i < lines.Count; i++)
            {
                foreach (double[] point in lines[i])
                {
                    allX.Add(point[0]);
                    allY.Add(point[1]);
                }

                start[i + 1] = allX.Count;
            }

            x = allX.ToArray();
            y = allY.ToArray();
        }

        // Gölün yalnızca dış halkası okunur; göldeki adalar çizilmez.
        private static IEnumerable<(double[][] Points, double Rank)> ReadLines(string path)
        {
            using (JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(path)))
            {
                foreach (JsonElement feature in document.RootElement.GetProperty("features").EnumerateArray())
                {
                    JsonElement geometry = feature.GetProperty("geometry");
                    if (geometry.ValueKind == JsonValueKind.Null || geometry.GetProperty("coordinates").GetArrayLength() == 0)
                    {
                        continue;
                    }

                    double rank = feature.GetProperty("properties").GetProperty("scalerank").GetDouble();
                    JsonElement coordinates = geometry.GetProperty("coordinates");
                    switch (geometry.GetProperty("type").GetString())
                    {
                        case "LineString":
                            yield return (ReadPoints(coordinates, false), rank);
                            break;
                        case "Polygon":
                            yield return (ReadPoints(coordinates[0], true), rank);
                            break;
                        case "MultiLineString":
                            foreach (JsonElement line in coordinates.EnumerateArray())
                            {
                                yield return (ReadPoints(line, false), rank);
                            }

                            break;
                        case "MultiPolygon":
                            foreach (JsonElement polygon in coordinates.EnumerateArray())
                            {
                                yield return (ReadPoints(polygon[0], true), rank);
                            }

                            break;
                    }
                }
            }
        }

        private static double[][] ReadPoints(JsonElement line, bool isRing)
        {
            var points = new List<double[]>();
            foreach (JsonElement point in line.EnumerateArray())
            {
                double lon = point[0].GetDouble();
                points.Add(new[] { lon < WestmostRussiaLon ? lon + FullCircle : lon, point[1].GetDouble() });
            }

            // GeoJSON halkası ilk noktayı sonda tekrar eder.
            if (isRing)
            {
                points.RemoveAt(points.Count - 1);
            }

            return points.ToArray();
        }

        private static double[] ToMap(double[] point)
        {
            return new[] { point[0] * LonScale, point[1] * LatScale };
        }

        private static List<double[][]> KeepOnLand(double[][] line, LandMask lands)
        {
            var parts = new List<double[][]>();
            var part = new List<double[]>();
            double[] previous = null;
            bool wasLand = false;
            foreach (double[] point in line)
            {
                bool isLand = lands.Contains(point);
                if (previous != null && isLand != wasLand)
                {
                    part.Add(isLand ? ShorePoint(lands, point, previous) : ShorePoint(lands, previous, point));
                }

                if (isLand)
                {
                    part.Add(point);
                }
                else
                {
                    AddPart(parts, part);
                }

                previous = point;
                wasLand = isLand;
            }

            AddPart(parts, part);
            return parts;
        }

        private static void AddPart(List<double[][]> parts, List<double[]> part)
        {
            if (part.Count > 1)
            {
                parts.Add(part.ToArray());
            }

            part.Clear();
        }

        private static double[] ShorePoint(LandMask lands, double[] land, double[] sea)
        {
            for (int i = 0; i < ShoreSteps; i++)
            {
                var middle = new[] { (land[0] + sea[0]) / 2, (land[1] + sea[1]) / 2 };
                if (lands.Contains(middle))
                {
                    land = middle;
                }
                else
                {
                    sea = middle;
                }
            }

            return land;
        }
    }
}
