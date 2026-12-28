using System;
using System.Collections.Generic;
using GeoWar.Map;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace GeoWar.Game
{
    // Haritayı katmanlar halinde çizer: ızgara, deniz bölgeleri, kıyı parıltısı, dolgu, il sınırları, nehirler, göller, ağaçlar, barajlar, düşman çevresi, ülke sınırları, seçim.
    // Kaydırma ve yakınlaştırma sadece kamerayı oynatır; çizgi kalınlığını gölgelendirici sabit tutar.
    public sealed class MapView : MonoBehaviour
    {
        private const string FillShaderName = "GeoWarVertexColor";
        private const string LineShaderName = "GeoWarScreenLine";
        private const string ReliefTextureName = "Relief/terrain_relief";
        private const string ForestTextureName = "Relief/forest_density";
        private const string LineScaleProperty = "_GeoWarLineScale";
        private const string ProvinceLinesName = "ProvinceLines";

        private static readonly int ReliefTextureId = Shader.PropertyToID("_ReliefTex");
        private static readonly int ReliefStrengthId = Shader.PropertyToID("_ReliefStrength");
        private static readonly int GroundColorId = Shader.PropertyToID("_GroundColor");
        private static readonly int RebelColorId = Shader.PropertyToID("_RebelColor");
        private static readonly int CountryMixId = Shader.PropertyToID("_CountryMix");
        private static readonly int BorderTextureId = Shader.PropertyToID("_BorderTex");
        private static readonly int BandWidthId = Shader.PropertyToID("_BandWidth");
        private static readonly int BandStrengthId = Shader.PropertyToID("_BandStrength");
        private static readonly int ForestTextureId = Shader.PropertyToID("_ForestTex");
        private static readonly int ForestColorId = Shader.PropertyToID("_ForestColor");
        private static readonly int ForestStrengthId = Shader.PropertyToID("_ForestStrength");

        // Sınıra uzaklık görselinin boyutu; bant yumuşak olduğu için kaba görsel yeter.
        private const int BorderTextureWidth = 2048;
        private const int BorderTextureHeight = 1024;

        private const int GridOrder = 0;
        private const int SeaZoneOrder = 1;
        private const int SeaZoneLineOrder = 2;
        private const int CoastOrder = 3;
        private const int FillOrder = 4;
        private const int ProvinceLineOrder = 5;
        private const int RiverOrder = 6;
        private const int LakeOrder = 7;
        private const int LakeShoreOrder = 8;
        private const int TreeOrder = 9;
        private const int DamOrder = 10;
        private const int WarBorderOrder = 11;
        private const int CountryLineOrder = 12;
        private const int SelectionOrder = 13;

        private const int NoGroup = -1;

        private const int GridStepDegrees = 5;
        private const int GridMinLon = 0;
        private const int GridMaxLon = 195;
        private const int GridMinLat = 5;
        private const int GridMaxLat = 85;

        private MapData _map;
        private CountryRelation[] _relations;
        private CountryColors _countryColors;
        private int[] _provinceOwner;
        private int[] _provinceUnrest;
        private int[] _paintedUnrest;
        private Mesh _fillMesh;
        private Mesh _selectionMesh;
        private MeshFilter _provinceLines;
        private Mesh _rebelBorderMesh;
        private Mesh _warBorderMesh;
        // Sıralama görünümünde ülkelerin rengi, ülke sırasıyla; siyasi haritada null.
        private Color32[] _viewColors;
        private Color32[] _baseColors;
        private Color32[] _colors;
        private Material _fillMaterial;
        private Material _lineMaterial;
        private LineMeshBuilder _selectionLines;
        private int _selectedProvince = MapHitTest.NotFound;
        private int _selectedCountry = WorldState.NoCountry;

        // Teslimiyette masadaki ve oyuncunun seçtiği iller; seçim ekranı kapalıyken null. Sondaki ülkesiz iller dizilerde yoktur.
        private bool[] _offered;
        private bool[] _chosen;
        private int _offeredBy;

        private WaterLayers _water;
        private TreeLayer _trees;
        private DamLayer _dams;
        private SeaZoneLayer _seaZones;
        private BorderDistance _borderDistance;
        private byte[] _borderPixels;
        private Texture2D _borderTexture;
        private float _zoom = MapLayout.StartZoom;
        private bool _isTerrainShown = true;

        public int VertexCount { get; private set; }
        public int TriangleCount { get; private set; }

        public void Build(MapData map, CountryRelation[] relations, CountryColors countryColors)
        {
            Build(map, relations, countryColors, GameSession.StartingOwners(map), new int[map.ProvinceCount]);
        }

        public void Build(MapData map, CountryRelation[] relations, CountryColors countryColors, int[] provinceOwner, int[] provinceUnrest)
        {
            _map = map;
            _relations = relations;
            _countryColors = countryColors;
            _provinceOwner = provinceOwner;
            _provinceUnrest = provinceUnrest;
            _paintedUnrest = (int[])provinceUnrest.Clone();
            ApplyLineScale();

            _fillMaterial = new Material(Resources.Load<Shader>(FillShaderName));
            _lineMaterial = new Material(Resources.Load<Shader>(LineShaderName));

            SetUpRelief();
            BuildFill(_fillMaterial);
            AddLineLayer("Grid", BuildGrid(), GridOrder);
            AddLineLayer("CoastGlow", BuildLines(map.CoastLines, MapPalette.CoastGlow, MapPalette.CoastGlowWidth), CoastOrder);
            _provinceLines = AddLineLayer(ProvinceLinesName, BuildProvinceLines(), ProvinceLineOrder);
            AddLineLayer("CountryLines", BuildLines(map.CountryBorderLines, MapPalette.CountryLine, MapPalette.CountryLineWidth), CountryLineOrder);

            _water = new WaterLayers(transform, RiverOrder, LakeOrder, LakeShoreOrder);
            _trees = new TreeLayer(transform, TreeOrder);
            _dams = new DamLayer(transform, DamOrder);
            _seaZones = new SeaZoneLayer(transform, _countryColors, SeaZoneOrder, SeaZoneLineOrder);
            _seaZones.Refresh(_provinceOwner);
            VertexCount += _water.VertexCount + _trees.VertexCount;
            TriangleCount += _water.TriangleCount + _trees.TriangleCount;
            ApplyTerrain();

            _rebelBorderMesh = new Mesh { name = "RebelBorders", indexFormat = IndexFormat.UInt32 };
            AddRenderer("RebelBorders", _rebelBorderMesh, _lineMaterial, CountryLineOrder);

            _warBorderMesh = new Mesh { name = "WarBorders", indexFormat = IndexFormat.UInt32 };
            AddRenderer("WarBorders", _warBorderMesh, _lineMaterial, WarBorderOrder);
            RefreshWarBorders();

            _selectionLines = new LineMeshBuilder();
            _selectionMesh = new Mesh { name = "Selection", indexFormat = IndexFormat.UInt32 };
            _selectionMesh.MarkDynamic();
            AddRenderer("Selection", _selectionMesh, _lineMaterial, SelectionOrder);
        }

        // Gölge ve orman görselleri aynı alanı kaplar ve oraya bir kez yerleştirilir; köşenin harita konumu görseldeki yerini verir.
        private void SetUpRelief()
        {
            Rect bounds = MapLayout.ReliefBounds;
            var scale = new Vector2(1f / bounds.width, 1f / bounds.height);
            _fillMaterial.SetTexture(ReliefTextureId, Resources.Load<Texture2D>(ReliefTextureName));
            _fillMaterial.SetTextureScale(ReliefTextureId, scale);
            _fillMaterial.SetTextureOffset(ReliefTextureId, new Vector2(-bounds.xMin * scale.x, -bounds.yMin * scale.y));
            _fillMaterial.SetTexture(ForestTextureId, Resources.Load<Texture2D>(ForestTextureName));
            _fillMaterial.SetColor(ForestColorId, MapPalette.Forest);
            _fillMaterial.SetColor(GroundColorId, MapPalette.Ground);
            _fillMaterial.SetColor(RebelColorId, _countryColors.Rebel);
            _fillMaterial.SetFloat(BandStrengthId, MapPalette.BandStrength);

            _borderDistance = new BorderDistance(_map, bounds.xMin, bounds.yMin, bounds.xMax, bounds.yMax, BorderTextureWidth, BorderTextureHeight);
            _borderPixels = new byte[BorderTextureWidth * BorderTextureHeight];
            _borderTexture = new Texture2D(BorderTextureWidth, BorderTextureHeight, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp };
            _fillMaterial.SetTexture(BorderTextureId, _borderTexture);
            RefreshBands();
        }

        // Ülke renkli bant sınırı izler; şehir el değiştirince yeniden hesaplanır.
        private void RefreshBands()
        {
            _borderDistance.Compute(_provinceOwner, MapPalette.MaxBandDistance, _borderPixels);
            _borderTexture.LoadRawTextureData(_borderPixels);
            _borderTexture.Apply(false);
        }

        // Yakınlaştıkça arazi gölgesi hafifler, küçük göller, nehir kolları, ağaçlar ve barajlar belirir.
        public void SetZoom(float zoom)
        {
            _zoom = zoom;
            ApplyTerrain();
        }

        // Rengin veya simgenin bilgi verdiği görünümlerde gölge, orman, ağaçlar, barajlar ve deniz bölgeleri kapanır, su soluklaşır.
        public void ShowTerrain(bool isShown)
        {
            _isTerrainShown = isShown;
            ApplyTerrain();
        }

        private void ApplyTerrain()
        {
            _fillMaterial.SetFloat(CountryMixId, _isTerrainShown ? MapPalette.CountryMix(_zoom) : 1f);
            _fillMaterial.SetFloat(BandWidthId, MapPalette.BandWidth(_zoom) / MapPalette.MaxBandDistance);
            _fillMaterial.SetFloat(ReliefStrengthId, _isTerrainShown ? MapPalette.ReliefStrength(_zoom) : 0f);
            _fillMaterial.SetFloat(ForestStrengthId, _isTerrainShown ? MapPalette.ForestStrength : 0f);
            _water.SetView(_zoom, _isTerrainShown);
            _trees.SetView(_zoom, _isTerrainShown);
            _dams.SetView(_zoom, _isTerrainShown);
            _seaZones.SetView(_zoom, _isTerrainShown);
        }

        // Baraj kurulunca veya yıkılınca çağrılır.
        public void ShowDams(Vector2[] points, bool[] isBuilt)
        {
            _dams.Show(points, isBuilt);
        }

        // Kodla kurulan mesh ve malzemeler nesneyle birlikte silinmez; yeni oyuna geçerken eskileri bellekte kalmasın diye tek tek silinir.
        public void Remove()
        {
            _water.Remove();
            _trees.Remove();
            _dams.Remove();
            _seaZones.Remove();
            foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>())
            {
                Destroy(filter.sharedMesh);
            }

            Destroy(_borderTexture);
            Destroy(_fillMaterial);
            Destroy(_lineMaterial);
            Destroy(gameObject);
        }

        // Çizgi kalınlığı ekran ölçeğine bağlıdır; pencere boyutu değişince yeniden ayarlanır.
        public void ApplyLineScale()
        {
            Shader.SetGlobalFloat(LineScaleProperty, MapLayout.UiScale);
        }

        // Seçilen il altın rengine boyanır ve çerçevelenir; sadece dokunuşta çalışır, her karede değil.
        public void Select(int province)
        {
            if (_selectedProvince != MapHitTest.NotFound)
            {
                int start = _map.VertexStart[_selectedProvince];
                int count = _map.VertexStart[_selectedProvince + 1] - start;
                System.Array.Copy(_baseColors, start, _colors, start, count);
            }

            _selectedProvince = province;
            _selectedCountry = WorldState.NoCountry;
            _selectionLines.Clear();

            if (province != MapHitTest.NotFound)
            {
                PaintSelected(province);
                AddSelectionOutline(province);
            }

            _fillMesh.colors32 = _colors;
            _selectionLines.WriteTo(_selectionMesh);
        }

        // Uzak görünümde seçilen ülke yalnızca çerçevelenir; rengi değişmez.
        public void SelectCountry(int country)
        {
            Select(MapHitTest.NotFound);
            _selectedCountry = country;
            DrawSelectedCountry();
        }

        private void DrawSelectedCountry()
        {
            BuildOutline(OwnerGroup(owner => owner == _selectedCountry), null, MapPalette.SelectedLine, MapPalette.SelectedLineWidth).WriteTo(_selectionMesh);
        }

        // Teslimiyet ekranı: seçilen iller oyuncunun, seçilmeyenler teslim olan ülkenin rengiyle boyanır; seçilenlerin çevresi çizilir.
        public void ShowOffer(int country, bool[] offered, bool[] chosen)
        {
            bool isOpening = _offered == null;
            _offeredBy = country;
            _offered = offered;
            _chosen = chosen;
            Select(MapHitTest.NotFound);
            DrawOffer();
            if (isOpening)
            {
                RefreshWarBorders();
            }
        }

        public void HideOffer()
        {
            if (_offered == null)
            {
                return;
            }

            _offered = null;
            _chosen = null;
            System.Array.Copy(_baseColors, _colors, _colors.Length);
            Select(MapHitTest.NotFound);
            RefreshWarBorders();
        }

        private void DrawOffer()
        {
            int player = System.Array.IndexOf(_relations, CountryRelation.Own);
            for (int province = 0; province < _offered.Length; province++)
            {
                if (_offered[province])
                {
                    int country = _chosen[province] ? player : _offeredBy;
                    Paint(_colors, province, MapPalette.Fill(_countryColors.Of(country), _map.ProvinceTone[province]));
                }
            }

            _fillMesh.colors32 = _colors;
            BuildOutline(province => province < _chosen.Length && _chosen[province] ? 0 : NoGroup, null, MapPalette.SelectedLine, MapPalette.SelectedLineWidth).WriteTo(_selectionMesh);
        }

        // Şehir el değiştirince renkler, il çizgileri ve isyancı devletin sınırı yeniden çizilir. Yalnızca o anda çalışır.
        public void RefreshOwners()
        {
            BuildRebelBorders().WriteTo(_rebelBorderMesh);
            RefreshWarBorders();
            RefreshBands();
            _seaZones.Refresh(_provinceOwner);
            Repaint();
        }

        // Ülkeleri verilen renklerle boyar; null siyasi haritaya döner. Dizinin içi değişince yeniden çağrılır.
        public void ShowCountryColors(Color32[] colors)
        {
            _viewColors = colors;
            Repaint();
        }

        private void Repaint()
        {
            _baseColors = BuildProvinceColors(_baseColors.Length);
            System.Array.Copy(_baseColors, _colors, _colors.Length);
            System.Array.Copy(_provinceUnrest, _paintedUnrest, _paintedUnrest.Length);
            if (_selectedProvince != MapHitTest.NotFound)
            {
                PaintSelected(_selectedProvince);
            }

            _fillMesh.colors32 = _colors;
            if (_selectedCountry != WorldState.NoCountry)
            {
                DrawSelectedCountry();
            }

            if (_offered != null)
            {
                DrawOffer();
            }

            // Çizgi mesh'inin ana bellekteki kopyası bırakıldığı için üstüne yazılamaz; yenisi kurulur.
            Mesh oldLines = _provinceLines.sharedMesh;
            _provinceLines.sharedMesh = BuildProvinceLines().Build(ProvinceLinesName);
            Destroy(oldLines);
        }

        // Oyuncunun savaştığı her ülkenin çevresi, kıyısı dahil soluk kiremit bir bantla çizilir. Savaş başlayınca ve şehir el değiştirince çağrılır.
        // Teslimiyette masadaki illerin hepsi tek parça sayılır; alınmış şehirlerin arasında bant kalmaz.
        public void RefreshWarBorders()
        {
            Func<int, int> enemies = OwnerGroup(owner => _relations[owner] == CountryRelation.War);
            BuildOutline(province => _offered != null && province < _offered.Length && _offered[province] ? _offeredBy : enemies(province), null, MapPalette.WarBorder, MapPalette.WarBorderWidth).WriteTo(_warBorderMesh);
        }

        // Gün bitince ve isyana cevap verilince çağrılır: huzursuzluk kademesi değişen şehirler boyanır. Değişen yoksa renkler gönderilmez.
        public void RefreshUnrest()
        {
            bool isChanged = false;
            for (int province = 0; province < _paintedUnrest.Length; province++)
            {
                if (_paintedUnrest[province] == _provinceUnrest[province])
                {
                    continue;
                }

                _paintedUnrest[province] = _provinceUnrest[province];
                PaintBase(province, ProvinceColor(province));
                isChanged = true;
            }

            if (isChanged)
            {
                _fillMesh.colors32 = _colors;
            }
        }

        private void PaintBase(int province, Color32 color)
        {
            Paint(_baseColors, province, color);
            int start = _map.VertexStart[province];
            int count = _map.VertexStart[province + 1] - start;
            if (province != _selectedProvince)
            {
                System.Array.Copy(_baseColors, start, _colors, start, count);
            }
        }

        private void PaintSelected(int province)
        {
            Paint(_colors, province, MapPalette.Selected);
        }

        private void Paint(Color32[] colors, int province, Color32 color)
        {
            int end = _map.VertexStart[province + 1];
            for (int vertex = _map.VertexStart[province]; vertex < end; vertex++)
            {
                colors[vertex] = color;
            }
        }

        // İsyancı devletin kıyısı sınır sayılmaz.
        private LineMeshBuilder BuildRebelBorders()
        {
            var coast = new HashSet<(float, float, float, float)>();
            for (int i = 0; i < _map.CoastLines.Length; i += 2)
            {
                coast.Add(EdgeKey(_map.CoastLines[i], _map.CoastLines[i + 1]));
            }

            return BuildOutline(OwnerGroup(owner => owner >= _map.Countries.Length), coast, MapPalette.CountryLine, MapPalette.CountryLineWidth);
        }

        // Her devletin illeri ayrı bir gruptur; seçilmeyen devletin illeri grupsuzdur.
        private Func<int, int> OwnerGroup(Predicate<int> includes)
        {
            return province =>
            {
                int owner = _provinceOwner[province];
                return owner != MapData.NoCountry && includes(owner) ? owner : NoGroup;
            };
        }

        // İl gruplarının dış çizgisi. Aynı grubun iki iline ait kenar iç kenardır; skipped verilirse oradaki kenarlar da çizilmez.
        private LineMeshBuilder BuildOutline(Func<int, int> groupOf, HashSet<(float, float, float, float)> skipped, Color32 color, float width)
        {
            var edges = new Dictionary<((float, float, float, float) Edge, int Group), int>();
            for (int province = 0; province < _map.ProvinceCount; province++)
            {
                int group = groupOf(province);
                if (group == NoGroup)
                {
                    continue;
                }

                int ringEnd = _map.ProvinceRingStart[province + 1];
                for (int ring = _map.ProvinceRingStart[province]; ring < ringEnd; ring++)
                {
                    int start = _map.RingStart[ring];
                    int end = _map.RingStart[ring + 1];
                    for (int i = start, j = end - 1; i < end; j = i, i++)
                    {
                        var key = (EdgeKey(i, j), group);
                        edges.TryGetValue(key, out int count);
                        edges[key] = count + 1;
                    }
                }
            }

            var lines = new LineMeshBuilder();
            foreach (KeyValuePair<((float, float, float, float) Edge, int Group), int> edge in edges)
            {
                if (edge.Value == 1 && (skipped == null || !skipped.Contains(edge.Key.Edge)))
                {
                    (float ax, float ay, float bx, float by) = edge.Key.Edge;
                    lines.Add(ax, ay, bx, by, color, width);
                }
            }

            return lines;
        }

        private (float, float, float, float) EdgeKey(int a, int b)
        {
            float ax = _map.VertexX[a];
            float ay = _map.VertexY[a];
            float bx = _map.VertexX[b];
            float by = _map.VertexY[b];
            bool swap = ax > bx || (ax == bx && ay > by);
            return swap ? (bx, by, ax, ay) : (ax, ay, bx, by);
        }

        private void AddSelectionOutline(int province)
        {
            int ringEnd = _map.ProvinceRingStart[province + 1];
            for (int ring = _map.ProvinceRingStart[province]; ring < ringEnd; ring++)
            {
                int start = _map.RingStart[ring];
                int end = _map.RingStart[ring + 1];
                for (int i = start, j = end - 1; i < end; j = i, i++)
                {
                    _selectionLines.Add(
                        _map.VertexX[j],
                        _map.VertexY[j],
                        _map.VertexX[i],
                        _map.VertexY[i],
                        MapPalette.SelectedLine,
                        MapPalette.SelectedLineWidth);
                }
            }
        }

        private void BuildFill(Material material)
        {
            int vertexCount = _map.VertexX.Length;
            var vertices = new Vector3[vertexCount];
            for (int i = 0; i < vertexCount; i++)
            {
                vertices[i] = new Vector3(_map.VertexX[i], _map.VertexY[i], 0f);
            }

            _baseColors = BuildProvinceColors(vertexCount);
            _colors = (Color32[])_baseColors.Clone();

            _fillMesh = new Mesh { name = "MapFill", indexFormat = IndexFormat.UInt32 };
            // Seçimde sadece dolgunun renkleri değişir.
            _fillMesh.MarkDynamic();
            _fillMesh.vertices = vertices;
            _fillMesh.colors32 = _colors;
            _fillMesh.SetIndices(_map.Triangles, MeshTopology.Triangles, 0);
            AddRenderer("MapFill", _fillMesh, material, FillOrder);

            VertexCount += vertexCount;
            TriangleCount += _map.Triangles.Length / 3;
        }

        private Color32[] BuildProvinceColors(int vertexCount)
        {
            var colors = new Color32[vertexCount];
            for (int province = 0; province < _map.ProvinceCount; province++)
            {
                Color32 color = ProvinceColor(province);

                int end = _map.VertexStart[province + 1];
                for (int vertex = _map.VertexStart[province]; vertex < end; vertex++)
                {
                    colors[vertex] = color;
                }
            }

            return colors;
        }

        private Color32 ProvinceColor(int province)
        {
            int country = _provinceOwner[province];
            if (country == MapData.NoCountry)
            {
                return MapPalette.Land;
            }

            // Sıralama görünümünde renk yalnızca sırayı anlatır; huzursuzluk karartmaz.
            if (_viewColors != null)
            {
                return MapPalette.Fill(_viewColors[country], _map.ProvinceTone[province]);
            }

            Color32 fill = MapPalette.Fill(_countryColors.Of(country), _map.ProvinceTone[province]);
            // Kaybedilmiş şehrin siyahı her zoomda dolu kalır.
            if (_countryColors.IsRebel(country))
            {
                return fill;
            }

            return _relations[country] == CountryRelation.Own
                ? MapPalette.Unrest(fill, _provinceUnrest[province], UnrestLevel.Max)
                : MapPalette.Unrest(fill, 0, UnrestLevel.Max);
        }

        private LineMeshBuilder BuildGrid()
        {
            var lines = new LineMeshBuilder();
            float minX = GridMinLon * MapLayout.LonScale;
            float maxX = GridMaxLon * MapLayout.LonScale;
            float minY = GridMinLat * MapLayout.LatScale;
            float maxY = GridMaxLat * MapLayout.LatScale;

            for (int lon = GridMinLon; lon <= GridMaxLon; lon += GridStepDegrees)
            {
                float x = lon * MapLayout.LonScale;
                lines.Add(x, minY, x, maxY, MapPalette.Grid, MapPalette.GridWidth);
            }

            for (int lat = GridMinLat; lat <= GridMaxLat; lat += GridStepDegrees)
            {
                float y = lat * MapLayout.LatScale;
                lines.Add(minX, y, maxX, y, MapPalette.Grid, MapPalette.GridWidth);
            }

            return lines;
        }

        private LineMeshBuilder BuildLines(int[] edges, Color32 color, float width)
        {
            var lines = new LineMeshBuilder();
            for (int i = 0; i < edges.Length; i += 2)
            {
                int a = edges[i];
                int b = edges[i + 1];
                lines.Add(_map.VertexX[a], _map.VertexY[a], _map.VertexX[b], _map.VertexY[b], color, width);
            }

            return lines;
        }

        // İl sınırı, ilin ülkesinin renginin koyusudur.
        private LineMeshBuilder BuildProvinceLines()
        {
            var vertexProvince = new int[_map.VertexX.Length];
            for (int province = 0; province < _map.ProvinceCount; province++)
            {
                int end = _map.VertexStart[province + 1];
                for (int vertex = _map.VertexStart[province]; vertex < end; vertex++)
                {
                    vertexProvince[vertex] = province;
                }
            }

            var lines = new LineMeshBuilder();
            int[] edges = _map.ProvinceBorderLines;
            for (int i = 0; i < edges.Length; i += 2)
            {
                int a = edges[i];
                int b = edges[i + 1];
                int country = _provinceOwner[vertexProvince[a]];
                Color32 color = ProvinceLineColor(country);
                lines.Add(
                    _map.VertexX[a],
                    _map.VertexY[a],
                    _map.VertexX[b],
                    _map.VertexY[b],
                    color,
                    MapPalette.ProvinceLineWidth);
            }

            return lines;
        }

        private Color32 ProvinceLineColor(int country)
        {
            if (_viewColors != null)
            {
                return MapPalette.ProvinceLine(_viewColors[country]);
            }

            return _countryColors.IsRebel(country) ? MapPalette.RebelProvinceLine : MapPalette.ProvinceLine(_countryColors.Of(country));
        }

        private MeshFilter AddLineLayer(string layerName, LineMeshBuilder lines, int order)
        {
            VertexCount += lines.VertexCount;
            TriangleCount += lines.TriangleCount;
            return AddRenderer(layerName, lines.Build(layerName), _lineMaterial, order);
        }

        private MeshFilter AddRenderer(string childName, Mesh mesh, Material material, int order)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            var meshFilter = child.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = mesh;
            var meshRenderer = child.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.sortingOrder = order;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            return meshFilter;
        }
    }
}
