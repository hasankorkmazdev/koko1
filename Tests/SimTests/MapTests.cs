using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using GeoWar.Game;
using GeoWar.Map;
using GeoWar.Simulation;
using GeoWar.Tools;

namespace GeoWar.Tests
{
    public static class MapTests
    {
        private const string RegionFile = "Assets/Data/Resources/map_region.bytes";
        private const string WaterFile = "Assets/Data/Resources/map_water.bytes";
        private const string TreeFile = "Assets/Data/Resources/map_trees.bytes";
        private const string SeaFile = "Assets/Data/Resources/map_sea.bytes";
        private const string DamFile = "Assets/Data/Resources/map_dams.json";
        private const string UiFile = "Assets/Data/Resources/ui.json";
        private const float LonScale = 30f;
        private const float LatScale = 38.6f;
        private const int AzerbaijanRegions = 14;
        private const double MinColorDistance = 12;
        private const int RussianRegions = 84;

        public static void Run(Action<string, bool> check)
        {
            ConcavePolygonIsCoveredExactly(check);
            RingUnionKeepsOnlyTheOuterBorder(check);
            LandBeyondAnEdgeIsNotSea(check);
            LabelTakesTheWidestSpan(check);
            IconsStayInsideTheCity(check);
            CountryNameTiltsOnlyWhenItPays(check);
            CountryNameCrossesOnlyItsOwnSea(check);
            SimplifiedNeighborsKeepTheirSharedBorder(check);
            RegionFileFindsKnownPlaces(check);
            WaterFileHasKnownWaters(check);
            TreesGrowInRealForests(check);
            BorderDistanceFollowsTheOwners(check);
            DamsStandOnDrawnWater(check);
            OnlyFinishedDamsAreShown(check);
            SeaIsSharedByTheRule(check);
            SeaFileHasKnownZones(check);
            SimplifiedLineKeepsItsEnds(check);
        }

        private static void SimplifiedLineKeepsItsEnds(Action<string, bool> check)
        {
            var line = new[] { new double[] { 0, 0 }, new[] { 1, 0.001 }, new double[] { 2, 0 }, new double[] { 2, 2 } };
            double[][] simplified = RingSimplifier.SimplifyLine(line, 0.01, 1);
            check("nehir sadeleşince uçları ve köşesi kalır", simplified.Length == 3 && simplified[0] == line[0] && simplified[1] == line[2] && simplified[2] == line[3]);
        }

        private static void WaterFileHasKnownWaters(Action<string, bool> check)
        {
            WaterData water;
            using (FileStream stream = File.OpenRead(WaterFile))
            {
                water = WaterData.ReadFrom(stream);
            }

            check("su: üç kademe var", water.Tiers.Length == 3);
            check("su: Van Gölü ilk kademede", IsLake(water.Tiers[0], 42.9f, 38.6f));
            check("su: Tuz Gölü ilk kademede", IsLake(water.Tiers[0], 33.4f, 38.8f));
            check("su: Hazar göl olarak çizilmez", !IsLake(water.Tiers[0], 51f, 40f));
            check("su: Ankara göl değil", !Array.Exists(water.Tiers, tier => IsLake(tier, 32.85f, 39.93f)));
            check("su: Fırat ilk kademede Birecik'ten geçer", RiverPasses(water.Tiers[0], 37.98f, 37.03f));
            check("su: Nil ilk kademede Kahire'den geçer", RiverPasses(water.Tiers[0], 31.23f, 30.04f));

            bool isValid = true;
            foreach (WaterTier tier in water.Tiers)
            {
                isValid &= tier.LakeX.Length == tier.LakeY.Length && tier.LakeStart[tier.LakeStart.Length - 1] == tier.LakeX.Length;
                isValid &= tier.RiverX.Length == tier.RiverY.Length && tier.RiverStart[tier.RiverStart.Length - 1] == tier.RiverX.Length;
                isValid &= tier.LakeTriangles.Length % 3 == 0 && Array.TrueForAll(tier.LakeTriangles, index => index >= 0 && index < tier.LakeX.Length);
            }

            check("su: dizinler tutarlı", isValid);

            using (var copy = new MemoryStream())
            {
                water.WriteTo(copy);
                check("su: yazılan dosya aynı okunur", copy.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(WaterFile)));
            }
        }

        private static void SeaIsSharedByTheRule(Action<string, bool> check)
        {
            check("deniz payı: 100 km aralıkta 74. kilometre anakaranın", SeaShare.Of(74, 26) == SeaShare.Side.Mainland);
            check("deniz payı: 100 km aralıkta 76. kilometre adanın", SeaShare.Of(76, 24) == SeaShare.Side.Island);
            check("deniz payı: 200 milden uzak kıyı hak iddia edemez", SeaShare.Of(371, 300) == SeaShare.Side.Island && SeaShare.Of(300, 371) == SeaShare.Side.Mainland);
            check("deniz payı: ikisi de uzaksa açık deniz", SeaShare.Of(371, 371) == SeaShare.Side.None);
        }

        private static void SeaFileHasKnownZones(Action<string, bool> check)
        {
            SeaData sea;
            MapData map;
            using (FileStream stream = File.OpenRead(SeaFile))
            {
                sea = SeaData.ReadFrom(stream);
            }

            using (FileStream stream = File.OpenRead(RegionFile))
            {
                map = MapData.ReadFrom(stream);
            }

            check("deniz: Antalya Körfezi Türkiye'nin", SeaOwner(sea, map, 30.9f, 36.4f) == "TR");
            check("deniz: Sinop açığı Türkiye'nin", SeaOwner(sea, map, 35.2f, 42.6f) == "TR");
            check("deniz: Girit'in güneyi Yunanistan'ın", SeaOwner(sea, map, 25f, 34.5f) == "GR");
            check("deniz: Soçi açığı Rusya'nın", SeaOwner(sea, map, 39f, 43.4f) == "RU");
            check("deniz: İskenderiye açığı Mısır'ın", SeaOwner(sea, map, 29.8f, 31.8f) == "EG");
            check("deniz: Larnaka açığı Kıbrıs'ın", SeaOwner(sea, map, 33.8f, 34.7f) == "CY");
            check("deniz: Girne açığı KKTC'nin", SeaOwner(sea, map, 33.3f, 35.45f) == "KKTC");

            bool isValid = sea.LineStart[sea.LineStart.Length - 1] == sea.LineX.Length && sea.LineSideA.Length == sea.LineStart.Length - 1;
            for (int line = 0; line < sea.LineSideA.Length; line++)
            {
                isValid &= sea.LineSideA[line] != sea.LineSideB[line] && sea.LineStart[line + 1] - sea.LineStart[line] >= 2;
                isValid &= IsProvinceOrNone(sea.LineSideA[line], map) && IsProvinceOrNone(sea.LineSideB[line], map);
            }

            check("deniz: sınırların iki yanı ayrı ve geçerli", isValid && Array.TrueForAll(sea.Province, province => IsProvinceOrNone(province, map)));

            using (var copy = new MemoryStream())
            {
                sea.WriteTo(copy);
                check("deniz: dosya aynen yazılıp okunur", System.Linq.Enumerable.SequenceEqual(copy.ToArray(), File.ReadAllBytes(SeaFile)));
            }
        }

        private static bool IsProvinceOrNone(ushort province, MapData map)
        {
            return province == SeaData.NoProvince || province < map.ProvinceCount;
        }

        private static string SeaOwner(SeaData sea, MapData map, float lon, float lat)
        {
            ushort province = sea.ProvinceAt(lon * LonScale, lat * LatScale);
            return province == SeaData.NoProvince || map.ProvinceCountry[province] == MapData.NoCountry ? "" : map.Countries[map.ProvinceCountry[province]];
        }

        // Akarsulu her şehrin bir baraj yeri vardır; yer o şehrin içinde ve çizili bir nehrin veya gölün üstündedir.
        private static void DamsStandOnDrawnWater(Action<string, bool> check)
        {
            const float MaxDistance = 0.1f;
            DamSiteData data = JsonSerializer.Deserialize<DamSiteData>(File.ReadAllText(DamFile), new JsonSerializerOptions { IncludeFields = true });
            MapData map;
            WaterData water;
            using (FileStream stream = File.OpenRead(RegionFile))
            {
                map = MapData.ReadFrom(stream);
            }

            using (FileStream stream = File.OpenRead(WaterFile))
            {
                water = WaterData.ReadFrom(stream);
            }

            var siteCities = new HashSet<string>();
            foreach (DamSite dam in data.Dams)
            {
                siteCities.Add(dam.Id);
                float x = dam.Lon * LonScale;
                float y = dam.Lat * LatScale;
                int city = MapHitTest.FindProvince(map, x, y);
                check("baraj yeri kendi şehrinde: " + dam.Name, city != MapHitTest.NotFound && map.ProvinceIds[city] == dam.Id && map.ProvinceNames[city] == dam.Name);
                check("baraj çizili suyun üstünde: " + dam.Name, Array.Exists(water.Tiers, tier =>
                    LineDistance(tier.RiverX, tier.RiverY, tier.RiverStart, x, y, false) < MaxDistance || LineDistance(tier.LakeX, tier.LakeY, tier.LakeStart, x, y, true) < MaxDistance));
            }

            var riverCities = new HashSet<string>();
            foreach (DepositCountryData country in DepositTests.LoadData().Resources.Find(resource => resource.Building == data.Building).Countries)
            {
                foreach (DepositProvinceData province in country.Provinces)
                {
                    riverCities.Add(province.Id);
                }
            }

            check("baraj: akarsulu her şehrin tek yeri var", siteCities.Count == data.Dams.Count && siteCities.SetEquals(riverCities));
        }

        private static double LineDistance(float[] lineX, float[] lineY, int[] starts, float x, float y, bool isRing)
        {
            double best = double.MaxValue;
            for (int line = 0; line + 1 < starts.Length; line++)
            {
                int start = starts[line];
                int end = starts[line + 1];
                for (int i = isRing ? start : start + 1; i < end; i++)
                {
                    int j = i == start ? end - 1 : i - 1;
                    double dx = lineX[i] - lineX[j];
                    double dy = lineY[i] - lineY[j];
                    double length = dx * dx + dy * dy;
                    double t = length == 0 ? 0 : Math.Clamp(((x - lineX[j]) * dx + (y - lineY[j]) * dy) / length, 0, 1);
                    double ex = x - lineX[j] - t * dx;
                    double ey = y - lineY[j] - t * dy;
                    best = Math.Min(best, Math.Sqrt(ex * ex + ey * ey));
                }
            }

            return best;
        }

        private static void OnlyFinishedDamsAreShown(Action<string, bool> check)
        {
            const int Dam = 3;
            var world = new WorldState(1, 2, 4, 1);
            world.CitySlotStart[1] = 2;
            world.CitySlotStart[2] = 4;
            Array.Fill(world.FacilityBuilding, WorldState.NoBuilding);
            var cities = new[] { 0, 1 };
            var isBuilt = new bool[2];
            check("baraj: boş dünyada değişiklik yok", !DamSites.Refresh(world, Dam, cities, isBuilt));

            world.FacilityBuilding[3] = Dam;
            world.FacilityBuildDays[3] = 5;
            check("baraj: yapımı sürerken çizilmez", !DamSites.Refresh(world, Dam, cities, isBuilt) && !isBuilt[1]);

            world.FacilityBuildDays[3] = 0;
            check("baraj: bitince kendi şehrinde çizilir", DamSites.Refresh(world, Dam, cities, isBuilt) && isBuilt[1] && !isBuilt[0]);

            world.FacilityBuilding[3] = WorldState.NoBuilding;
            check("baraj: yıkılınca kalkar", DamSites.Refresh(world, Dam, cities, isBuilt) && !isBuilt[1]);
        }

        private static void BorderDistanceFollowsTheOwners(Action<string, bool> check)
        {
            // Yan yana iki 10 birimlik kare; harita 20x10, çevresi deniz sayılmaz çünkü görselin dışıdır.
            MapData map = Shapes(new float[] { 0, 0, 10, 0, 10, 10, 0, 10 }, new float[] { 10, 0, 20, 0, 20, 10, 10, 10 });
            var borders = new BorderDistance(map, 0, 0, 20, 10, 20, 10);
            var pixels = new byte[200];
            borders.Compute(new[] { 0, 1 }, 10, pixels);
            int row = 5 * 20;
            check("ülke bandı: sınırda en küçük", pixels[row + 9] < 20 && pixels[row + 10] < 20);
            check("ülke bandı: içeri doğru artar", pixels[row + 4] > pixels[row + 7] && pixels[row + 15] > pixels[row + 12]);

            borders.Compute(new[] { 0, 0 }, 10, pixels);
            check("ülke bandı: şehir alınınca aradaki sınır kalkar", Array.TrueForAll(pixels, value => value == byte.MaxValue));
        }

        private static void TreesGrowInRealForests(Action<string, bool> check)
        {
            TreeData trees;
            using (FileStream stream = File.OpenRead(TreeFile))
            {
                trees = TreeData.ReadFrom(stream);
            }

            check("ağaç: Bolu ormanlık", TreesNear(trees, 31.6f, 40.9f) > 0);
            check("ağaç: Komi taygası ormanlık", TreesNear(trees, 55f, 62f) > 0);
            check("ağaç: Konya ovası boş", TreesNear(trees, 33f, 38f) == 0);
            check("ağaç: Mısır çölü boş", TreesNear(trees, 28f, 27f) == 0);
            check("ağaç: iki tür de var", Array.IndexOf(trees.Kind, TreeData.Conifer) >= 0 && Array.IndexOf(trees.Kind, TreeData.Broadleaf) >= 0);

            bool isSorted = trees.ChunkStart[0] == 0 && trees.ChunkStart[trees.ChunkStart.Length - 1] == trees.X.Length;
            for (int chunk = 0; chunk + 1 < trees.ChunkStart.Length; chunk++)
            {
                for (int i = trees.ChunkStart[chunk] + 1; i < trees.ChunkStart[chunk + 1]; i++)
                {
                    isSorted &= trees.Y[i] <= trees.Y[i - 1];
                }
            }

            check("ağaç: her bölge kuzeyden güneye sıralı", isSorted);
            check("ağaç: Karadeniz kıyısında grup denize taşmaz", GroupsStayOnLand(trees, 27f, 42f, 40.5f, 43f));
            check("ağaç: Doğu Karadeniz ormanlık", TreesNear(trees, 40f, 40.7f) > 0);
        }

        // Grubun görseli noktanın üstüne uzanır; en büyük halinin köşeleri de karada olmalıdır.
        private static bool GroupsStayOnLand(TreeData trees, float minLon, float maxLon, float minLat, float maxLat)
        {
            const float GroupSize = 14f;
            MapData map;
            using (FileStream stream = File.OpenRead(RegionFile))
            {
                map = MapData.ReadFrom(stream);
            }

            for (int i = 0; i < trees.X.Length; i++)
            {
                float x = trees.X[i];
                float y = trees.Y[i];
                if (x < minLon * LonScale || x > maxLon * LonScale || y < minLat * LatScale || y > maxLat * LatScale)
                {
                    continue;
                }

                if (!IsLand(map, x - GroupSize / 2f, y) || !IsLand(map, x + GroupSize / 2f, y) || !IsLand(map, x - GroupSize / 2f, y + GroupSize)
                    || !IsLand(map, x, y + GroupSize) || !IsLand(map, x + GroupSize / 2f, y + GroupSize))
                {
                    return false;
                }
            }

            return true;
        }

        // İllerin arasındaki ince boşluk deniz sayılmaz.
        private static bool IsLand(MapData map, float x, float y)
        {
            const float GapReach = 0.5f;
            return MapHitTest.FindProvince(map, x, y) != MapHitTest.NotFound
                || MapHitTest.FindProvince(map, x - GapReach, y) != MapHitTest.NotFound
                || MapHitTest.FindProvince(map, x + GapReach, y) != MapHitTest.NotFound
                || MapHitTest.FindProvince(map, x, y - GapReach) != MapHitTest.NotFound
                || MapHitTest.FindProvince(map, x, y + GapReach) != MapHitTest.NotFound;
        }

        // Yaklaşık yarım derece içindeki ağaç sayısı.
        private static int TreesNear(TreeData trees, float lon, float lat)
        {
            const float Reach = 15f;
            int count = 0;
            for (int i = 0; i < trees.X.Length; i++)
            {
                count += Math.Abs(trees.X[i] - lon * LonScale) < Reach && Math.Abs(trees.Y[i] - lat * LatScale) < Reach ? 1 : 0;
            }

            return count;
        }

        private static bool IsLake(WaterTier tier, float lon, float lat)
        {
            float x = lon * LonScale;
            float y = lat * LatScale;
            for (int i = 0; i < tier.LakeTriangles.Length; i += 3)
            {
                float ab = Side(tier, tier.LakeTriangles[i], tier.LakeTriangles[i + 1], x, y);
                float bc = Side(tier, tier.LakeTriangles[i + 1], tier.LakeTriangles[i + 2], x, y);
                float ca = Side(tier, tier.LakeTriangles[i + 2], tier.LakeTriangles[i], x, y);
                if ((ab >= 0 && bc >= 0 && ca >= 0) || (ab <= 0 && bc <= 0 && ca <= 0))
                {
                    return true;
                }
            }

            return false;
        }

        private static float Side(WaterTier tier, int a, int b, float x, float y)
        {
            return (tier.LakeX[b] - tier.LakeX[a]) * (y - tier.LakeY[a]) - (tier.LakeY[b] - tier.LakeY[a]) * (x - tier.LakeX[a]);
        }

        // Nehrin bir köşesi noktanın yaklaşık 30 km yakınında mı?
        private static bool RiverPasses(WaterTier tier, float lon, float lat)
        {
            const float Reach = 10f;
            for (int i = 0; i < tier.RiverX.Length; i++)
            {
                if (Math.Abs(tier.RiverX[i] - lon * LonScale) < Reach && Math.Abs(tier.RiverY[i] - lat * LatScale) < Reach)
                {
                    return true;
                }
            }

            return false;
        }

        private static void RingUnionKeepsOnlyTheOuterBorder(Action<string, bool> check)
        {
            double[][] left = Square(0, 0, 2);
            double[][] right = Reversed(Square(2, 0, 2));
            double[][] island = Square(10, 10, 1);
            double[][] enclave = Square(0.5, 0.5, 1);

            List<double[][]> merged = RingUnion.Merge(new List<double[][]> { left, right });
            check("birleşme: bitişik iki kare tek halka olur", merged.Count == 1);
            check("birleşme: alan toplanır", merged.Count == 1 && Math.Abs(Area(merged[0]) - 8) < 1e-9);

            check("birleşme: uzaktaki ada ayrı kalır", RingUnion.Merge(new List<double[][]> { left, island }).Count == 2);

            List<double[][]> withEnclave = RingUnion.Merge(new List<double[][]> { left, enclave });
            check("birleşme: içerideki parça düşer", withEnclave.Count == 1 && Math.Abs(Area(withEnclave[0]) - 4) < 1e-9);

            // Ortası boş dört kare: dış sınır kalır, ortadaki delik atılır.
            var ring = new List<double[][]>
            {
                Square(0, 0, 1), Square(1, 0, 1), Square(2, 0, 1),
                Square(0, 1, 1), Square(2, 1, 1),
                Square(0, 2, 1), Square(1, 2, 1), Square(2, 2, 1)
            };
            List<double[][]> withHole = RingUnion.Merge(ring);
            check("birleşme: oluşan delik atılır", withHole.Count == 1 && Math.Abs(Area(withHole[0]) - 9) < 1e-9);

            check("içeride: tümü içerideki parça sayılır", RingUnion.IsInside(enclave, left));
            check("içeride: bitişik komşu sayılmaz", !RingUnion.IsInside(right, left));
            check("içeride: uzaktaki ada sayılmaz", !RingUnion.IsInside(island, left));
        }

        private static void LabelTakesTheWidestSpan(Action<string, bool> check)
        {
            // İl 0: altta 10 geniş ve 4 yüksek, üstte 2 geniş kule. İl 1: sağına bitişik kare. İl 2: denizin ötesinde ada.
            MapData map = Shapes(
                new float[] { 0, 0, 10, 0, 10, 4, 2, 4, 2, 20, 0, 20 },
                new float[] { 10, 0, 14, 0, 14, 4, 10, 4 },
                new float[] { 20, 0, 30, 0, 30, 4, 20, 4 });
            var finder = new LabelSpanFinder(map);
            const float ratio = 0.2f;

            LabelSpan one = finder.Find(new[] { 0 }, ratio);
            check("ad yeri: en geniş yatay aralığın ortası", Near(one.X, 5f) && Near(one.Width, 10f) && one.Y > 0f && one.Y < 4f);
            LabelSpan joined = finder.Find(new[] { 0, 1 }, ratio);
            check("ad yeri: bitişik iller tek aralıktır", Near(joined.X, 7f) && Near(joined.Width, 14f));
            LabelSpan split = finder.Find(new[] { 0, 1, 2 }, ratio);
            check("ad yeri: karada kalan ad denizi geçmez", Near(split.X, 7f) && Near(split.Width, 14f));
            LabelSpan tall = finder.Find(new[] { 0 }, 5f);
            check("ad yeri: yüksek yazı dar ama yüksek yere geçer", tall.X < 2f && tall.Height > 15f);
        }

        private static void IconsStayInsideTheCity(Action<string, bool> check)
        {
            // Altta 10 geniş ve 4 yüksek, solda 2 geniş kule. Satır yüksekliği 20 / 48 birimdir.
            MapData map = Shapes(new float[] { 0, 0, 10, 0, 10, 4, 2, 4, 2, 20, 0, 20 });
            CityShape shape = new LabelSpanFinder(map).Shape(0);
            var none = new MapBox[0];

            bool fits = shape.TryFit(3f, 1f, 5f, 2f, none, out float x, out float y);
            check("simge yeri: istenen yer boşsa orada durur", fits && Near(x, 5f) && Math.Abs(y - 2f) < 0.5f);
            fits = shape.TryFit(3f, 1f, 9.5f, 2f, none, out x, out y);
            check("simge yeri: sınıra taşan içeri çekilir", fits && Near(x, 8.5f));
            fits = shape.TryFit(3f, 1f, 5f, 2f, new[] { new MapBox(3f, 0f, 7f, 4f) }, out x, out y);
            check("simge yeri: dolu yere binmez", fits && (x <= 1.51f || x >= 8.49f));
            fits = shape.TryFit(1f, 6f, 8f, 2f, none, out x, out y);
            check("simge yeri: yüksek kutu kuleye geçer", fits && x <= 1.51f);
            check("simge yeri: sığmayan kutuya yer yoktur", !shape.TryFit(3f, 6f, 5f, 2f, none, out x, out y));
        }

        // Tüm iller, ülkeler ve oyunun kullandığı oranlar.
        private static void LabelsStayInside(Action<string, bool> check, MapData map)
        {
            var finder = new LabelSpanFinder(map);
            var outside = new List<string>();
            var byCountry = new List<int>[map.Countries.Length];
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                int country = map.ProvinceCountry[province];
                if (country == MapData.NoCountry)
                {
                    continue;
                }

                byCountry[country] = byCountry[country] ?? new List<int>();
                byCountry[country].Add(province);
                LabelSpan span = finder.Find(new[] { province }, 0.5f);
                if (span.Width <= 0f || MapHitTest.FindProvince(map, span.X, span.Y) != province)
                {
                    outside.Add(map.ProvinceNames[province]);
                }
            }

            check("ad yeri: her şehrin adı kendi sınırında " + string.Join(", ", outside), outside.Count == 0);

            // Kutunun boyu şehrin üçte biridir; köşeler satır kalınlığı kadar içeriden yoklanır.
            const float share = 0.3f;
            const float corner = 0.45f;
            int fitted = 0;
            var spilled = new List<string>();
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                if (map.ProvinceCountry[province] == MapData.NoCountry)
                {
                    continue;
                }

                float width = (map.MaxX[province] - map.MinX[province]) * share;
                float height = (map.MaxY[province] - map.MinY[province]) * share;
                if (!finder.Shape(province).TryFit(width, height, map.CenterX[province], map.CenterY[province], new MapBox[0], out float x, out float y))
                {
                    continue;
                }

                fitted++;
                foreach ((float dx, float dy) in new[] { (-corner, -corner), (corner, -corner), (-corner, corner), (corner, corner) })
                {
                    int found = MapHitTest.FindProvince(map, x + dx * width, y + dy * height);
                    if (found != province && found != MapHitTest.NotFound)
                    {
                        spilled.Add(map.ProvinceNames[province]);
                    }
                }
            }

            check("simge yeri: hiçbir şehirde komşuya taşmaz " + string.Join(", ", spilled), fitted > 0 && spilled.Count == 0);

            bool isInside = true;
            bool isReadable = true;
            for (int country = 0; country < byCountry.Length; country++)
            {
                LabelSpan span = finder.FindTilted(byCountry[country], 0.25f, 40f, 1.1f);
                isReadable &= Math.Abs(span.Angle) <= 40f && (span.Angle != 0f || map.Countries[country] != "IQ") && (span.Angle == 0f || map.Countries[country] != "TR");
                int found = MapHitTest.FindProvince(map, span.X, span.Y);
                isInside &= found == MapHitTest.NotFound || map.ProvinceCountry[found] == country;
            }

            check("ad yeri: hiçbir ülkenin adı başka ülkede durmaz", isInside);
            check("ad yeri: Irak eğik, Türkiye yatay, hiçbiri 40 dereceyi geçmez", isReadable);
        }

        // İki ada ve aralarındaki boşluk; ortadaki kare başka ülkenin adası veya karasıdır.
        private static void CountryNameCrossesOnlyItsOwnSea(Action<string, bool> check)
        {
            MapData map = Shapes(
                new float[] { 0, 0, 10, 0, 10, 4, 0, 4 },
                new float[] { 20, 0, 30, 0, 30, 4, 20, 4 },
                new float[] { 14, 0, 16, 0, 16, 4, 14, 4 });
            var ours = new[] { 0, 1 };
            LabelSpan sea = Tilted(map, ours, 0, 1);
            check("ülke adı: iki ada arasındaki denizi geçer", Near(sea.X, 15f) && Near(sea.Width, 30f));
            check("ülke adı: araya giren yabancı ada böler", Near(Tilted(map, ours, 0, 1, 2).Width, 10f));

            // Boşluğun tamamı yabancı kara: aradaki uçlar kıyı değildir, yalnızca dış kenarlar kıyıdır.
            map.CoastLines = new[] { 3, 0, 5, 6 };
            check("ülke adı: aradaki yabancı kara böler", Near(new LabelSpanFinder(map).FindTilted(ours, 0.1f, 40f, 1.1f).Width, 10f));
        }

        // Yazılan şekillerin bütün kenarları kıyıdır.
        private static LabelSpan Tilted(MapData map, int[] provinces, params int[] coastRings)
        {
            var coast = new List<int>();
            foreach (int ring in coastRings)
            {
                int start = map.RingStart[ring];
                int end = map.RingStart[ring + 1];
                for (int i = start; i < end; i++)
                {
                    coast.Add(i);
                    coast.Add(i + 1 < end ? i + 1 : start);
                }
            }

            map.CoastLines = coast.ToArray();
            return new LabelSpanFinder(map).FindTilted(provinces, 0.1f, 40f, 1.1f);
        }

        private static void CountryNameTiltsOnlyWhenItPays(Action<string, bool> check)
        {
            // Sağa doğru 30 derece alçalan şerit, dik şerit ve basık dikdörtgen.
            MapData map = Shapes(Strip(-30), Strip(80), new float[] { 0, 0, 20, 0, 20, 4, 0, 4 });
            var finder = new LabelSpanFinder(map);
            LabelSpan down = finder.FindTilted(new[] { 0 }, 0.15f, 40f, 1.1f);
            check("eğik ad: şeridin yönüne uyar", Near(down.Angle, -30f) && down.Width > 19f && Math.Abs(down.X) < 0.5f && Math.Abs(down.Y) < 0.5f);
            check("eğik ad: sınır açıyı geçmez", Math.Abs(finder.FindTilted(new[] { 1 }, 0.15f, 40f, 1.1f).Angle) <= 40f);
            check("eğik ad: kazanç yoksa yatay kalır", finder.FindTilted(new[] { 2 }, 0.15f, 40f, 1.1f).Angle == 0f);
        }

        // Ortası 0,0 olan 20'ye 4'lük şerit.
        private static float[] Strip(double angle)
        {
            double cos = Math.Cos(angle * Math.PI / 180);
            double sin = Math.Sin(angle * Math.PI / 180);
            double[] corners = { -10, -2, 10, -2, 10, 2, -10, 2 };
            var ring = new float[corners.Length];
            for (int i = 0; i < corners.Length; i += 2)
            {
                ring[i] = (float)(corners[i] * cos - corners[i + 1] * sin);
                ring[i + 1] = (float)(corners[i] * sin + corners[i + 1] * cos);
            }

            return ring;
        }

        private static bool Near(float value, float expected)
        {
            return Math.Abs(value - expected) < 0.01f;
        }

        // Her il tek halkadır; köşeler x, y sırasıyla yazılır.
        private static MapData Shapes(params float[][] rings)
        {
            var x = new List<float>();
            var y = new List<float>();
            var ringStart = new List<int> { 0 };
            var provinceRingStart = new List<int> { 0 };
            var map = new MapData { ProvinceCount = rings.Length, MinX = new float[rings.Length], MaxX = new float[rings.Length], MinY = new float[rings.Length], MaxY = new float[rings.Length] };
            for (int province = 0; province < rings.Length; province++)
            {
                int first = x.Count;
                for (int i = 0; i < rings[province].Length; i += 2)
                {
                    x.Add(rings[province][i]);
                    y.Add(rings[province][i + 1]);
                }

                List<float> ownX = x.GetRange(first, x.Count - first);
                List<float> ownY = y.GetRange(first, y.Count - first);
                ownX.Sort();
                ownY.Sort();
                map.MinX[province] = ownX[0];
                map.MaxX[province] = ownX[ownX.Count - 1];
                map.MinY[province] = ownY[0];
                map.MaxY[province] = ownY[ownY.Count - 1];
                ringStart.Add(x.Count);
                provinceRingStart.Add(province + 1);
            }

            map.VertexX = x.ToArray();
            map.VertexY = y.ToArray();
            map.CoastLines = new int[0];
            map.RingStart = ringStart.ToArray();
            map.ProvinceRingStart = provinceRingStart.ToArray();
            return map;
        }

        private static void LandBeyondAnEdgeIsNotSea(Action<string, bool> check)
        {
            // Halkalar: 0 il, 1 yanındaki arka plan ülkesi, 2 uzaktaki il.
            float[] x = { 0, 2, 2, 0, 2.5f, 4.5f, 4.5f, 2.5f, -2.5f, -0.5f, -0.5f, -2.5f };
            float[] y = { 0, 0, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2 };
            int[] ringStart = { 0, 4, 8, 12 };
            var probe = new LandProbe(x, y, ringStart, new[] { false, true, false });
            const float distance = 1f;

            check("kıyı: yandaki arka plan karası sınırdır", probe.HasLandBeyond(1, 2, 0, distance));
            check("kıyı: dışarıda kara yoksa denizdir", !probe.HasLandBeyond(2, 3, 0, distance));
            check("kıyı: seçilebilir ilin karşı kıyısı denizdir", !probe.HasLandBeyond(3, 0, 0, distance));
            check("kıyı: arka plan kenarı da ilin yanında sınırdır", probe.HasLandBeyond(7, 4, 1, distance));
        }

        private static void SimplifiedNeighborsKeepTheirSharedBorder(Action<string, bool> check)
        {
            // İki dikdörtgen, ortak kenarı hafif dalgalı. Dış kenardaki ara köşeler de gereksiz.
            double[][] border = { new[] { 2.0, 0.0 }, new[] { 2.001, 1.0 }, new[] { 2.0, 2.0 }, new[] { 2.5, 3.0 }, new[] { 2.0, 4.0 } };
            double[][] left =
            {
                new[] { 0.0, 0.0 }, border[0], border[1], border[2], border[3], border[4], new[] { 0.0, 4.0 }, new[] { 0.0, 2.0 }
            };
            double[][] right =
            {
                border[0], new[] { 4.0, 0.0 }, new[] { 4.0, 4.0 }, border[4], border[3], border[2], border[1]
            };

            double[][][] result = RingSimplifier.Simplify(new[] { left, right }, 0.1, 1, null);
            var leftPoints = new HashSet<(double, double)>();
            foreach (double[] point in result[0])
            {
                leftPoints.Add((point[0], point[1]));
            }

            int sharedInRight = 0;
            foreach (double[] point in result[1])
            {
                sharedInRight += leftPoints.Contains((point[0], point[1])) ? 1 : 0;
            }

            check("sadeleşme: küçük sapma atılır", !leftPoints.Contains((2.001, 1.0)));
            check("sadeleşme: büyük sapma kalır", leftPoints.Contains((2.5, 3.0)));
            check("sadeleşme: gereksiz dış köşe atılır", !leftPoints.Contains((0.0, 2.0)));
            check("sadeleşme: iki komşu aynı köşeleri alır", sharedInRight == 4);

            var pinned = new HashSet<(double, double)> { (2.001, 1.0) };
            double[][][] kept = RingSimplifier.Simplify(new[] { left, right }, 0.1, 1, pinned);
            bool pinnedInBoth = Array.Exists(kept[0], point => point[0] == 2.001) && Array.Exists(kept[1], point => point[0] == 2.001);
            check("sadeleşme: başka ülkeyle ortak köşe yerinde kalır", pinnedInBoth);

            double[][] island = { new[] { 0.0, 0.0 }, new[] { 2.0, 0.001 }, new[] { 4.0, 0.0 }, new[] { 4.0, 4.0 }, new[] { 0.0, 4.0 } };
            double[][] alone = RingSimplifier.Simplify(new[] { island }, 0.1, 1, null)[0];
            check("sadeleşme: ada halka olarak kalır", alone.Length == 4 && Math.Abs(Area(alone) - 16) < 1e-9);
        }

        private static double[][] Square(double x, double y, double size)
        {
            return new[]
            {
                new[] { x, y },
                new[] { x + size, y },
                new[] { x + size, y + size },
                new[] { x, y + size }
            };
        }

        private static double[][] Reversed(double[][] ring)
        {
            var reversed = (double[][])ring.Clone();
            Array.Reverse(reversed);
            return reversed;
        }

        private static double Area(double[][] ring)
        {
            double sum = 0;
            for (int i = 0; i < ring.Length; i++)
            {
                double[] a = ring[i];
                double[] b = ring[(i + 1) % ring.Length];
                sum += a[0] * b[1] - b[0] * a[1];
            }

            return Math.Abs(sum) / 2;
        }

        private static void ConcavePolygonIsCoveredExactly(Action<string, bool> check)
        {
            // L biçimli çokgen: 3 birim alan, saat yönünde verilmiş.
            double[] x = { 0, 0, 2, 2, 1, 1 };
            double[] y = { 0, 2, 2, 1, 1, 0 };
            var triangles = new List<int>();

            bool clean = PolygonTriangulator.Triangulate(x, y, 0, x.Length, 0, triangles);

            double area = 0;
            for (int i = 0; i < triangles.Count; i += 3)
            {
                int a = triangles[i];
                int b = triangles[i + 1];
                int c = triangles[i + 2];
                area += Math.Abs((x[b] - x[a]) * (y[c] - y[a]) - (y[b] - y[a]) * (x[c] - x[a])) / 2;
            }

            check("üçgenleme: temiz kesilir", clean);
            check("üçgenleme: en fazla 4 üçgen", triangles.Count > 0 && triangles.Count <= 12);
            check("üçgenleme: alan korunur", Math.Abs(area - 3) < 1e-6);
        }

        private static void RegionFileFindsKnownPlaces(Action<string, bool> check)
        {
            MapData map = Load();

            check("harita: 81 Türkiye ili", CountProvinces(map, "TR") == 81);
            check("harita: Eskişehir bulunur", NameAt(map, 30.5f, 39.78f) == "Eskişehir");
            check("harita: Ankara bulunur", NameAt(map, 32.85f, 39.93f) == "Ankara");
            check("harita: Trabzon bulunur", NameAt(map, 39.72f, 40.95f) == "Trabzon");
            check("harita: Tahran bulunur", NameAt(map, 51.4f, 35.7f).Length > 0);
            check("harita: Karadeniz boş", MapHitTest.FindProvince(map, 35f * LonScale, 43f * LatScale) == MapHitTest.NotFound);
            check("harita: arka plan seçilmez", MapHitTest.FindProvince(map, 10f * LonScale, 50f * LatScale) == MapHitTest.NotFound);
            CapitalsBelongToTheirCountries(check, map);
            LabelsStayInside(check, map);
            StartingWarsNameRealCountries(check, map);
            NewCountriesArePlacedRight(check, map);
            CountryBordersComeFromTheMap(check, map);
            CityNeighborsComeFromTheMap(check, map);
            UnitsFindRealRoads(check, map);
            CountriesHaveDifferentColors(check, map);
            check("harita: kıyı kenarları var", map.CoastLines.Length > 0 && map.CoastLines.Length % 2 == 0);
            check("harita: kıyı il sınırlarından az", map.CoastLines.Length < (map.ProvinceBorderLines.Length + map.CountryBorderLines.Length) * 4);
            SlicesJoinTheirNeighbors(check, map);
            EveryCityTouchesANeighborOrTheSea(check, map);
            OnlyRealCoastsCount(check, map);
        }

        private static void NewCountriesArePlacedRight(Action<string, bool> check, MapData map)
        {
            check("harita: Moskova bulunur", CountryAt(map, 37.62f, 55.75f) == "RU" && NameAt(map, 37.62f, 55.75f) == "Moskova");
            check("harita: Kahire bulunur", CountryAt(map, 31.3f, 30.05f) == "EG");
            check("harita: Riyad bulunur", NameAt(map, 46.7f, 24.7f) == "Riyad");
            check("harita: Amman bulunur", NameAt(map, 35.93f, 31.95f) == "Amman");
            check("harita: Tel Aviv bulunur", NameAt(map, 34.8f, 32.08f) == "Tel Aviv");
            check("harita: Gazze Filistin'de", CountryAt(map, 34.45f, 31.5f) == "PS");
            check("harita: Ramallah Filistin'de", CountryAt(map, 35.2f, 31.9f) == "PS");
            check("harita: Lefkoşa'nın güneyi Kıbrıs'ta", CountryAt(map, 33.365f, 35.16f) == "CY");
            check("harita: Lefkoşa'nın kuzeyi KKTC'de", CountryAt(map, 33.365f, 35.195f) == "KKTC");
            check("harita: KKTC'nin beş şehri yerinde", NameAt(map, 33.365f, 35.195f) == "Kuzey Lefkoşa" && NameAt(map, 33.93f, 35.13f) == "Gazimağusa"
                && NameAt(map, 33.32f, 35.33f) == "Girne" && NameAt(map, 32.99f, 35.2f) == "Güzelyurt" && NameAt(map, 32.85f, 35.11f) == "Güzelyurt" && NameAt(map, 34.38f, 35.59f) == "İskele");
            check("harita: Akrotiri Limasol'da", NameAt(map, 32.97f, 34.6f) == "Limasol");
            check("harita: Dhekelia Larnaka'da", NameAt(map, 33.75f, 35.0f) == "Larnaka");
            check("harita: Adıge Krasnodar'da", NameAt(map, 40.1f, 44.6f) == "Krasnodar");
            check("harita: Luksor Kina'da", NameAt(map, 32.65f, 25.7f) == "Kina");
            check("harita: Kırım Rusya'da", NameAt(map, 34.1f, 44.95f) == "Kırım");
            check("harita: Beyrut bulunur", NameAt(map, 35.5f, 33.89f) == "Beyrut");
            check("harita: Trablus Kuzey Lübnan'da", NameAt(map, 35.84f, 34.43f) == "Kuzey Lübnan");
            check("harita: Baalbek Bekaa'da", NameAt(map, 36.2f, 34.0f) == "Bekaa");
            check("harita: Golan İsrail'de", CountryAt(map, 35.69f, 32.99f) == "IL");
            check("harita: Doğu Kudüs İsrail'de", NameAt(map, 35.234f, 31.776f) == "Kudüs");

            // Çukotka 180. boylamı geçer: doğu ucu haritanın sağında kalmalı, solda iz bırakmamalı.
            check("harita: Çukotka'nın doğu ucu bulunur", NameAt(map, 187f, 66f) == "Çukotka");
            check("harita: Çukotka'nın batısı bulunur", NameAt(map, 175f, 66f) == "Çukotka");
            check("harita: kesik sağa taşındı", MapHitTest.FindProvince(map, -173f * LonScale, 66f * LatScale) == MapHitTest.NotFound);
            check("harita: Çukotka'da kesik kalmadı", MinX(map) > 0);
            check("harita: Rus ili kayıp değil", CountProvinces(map, "RU") == RussianRegions);

            var names = new HashSet<string>();
            int cities = CityCount(map);
            for (int city = 0; city < cities; city++)
            {
                names.Add(map.ProvinceNames[city]);
            }

            check("harita: il adları tekrar etmez", names.Count == cities);
        }

        private static float MinX(MapData map)
        {
            float min = float.MaxValue;
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                if (map.ProvinceCountry[province] != MapData.NoCountry)
                {
                    min = Math.Min(min, map.MinX[province]);
                }
            }

            return min;
        }

        private static string CountryAt(MapData map, float lon, float lat)
        {
            int province = MapHitTest.FindProvince(map, lon * LonScale, lat * LatScale);
            return province == MapHitTest.NotFound ? "" : map.Countries[map.ProvinceCountry[province]];
        }

        private static void StartingWarsNameRealCountries(Action<string, bool> check, MapData map)
        {
            UiData ui = LoadUi();
            bool valid = true;
            bool israelPalestine = false;
            bool israelSyria = false;
            bool israelLebanon = false;
            foreach (CountryPairData war in ui.StartingWars)
            {
                valid &= war.A != war.B && Array.IndexOf(map.Countries, war.A) >= 0 && Array.IndexOf(map.Countries, war.B) >= 0;
                israelPalestine |= war.A == "IL" && war.B == "PS";
                israelSyria |= war.A == "IL" && war.B == "SY";
                israelLebanon |= war.A == "IL" && war.B == "LB";
            }

            check("savaş: çiftler haritadaki ülkeler", valid);
            check("savaş: İsrail ile Filistin savaşta başlar", israelPalestine);
            check("savaş: İsrail ile Suriye savaşta başlar", israelSyria);
            check("savaş: İsrail ile Lübnan savaşta başlar", israelLebanon);
        }

        private static UiData LoadUi()
        {
            string directory = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(directory, UiFile)))
            {
                directory = Path.GetDirectoryName(directory);
            }

            string json = File.ReadAllText(Path.Combine(directory, UiFile));
            return System.Text.Json.JsonSerializer.Deserialize<UiData>(json, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
        }

        private static void SlicesJoinTheirNeighbors(Action<string, bool> check, MapData map)
        {
            check("harita: Azerbaycan 14 ekonomik bölge", CountProvinces(map, "AZ") == AzerbaijanRegions);

            foreach (string gone in new[] { "UNDOF", "Rif Şam", "Kuneytire", "Mingeçevir", "Hankendi", "Naftalan", "Şəki", "Hocalı", "Goranboy", "Lankaran", "Abşeron" })
            {
                check("harita: " + gone + " ayrı il değil", Array.IndexOf(map.ProvinceNames, gone) < 0);
            }

            check("harita: Şam kendi yerinde", NameAt(map, 36.29f, 33.51f) == "Şam");
            check("harita: Şam kırsalı Şam'da", NameAt(map, 37.2f, 33.5f) == "Şam");
            check("harita: Kuneytire bölgesi Dera'da", NameAt(map, 35.91f, 33.05f) == "Dera");
            check("harita: tampon bölge Dera'da", NameAt(map, 35.86f, 33.15f) == "Dera");
            check("harita: Hankendi Berde'de", NameAt(map, 46.77f, 39.83f) == "Berde");
            check("harita: Naftalan Gence'de", NameAt(map, 46.83f, 40.51f) == "Gence");
            check("harita: Mingeçevir Yevlah'ta", NameAt(map, 46.98f, 40.75f) == "Yevlah");
            check("harita: Astara Lenkeran'da", NameAt(map, 48.70f, 38.49f) == "Lenkeran");
            check("harita: Şerur Nahçıvan'da", NameAt(map, 45.02f, 39.59f) == "Nahçıvan");
            check("harita: Bakü'nün içindeki parça Bakü'dür", NameAt(map, 49.648f, 40.395f) == "Bakü");
            check("harita: Sumgayıt tek parça", RingCount(map, "Sumgayıt") == 1);
            check("harita: Şeki tek il", Array.FindAll(map.ProvinceNames, name => name == "Şeki").Length == 1);
        }

        // Komşusuyla kenar paylaşmayan ve denize de değmeyen il, başka bir ilin içinde kalmış demektir.
        private static void EveryCityTouchesANeighborOrTheSea(Action<string, bool> check, MapData map)
        {
            var edgeOwners = new Dictionary<(float, float, float, float), int>();
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                if (map.ProvinceCountry[province] == MapData.NoCountry)
                {
                    continue;
                }

                for (int ring = map.ProvinceRingStart[province]; ring < map.ProvinceRingStart[province + 1]; ring++)
                {
                    int start = map.RingStart[ring];
                    int end = map.RingStart[ring + 1];
                    for (int i = start, j = end - 1; i < end; j = i, i++)
                    {
                        (float, float, float, float) key = EdgeKey(map, i, j);
                        edgeOwners.TryGetValue(key, out int owners);
                        edgeOwners[key] = owners + 1;
                    }
                }
            }

            var enclosed = new List<string>();
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                if (map.ProvinceCountry[province] == MapData.NoCountry || IsCoastal(map, province))
                {
                    continue;
                }

                bool touches = false;
                for (int ring = map.ProvinceRingStart[province]; ring < map.ProvinceRingStart[province + 1]; ring++)
                {
                    int start = map.RingStart[ring];
                    int end = map.RingStart[ring + 1];
                    for (int i = start, j = end - 1; i < end; j = i, i++)
                    {
                        touches |= edgeOwners[EdgeKey(map, i, j)] > 1;
                    }
                }

                if (!touches)
                {
                    enclosed.Add(map.ProvinceNames[province]);
                }
            }

            check("harita: başka ilin içinde kalan il yok (" + string.Join(",", enclosed) + ")", enclosed.Count == 0);
        }

        private static void OnlyRealCoastsCount(Action<string, bool> check, MapData map)
        {
            var expected = new Dictionary<string, string[]>
            {
                { "SY", new[] { "Lazkiye", "Tartus" } },
                { "IQ", new[] { "Basra" } },
                { "BG", new[] { "Burgaz", "Dobriç", "Varna" } },
                { "GE", new[] { "Abhazya", "Acara", "Guria", "Samegrelo-Zemo Svaneti" } },
                { "IR", new[] { "Buşehr", "Gülistan", "Mazenderan", "Huzistan", "Hürmüzgan", "Gilan", "Sistan ve Belucistan" } },
                { "AZ", new[] { "Bakü", "Sumgayıt", "Lenkeran", "Salyan", "Haçmaz" } },
                { "AM", new string[0] },
                { "JO", new[] { "Akabe" } },
                { "PS", new[] { "Gazze" } },
                { "LB", new[] { "Beyrut", "Cebel-i Lübnan", "Kuzey Lübnan", "Güney Lübnan" } }
            };

            foreach (KeyValuePair<string, string[]> pair in expected)
            {
                List<string> found = CoastalCities(map, pair.Key);
                bool same = found.Count == pair.Value.Length && Array.TrueForAll(pair.Value, found.Contains);
                check("kıyı: " + pair.Key + " (" + string.Join(",", found) + ")", same);
            }

            check("kıyı: Türkiye'nin 28 kıyı ili", CoastalCities(map, "TR").Count == 28);
            check("kıyı: Batı Makedonya karada", !CoastalCities(map, "GR").Contains("Batı Makedonya"));
        }

        private static int RingCount(MapData map, string name)
        {
            int province = Array.IndexOf(map.ProvinceNames, name);
            return map.ProvinceRingStart[province + 1] - map.ProvinceRingStart[province];
        }

        private static List<string> CoastalCities(MapData map, string countryKey)
        {
            int country = Array.IndexOf(map.Countries, countryKey);
            var names = new List<string>();
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                if (map.ProvinceCountry[province] == country && IsCoastal(map, province))
                {
                    names.Add(map.ProvinceNames[province]);
                }
            }

            return names;
        }

        private static bool IsCoastal(MapData map, int province)
        {
            for (int i = 0; i < map.CoastLines.Length; i += 2)
            {
                if (map.CoastLines[i] >= map.VertexStart[province] && map.CoastLines[i] < map.VertexStart[province + 1])
                {
                    return true;
                }
            }

            return false;
        }

        private static (float, float, float, float) EdgeKey(MapData map, int a, int b)
        {
            float ax = map.VertexX[a];
            float ay = map.VertexY[a];
            float bx = map.VertexX[b];
            float by = map.VertexY[b];
            bool swap = ax > bx || (ax == bx && ay > by);
            return swap ? (bx, by, ax, ay) : (ax, ay, bx, by);
        }

        private static void CountryBordersComeFromTheMap(Action<string, bool> check, MapData map)
        {
            bool[] neighbors = CountryNeighborsFromCities(map);
            var expected = new Dictionary<string, string[]>
            {
                { "TR", new[] { "GR", "BG", "GE", "AM", "AZ", "IR", "IQ", "SY" } },
                { "GR", new[] { "BG", "TR" } },
                { "BG", new[] { "GR", "TR" } },
                { "GE", new[] { "TR", "AM", "AZ", "RU" } },
                { "AM", new[] { "TR", "GE", "AZ", "IR" } },
                { "AZ", new[] { "TR", "GE", "AM", "IR", "RU" } },
                { "IR", new[] { "TR", "AM", "AZ", "IQ" } },
                { "IQ", new[] { "TR", "IR", "SY", "JO", "SA" } },
                { "SY", new[] { "TR", "IQ", "JO", "IL", "LB" } },
                { "RU", new[] { "GE", "AZ" } },
                { "CY", new[] { "KKTC" } },
                { "KKTC", new[] { "CY" } },
                { "EG", new[] { "IL", "PS" } },
                { "IL", new[] { "EG", "JO", "PS", "SY", "LB" } },
                { "LB", new[] { "IL", "SY" } },
                { "PS", new[] { "EG", "IL", "JO" } },
                { "JO", new[] { "IL", "PS", "SY", "IQ", "SA" } },
                { "SA", new[] { "JO", "IQ" } }
            };

            int count = map.Countries.Length;
            foreach (KeyValuePair<string, string[]> pair in expected)
            {
                int country = Array.IndexOf(map.Countries, pair.Key);
                var found = new List<string>();
                for (int other = 0; other < count; other++)
                {
                    if (neighbors[country * count + other])
                    {
                        found.Add(map.Countries[other]);
                    }
                }

                bool same = found.Count == pair.Value.Length && Array.TrueForAll(pair.Value, found.Contains);
                check("sınır: " + pair.Key + " komşuları (" + string.Join(",", found) + ")", same);
            }
        }

        // Oyun ülke sınırlarını şehir komşuluğundan çıkarır: komşu şehirlerin ülkeleri farklıysa sınır vardır.
        private static bool[] CountryNeighborsFromCities(MapData map)
        {
            int cityCount = CityCount(map);
            MapRoutes.CityNeighbors(map, cityCount, out int[] start, out int[] cities);

            int count = map.Countries.Length;
            var neighbors = new bool[count * count];
            for (int city = 0; city < cityCount; city++)
            {
                for (int i = start[city]; i < start[city + 1]; i++)
                {
                    int a = map.ProvinceCountry[city];
                    int b = map.ProvinceCountry[cities[i]];
                    neighbors[a * count + b] |= a != b;
                }
            }

            return neighbors;
        }

        private static int CityCount(MapData map)
        {
            int count = 0;
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                if (map.ProvinceCountry[province] != MapData.NoCountry)
                {
                    count++;
                }
            }

            return count;
        }

        private static void CityNeighborsComeFromTheMap(Action<string, bool> check, MapData map)
        {
            int cityCount = CityCount(map);
            MapRoutes.CityNeighbors(map, cityCount, out int[] start, out int[] cities);

            // Karayla bağı olmayan iller: Yunanistan'ın ada bölgeleri, Sahalin ve oyundaki hiçbir ülkeye değmeyen Kaliningrad.
            string[] islands = { "GRC-2883", "GRC-2988", "GRC-2990", "GRC-3013", "RUS-2616", "RUS-2324" };
            bool citiesComeFirst = true;
            bool everyCityHasNeighbor = true;
            bool symmetric = true;
            bool noSelf = true;
            for (int city = 0; city < cityCount; city++)
            {
                citiesComeFirst &= map.ProvinceCountry[city] != MapData.NoCountry;
                everyCityHasNeighbor &= start[city + 1] > start[city] || Array.IndexOf(islands, map.ProvinceIds[city]) >= 0;
                for (int i = start[city]; i < start[city + 1]; i++)
                {
                    noSelf &= cities[i] != city;
                    symmetric &= Array.IndexOf(cities, city, start[cities[i]], start[cities[i] + 1] - start[cities[i]]) >= 0;
                }
            }

            check("komşuluk: ülkesi olan iller dizinin başında", citiesComeFirst);
            check("komşuluk: ada bölgesi olmayan her şehrin komşusu var", everyCityHasNeighbor);
            check("komşuluk: iki yönlü", symmetric);
            check("komşuluk: şehir kendine komşu değil", noSelf);

            int ankara = Array.IndexOf(map.ProvinceIds, "TR-06");
            bool IsAnkaraNeighbor(string id)
            {
                return Array.IndexOf(cities, Array.IndexOf(map.ProvinceIds, id), start[ankara], start[ankara + 1] - start[ankara]) >= 0;
            }

            check("komşuluk: Ankara ile Kırıkkale komşu", IsAnkaraNeighbor("TR-71"));
            check("komşuluk: Ankara ile Konya komşu", IsAnkaraNeighbor("TR-42"));
            check("komşuluk: Ankara ile İstanbul komşu değil", !IsAnkaraNeighbor("TR-34"));
        }

        private static void UnitsFindRealRoads(Action<string, bool> check, MapData map)
        {
            int cityCount = CityCount(map);
            MapRoutes.CityNeighbors(map, cityCount, out int[] start, out int[] cities);
            var lat = new double[cityCount];
            var lon = new double[cityCount];
            var world = new WorldState(map.Countries.Length, cityCount, 0, 1);
            for (int city = 0; city < cityCount; city++)
            {
                lat[city] = map.CenterY[city] / LatScale;
                lon[city] = map.CenterX[city] / LonScale;
                world.CityOwner[city] = map.ProvinceCountry[city];
            }

            CityOwnership.RebuildCountryLists(world);
            CityOwnership.SetCityNeighbors(world, start, cities, CountryDistances.NeighborKm(start, cities, lat, lon));

            int turkey = Array.IndexOf(map.Countries, "TR");
            int[] Road(string from, string to)
            {
                return UnitRoutes.Find(world, turkey, Array.IndexOf(map.ProvinceIds, from), Array.IndexOf(map.ProvinceIds, to));
            }

            int[] konya = Road("TR-06", "TR-42");
            check("yol: Ankara'dan Konya'ya doğrudan gidilir", konya.Length == 2 && UnitRoutes.WalkKm(world, turkey, konya) > 150 && UnitRoutes.WalkKm(world, turkey, konya) < 300);
            int[] van = Road("TR-34", "TR-65");
            check("yol: İstanbul'dan Van'a gidilir", UnitRoutes.WalkKm(world, turkey, van) > 1150 && UnitRoutes.WalkKm(world, turkey, van) < 1600);
            int city81 = 0;
            for (int city = 0; city < cityCount; city++)
            {
                city81 += world.CityOwner[city] == turkey && UnitRoutes.Find(world, turkey, Array.IndexOf(map.ProvinceIds, "TR-06"), city) != null ? 1 : 0;
            }

            check("yol: Ankara'dan Türkiye'nin her iline gidilir", city81 == 81);
        }

        // Hiçbir iki ülkenin rengi birbirine yakın olmaz. Fark, gözün algısına yakın olan Lab renk uzayında ölçülür.
        private static void CountriesHaveDifferentColors(Action<string, bool> check, MapData map)
        {
            UiData ui = LoadUi();
            var colors = new double[map.Countries.Length][];
            double[] rebel = Lab(ui.RebelMapColor);
            for (int country = 0; country < colors.Length; country++)
            {
                string key = map.Countries[country];
                colors[country] = Lab(ui.Countries.Find(item => item.Key == key).MapColor);
                check("ülke rengi: " + key + " isyancı devletten ayrılır", ColorDistance(colors[country], rebel) >= MinColorDistance);
            }

            for (int a = 0; a < colors.Length; a++)
            {
                for (int b = a + 1; b < colors.Length; b++)
                {
                    check("ülke rengi: " + map.Countries[a] + " ile " + map.Countries[b] + " farklı", ColorDistance(colors[a], colors[b]) >= MinColorDistance);
                }
            }
        }

        private static double ColorDistance(double[] a, double[] b)
        {
            return Math.Sqrt(Math.Pow(a[0] - b[0], 2) + Math.Pow(a[1] - b[1], 2) + Math.Pow(a[2] - b[2], 2));
        }

        // sRGB rengi D65 beyazına göre CIE Lab'a çevirir.
        private static double[] Lab(string hex)
        {
            double r = Linear(hex, 1);
            double g = Linear(hex, 3);
            double b = Linear(hex, 5);
            double x = LabCurve((0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.9505);
            double y = LabCurve(0.2126 * r + 0.7152 * g + 0.0722 * b);
            double z = LabCurve((0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.089);
            return new[] { 116 * y - 16, 500 * (x - y), 200 * (y - z) };
        }

        private static double Linear(string hex, int index)
        {
            double value = Convert.ToInt32(hex.Substring(index, 2), 16) / 255.0;
            return value > 0.04045 ? Math.Pow((value + 0.055) / 1.055, 2.4) : value / 12.92;
        }

        private static double LabCurve(double value)
        {
            return value > 0.008856 ? Math.Cbrt(value) : 7.787 * value + 16.0 / 116.0;
        }

        // Haritadaki her ülkenin başkenti verilmiş olmalı ve o ülkenin bir ili olmalı.
        private static void CapitalsBelongToTheirCountries(Action<string, bool> check, MapData map)
        {
            UiData ui = LoadUi();

            foreach (string countryKey in map.Countries)
            {
                CountryViewData country = ui.Countries.Find(item => item.Key == countryKey);
                int province = country == null ? -1 : Array.IndexOf(map.ProvinceIds, country.Capital);
                bool valid = province >= 0 && map.ProvinceCountry[province] == Array.IndexOf(map.Countries, countryKey);
                check("başkent: " + countryKey + " kendi ilinde", valid);
            }
        }

        private static MapData Load()
        {
            string directory = AppContext.BaseDirectory;
            while (directory != null)
            {
                string candidate = Path.Combine(directory, RegionFile);
                if (File.Exists(candidate))
                {
                    using (FileStream stream = File.OpenRead(candidate))
                    {
                        return MapData.ReadFrom(stream);
                    }
                }

                directory = Path.GetDirectoryName(directory);
            }

            throw new FileNotFoundException(RegionFile);
        }

        private static int CountProvinces(MapData map, string country)
        {
            int index = Array.IndexOf(map.Countries, country);
            int count = 0;
            for (int province = 0; province < map.ProvinceCount; province++)
            {
                if (map.ProvinceCountry[province] == index)
                {
                    count++;
                }
            }

            return count;
        }

        private static string NameAt(MapData map, float lon, float lat)
        {
            int province = MapHitTest.FindProvince(map, lon * LonScale, lat * LatScale);
            return province == MapHitTest.NotFound ? "" : map.ProvinceNames[province];
        }
    }
}
