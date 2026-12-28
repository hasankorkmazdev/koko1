using System;
using System.Collections.Generic;
using System.IO;
using GeoWar.Map;

namespace GeoWar.Tools
{
    // Orman yoğunluğu görselinden ağaç yerlerini üretir. Her yer bir ağaç grubudur: sık ormanda her göze, seyrek ormanda bazı gözlere bir grup düşer.
    // Göle ve denize ağaç konmaz; grubun görseli de denize taşmaz, kıyıdaki grup içeri kayar. Aynı girdi hep aynı ağaçları verir.
    public static class TreeBuilder
    {
        private const string ForestFile = "forest_density.png";
        private const string ReliefFile = "terrain_relief.png";

        // Görsellerin kapladığı alan, harita biriminde; oyundaki MapLayout.ReliefBounds ile aynıdır.
        private const double MinX = 120;
        private const double MinY = 270.2;
        private const double MaxX = 5760;
        private const double MaxY = 3203.8;
        private const double LatScale = 38.6;

        private const double Spacing = 13;
        private const double Jitter = 0.8;
        private const double ChunkSize = 300;
        private const double MinDensity = 0.2;

        // Grup görselinin haritada kapladığı en büyük kare; oyundaki MapPalette.MaxTreeWorldSize ile aynıdır. Kare, noktanın üstüne (kuzeye) uzanır.
        private const double GroupSize = 14;
        private const int FootprintSteps = 6;

        // Kıyıdaki grup en fazla bu kadar içeri kayar ve başka bir gruba bundan fazla yaklaşmaz.
        private const double MaxShift = 18;
        private const double ShiftStep = 2;
        private const int ShiftDirections = 16;
        private const double MinShiftedGap = 8;

        // Kaynak ağaç türünü ayırmaz: iğne yapraklı payı kuzeye ve engebeye göre artar.
        private const double SouthLat = 40;
        private const double NorthLat = 60;
        private const double SouthConiferShare = 0.2;
        private const double NorthConiferShare = 0.9;
        private const double RuggedConiferShare = 0.6;
        private const double FlatGray = 128;
        private const double RuggedGray = 40;
        private const int ForestReach = 3;
        private const int RuggedReach = 6;

        private const uint PlaceXSeed = 1;
        private const uint PlaceYSeed = 2;
        private const uint DensitySeed = 3;
        private const uint KindSeed = 4;

        private struct Tree
        {
            public double X;
            public double Y;
            public byte Kind;
        }

        public static void Build(string textureFolder, string mapPath, string waterPath, string outputPath)
        {
            GrayPng forest = GrayPng.Read(Path.Combine(textureFolder, ForestFile));
            GrayPng relief = GrayPng.Read(Path.Combine(textureFolder, ReliefFile));
            LandMask lands = LandMask.Read(mapPath);
            WaterData water;
            using (FileStream stream = File.OpenRead(waterPath))
            {
                water = WaterData.ReadFrom(stream);
            }

            var placed = new List<Tree>();
            var coastal = new List<Tree>();
            for (int row = 0; MinY + row * Spacing < MaxY; row++)
            {
                for (int column = 0; MinX + column * Spacing < MaxX; column++)
                {
                    double x = MinX + (column + 0.5 + (Random(column, row, PlaceXSeed) - 0.5) * Jitter) * Spacing;
                    double y = MinY + (row + 0.5 + (Random(column, row, PlaceYSeed) - 0.5) * Jitter) * Spacing;
                    double density = Sample(forest, x, y, ForestReach, value => value / (double)byte.MaxValue);
                    if (density < MinDensity || Random(column, row, DensitySeed) > density || IsLake(water, x, y) || !lands.Contains(new[] { x, y }))
                    {
                        continue;
                    }

                    double north = Math.Clamp((y / LatScale - SouthLat) / (NorthLat - SouthLat), 0, 1);
                    double rugged = Math.Min(Sample(relief, x, y, RuggedReach, value => Math.Abs(value - FlatGray)) / RuggedGray, 1);
                    double coniferShare = SouthConiferShare + (NorthConiferShare - SouthConiferShare) * north + RuggedConiferShare * rugged;
                    byte kind = Random(column, row, KindSeed) < coniferShare ? TreeData.Conifer : TreeData.Broadleaf;
                    (IsGroupOnLand(lands, x, y) ? placed : coastal).Add(new Tree { X = x, Y = y, Kind = kind });
                }
            }

            int shifted = 0;
            foreach (Tree tree in coastal)
            {
                if (TryMoveInland(tree, placed, lands, water, forest, out Tree moved))
                {
                    placed.Add(moved);
                    shifted++;
                }
            }

            Console.WriteLine("Kıyıda içeri kaydırılan: " + shifted + ", yer bulunamayan: " + (coastal.Count - shifted));

            var chunks = new SortedDictionary<(int, int), List<Tree>>();
            int conifers = 0;
            foreach (Tree tree in placed)
            {
                conifers += tree.Kind == TreeData.Conifer ? 1 : 0;

                // Kuzeydeki bölge önce gelir.
                var key = (-(int)(tree.Y / ChunkSize), (int)(tree.X / ChunkSize));
                if (!chunks.TryGetValue(key, out List<Tree> chunk))
                {
                    chunk = new List<Tree>();
                    chunks.Add(key, chunk);
                }

                chunk.Add(tree);
            }

            var all = new List<Tree>();
            var starts = new List<int> { 0 };
            foreach (List<Tree> chunk in chunks.Values)
            {
                chunk.Sort((a, b) => b.Y.CompareTo(a.Y));
                all.AddRange(chunk);
                starts.Add(all.Count);
            }

            var trees = new TreeData
            {
                X = all.ConvertAll(tree => (float)tree.X).ToArray(),
                Y = all.ConvertAll(tree => (float)tree.Y).ToArray(),
                Kind = all.ConvertAll(tree => tree.Kind).ToArray(),
                ChunkStart = starts.ToArray()
            };
            using (FileStream stream = File.Create(outputPath))
            {
                trees.WriteTo(stream);
            }

            Console.WriteLine("Ağaç grubu: " + all.Count + " (iğne yapraklı " + conifers + "), bölge: " + chunks.Count + ", dosya: " + new FileInfo(outputPath).Length / 1024 + " KB");
        }

        private static bool IsGroupOnLand(LandMask lands, double x, double y)
        {
            for (int row = 0; row <= FootprintSteps; row++)
            {
                for (int column = 0; column <= FootprintSteps; column++)
                {
                    double px = x + ((double)column / FootprintSteps - 0.5) * GroupSize;
                    double py = y + (double)row / FootprintSteps * GroupSize;
                    if (!lands.Contains(new[] { px, py }))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // Görseli karaya sığan en yakın ormanlık yeri arar.
        private static bool TryMoveInland(Tree tree, List<Tree> placed, LandMask lands, WaterData water, GrayPng forest, out Tree moved)
        {
            moved = tree;
            for (double distance = ShiftStep; distance <= MaxShift; distance += ShiftStep)
            {
                for (int i = 0; i < ShiftDirections; i++)
                {
                    double angle = 2 * Math.PI * i / ShiftDirections;
                    double x = tree.X + Math.Cos(angle) * distance;
                    double y = tree.Y + Math.Sin(angle) * distance;
                    if (placed.Exists(other => Math.Abs(other.X - x) < MinShiftedGap && Math.Abs(other.Y - y) < MinShiftedGap)
                        || Sample(forest, x, y, ForestReach, value => value / (double)byte.MaxValue) < MinDensity
                        || !IsGroupOnLand(lands, x, y)
                        || IsLake(water, x, y))
                    {
                        continue;
                    }

                    moved.X = x;
                    moved.Y = y;
                    return true;
                }
            }

            return false;
        }

        // Noktanın çevresindeki piksellerin ortalaması.
        private static double Sample(GrayPng image, double x, double y, int reach, Func<byte, double> valueOf)
        {
            int centerX = (int)((x - MinX) / (MaxX - MinX) * image.Width);
            int centerY = (int)((MaxY - y) / (MaxY - MinY) * image.Height);
            double sum = 0;
            int count = 0;
            for (int py = Math.Max(centerY - reach, 0); py <= Math.Min(centerY + reach, image.Height - 1); py++)
            {
                for (int px = Math.Max(centerX - reach, 0); px <= Math.Min(centerX + reach, image.Width - 1); px++)
                {
                    sum += valueOf(image.Pixels[py * image.Width + px]);
                    count++;
                }
            }

            return sum / count;
        }

        private static bool IsLake(WaterData water, double x, double y)
        {
            foreach (WaterTier tier in water.Tiers)
            {
                for (int lake = 0; lake + 1 < tier.LakeStart.Length; lake++)
                {
                    bool isInside = false;
                    int start = tier.LakeStart[lake];
                    int end = tier.LakeStart[lake + 1];
                    for (int i = start, j = end - 1; i < end; j = i, i++)
                    {
                        if (tier.LakeY[i] > y != tier.LakeY[j] > y
                            && x < (tier.LakeX[j] - tier.LakeX[i]) * (y - tier.LakeY[i]) / (tier.LakeY[j] - tier.LakeY[i]) + tier.LakeX[i])
                        {
                            isInside = !isInside;
                        }
                    }

                    if (isInside)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Gözün yerinden çıkan 0-1 arası sayı.
        private static double Random(int column, int row, uint seed)
        {
            unchecked
            {
                uint hash = (uint)column * 374761393u + (uint)row * 668265263u + seed * 2246822519u;
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                hash = (hash ^ (hash >> 15)) * 2246822519u;
                return (hash ^ (hash >> 16)) / (double)uint.MaxValue;
            }
        }
    }
}
