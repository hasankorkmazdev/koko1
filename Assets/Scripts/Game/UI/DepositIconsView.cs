using System.Collections.Generic;
using GeoWar.Map;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Kaynak görünümü: oyuncunun şehirlerinde bilinen yataklar simge ve yoğunluk olarak (ör. ×2), ülke adları gibi şehrin kendi sınırları içinde durur. Şehir panelindeki listeyle aynı hesaptan gelir.
    // Yalnızca görünüm açılınca, gün bitince ve şehir el değiştirince yenilenir; kamera oynayınca kayar.
    public sealed class DepositIconsView
    {
        private const float IconStroke = 2f;

        // Uzakta şehirler sıklaşır, simgeler küçülür; bu yakınlıktan sonra tam boydadır.
        private const float FullSizeZoom = 1.3f;
        private const float FarScale = 0.65f;

        // Şehre sığmayan simgeler bu boya kadar adım adım küçülür.
        private const float MinScale = 0.45f;
        private const float ScaleStep = 0.1f;

        // Tam boydaki bir kaynağın ekrandaki boyu; GeoWar.uss içindeki .gw-deposit-line ve .gw-deposit-count ile aynıdır.
        private const float LineHeight = 17f;
        private const float IconWidth = 20f;
        private const float CountCharWidth = 6.5f;
        private const int HashFactor = 31;

        private sealed class CityRow
        {
            public VisualElement Anchor;
            public VisualElement Box;
            public CityShape Shape;
            public float TotalWidth;
            public float WidestLine;

            // Simgelerin ortası, harita biriminde; aşağıdaki yakınlık ve işaretler için bulunmuştur.
            public Vector2 Spot;
            public float PlacedZoom;
            public int MarksHash;
            public long Deposits;
            public bool IsShown;
        }

        private readonly GameSession _session;
        private readonly MapLabelsView _labels;
        private readonly VisualElement _layer;
        private readonly CityRow[] _rows;
        private readonly LabelSpanFinder _shapes;
        private readonly List<int> _buildings = new List<int>();
        private readonly List<Rect> _marks = new List<Rect>();
        private readonly List<MapBox> _taken = new List<MapBox>();
        private bool _isOn;

        public DepositIconsView(VisualElement parent, GameSession session, MapLabelsView labels)
        {
            _session = session;
            _labels = labels;
            _rows = new CityRow[session.Map.ProvinceCount];
            _shapes = new LabelSpanFinder(session.Map);
            _layer = UiBuilder.Box(parent, "gw-layer");
            _layer.pickingMode = PickingMode.Ignore;
            _layer.style.display = DisplayStyle.None;
        }

        public void SetOn(bool isOn, Vector2 center, float zoom)
        {
            _isOn = isOn;
            _layer.style.display = isOn ? DisplayStyle.Flex : DisplayStyle.None;
            Refresh(center, zoom);
        }

        // Aramayla bulunan veya el değiştiren şehirlerin simgelerini günceller; değişmeyen şehre dokunmaz.
        public void Refresh(Vector2 center, float zoom)
        {
            if (!_isOn)
            {
                return;
            }

            for (int city = 0; city < _rows.Length; city++)
            {
                bool isOwn = _session.IsOwnProvince(city);
                CityRow row = _rows[city];
                if (isOwn && (row == null || row.Deposits != _session.World.CityDeposits[city]))
                {
                    row = Build(city, row);
                }

                if (row != null)
                {
                    row.IsShown = isOwn && row.Anchor.childCount > 0;
                }
            }

            UpdatePositions(center, zoom);
        }

        public void UpdatePositions(Vector2 center, float zoom)
        {
            if (!_isOn)
            {
                return;
            }

            float offsetX = MapLayout.ViewWidth * 0.5f - center.x * zoom;
            float offsetY = MapLayout.ViewHeight * 0.5f + center.y * zoom;
            for (int city = 0; city < _rows.Length; city++)
            {
                CityRow row = _rows[city];
                if (row == null)
                {
                    continue;
                }

                bool visible = row.IsShown && IsOnScreen(city, zoom, offsetX, offsetY);
                row.Anchor.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (visible)
                {
                    Place(city, row, zoom);
                    row.Anchor.style.translate = new Translate(row.Spot.x * zoom + offsetX, offsetY - row.Spot.y * zoom);
                }
            }
        }

        private bool IsOnScreen(int city, float zoom, float offsetX, float offsetY)
        {
            MapData map = _session.Map;
            return map.MaxX[city] * zoom + offsetX >= 0f
                && map.MinX[city] * zoom + offsetX <= MapLayout.ViewWidth
                && offsetY - map.MinY[city] * zoom >= 0f
                && offsetY - map.MaxY[city] * zoom <= MapLayout.ViewHeight;
        }

        // Simgelere şehrin sınırları içinde yer bulur; yakınlık veya şehrin üstündeki işaretler değişmedikçe yer aynı kalır.
        private void Place(int city, CityRow row, float zoom)
        {
            _labels.CollectMarks(city, zoom, _marks);
            int marksHash = 0;
            foreach (Rect mark in _marks)
            {
                marksHash = marksHash * HashFactor + mark.GetHashCode();
            }

            if (row.PlacedZoom == zoom && row.MarksHash == marksHash)
            {
                return;
            }

            row.PlacedZoom = zoom;
            row.MarksHash = marksHash;
            Vector2 point = _session.CityPoint(city);
            float below = 0f;
            _taken.Clear();
            foreach (Rect mark in _marks)
            {
                below = Mathf.Max(below, mark.yMax);
                _taken.Add(new MapBox(point.x + mark.xMin / zoom, point.y - mark.yMax / zoom, point.x + mark.xMax / zoom, point.y - mark.yMin / zoom));
            }

            float fullSize = Mathf.Clamp(zoom / FullSizeZoom, FarScale, 1f);
            var wanted = new Vector2(point.x, point.y - (below > 0f ? below + LineHeight * fullSize / 2f : 0f) / zoom);

            // Önce işaretlerin yanında boş yer aranır; yoksa simge bir işaretin üstüne gelir ama şehirden çıkmaz.
            if (TryPlace(row, zoom, fullSize, wanted))
            {
                return;
            }

            _taken.Clear();
            if (!TryPlace(row, zoom, fullSize, wanted))
            {
                // Şehir en küçük simgeden de küçük.
                Show(row, point, MinScale, false);
            }
        }

        // Sığan en büyük boyu seçer; aynı boyda yan yana diziliş önce gelir.
        private bool TryPlace(CityRow row, float zoom, float fullSize, Vector2 wanted)
        {
            int count = row.Box.childCount;
            for (float scale = fullSize; ; scale = Mathf.Max(MinScale, scale - ScaleStep))
            {
                float size = scale / zoom;
                if (row.Shape.TryFit(row.TotalWidth * size, LineHeight * size, wanted.x, wanted.y, _taken, out float x, out float y))
                {
                    Show(row, new Vector2(x, y), scale, false);
                    return true;
                }

                if (count > 1 && row.Shape.TryFit(row.WidestLine * size, LineHeight * count * size, wanted.x, wanted.y, _taken, out x, out y))
                {
                    Show(row, new Vector2(x, y), scale, true);
                    return true;
                }

                if (scale <= MinScale)
                {
                    return false;
                }
            }
        }

        private static void Show(CityRow row, Vector2 spot, float scale, bool isStacked)
        {
            row.Spot = spot;
            row.Anchor.style.scale = new Scale(new Vector2(scale, scale));
            row.Box.EnableInClassList("gw-deposit-icons-stacked", isStacked);
        }

        private CityRow Build(int city, CityRow row)
        {
            if (row == null)
            {
                row = new CityRow { Anchor = UiBuilder.Box(_layer, "gw-anchor") };
                row.Anchor.pickingMode = PickingMode.Ignore;
                row.Anchor.usageHints = UsageHints.DynamicTransform;
                _rows[city] = row;
            }

            row.Deposits = _session.World.CityDeposits[city];
            row.PlacedZoom = 0f;
            row.TotalWidth = 0f;
            row.WidestLine = 0f;
            row.Anchor.Clear();
            CountryReport.CollectDeposits(_session.Definition, _session.World, city, _buildings);
            if (_buildings.Count == 0)
            {
                return row;
            }

            row.Shape = row.Shape ?? _shapes.Shape(city);
            VisualElement box = UiBuilder.Box(row.Anchor, "gw-deposit-icons");
            row.Box = box;
            box.pickingMode = PickingMode.Ignore;
            foreach (int building in _buildings)
            {
                VisualElement line = UiBuilder.Passive(box, "gw-deposit-line");
                VisualElement icon = _session.CreateDepositIcon(building, IconStroke);
                icon.AddToClassList("gw-deposit-icon");
                icon.pickingMode = PickingMode.Ignore;
                line.Add(icon);
                int density = FacilityCommands.DepositPermille(_session.World, city, building);
                string count = "×" + NumberFormat.Milli(density);
                UiBuilder.Text(line, count, "gw-deposit-count", "gw-f-700");
                float width = IconWidth + count.Length * CountCharWidth;
                row.TotalWidth += width;
                row.WidestLine = Mathf.Max(row.WidestLine, width);
            }

            return row;
        }
    }
}
