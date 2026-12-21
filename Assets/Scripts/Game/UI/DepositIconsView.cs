using System.Collections.Generic;
using GeoWar.Map;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Kaynak görünümü: oyuncunun şehirlerinde bilinen yataklar alt alta, simge ve yoğunluk olarak (ör. ×2). Şehir panelindeki listeyle aynı hesaptan gelir.
    // Yalnızca görünüm açılınca, gün bitince ve şehir el değiştirince yenilenir; kamera oynayınca kayar.
    public sealed class DepositIconsView
    {
        private const float IconStroke = 2f;

        // Uzakta şehirler sıklaşır, simgeler küçülür; bu yakınlıktan sonra tam boydadır.
        private const float FullSizeZoom = 1.3f;
        private const float MinScale = 0.65f;

        private sealed class CityRow
        {
            public VisualElement Anchor;
            public long Deposits;
            public bool IsShown;
        }

        private readonly GameSession _session;
        private readonly MapLabelsView _labels;
        private readonly VisualElement _layer;
        private readonly CityRow[] _rows;
        private readonly List<int> _buildings = new List<int>();
        private bool _isOn;

        public DepositIconsView(VisualElement parent, GameSession session, MapLabelsView labels)
        {
            _session = session;
            _labels = labels;
            _rows = new CityRow[session.Map.ProvinceCount];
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
            float size = Mathf.Clamp(zoom / FullSizeZoom, MinScale, 1f);
            var scale = new Scale(new Vector2(size, size));
            for (int city = 0; city < _rows.Length; city++)
            {
                CityRow row = _rows[city];
                if (row == null)
                {
                    continue;
                }

                Vector2 point = _session.CityPoint(city);
                float x = point.x * zoom + offsetX;
                float y = offsetY - point.y * zoom + _labels.OffsetBelow(city);
                bool visible = row.IsShown && x >= 0f && x <= MapLayout.ViewWidth && y >= 0f && y <= MapLayout.ViewHeight;
                row.Anchor.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (visible)
                {
                    row.Anchor.style.translate = new Translate(x, y);
                    row.Anchor.style.scale = scale;
                }
            }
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
            row.Anchor.Clear();
            CountryReport.CollectDeposits(_session.Definition, _session.World, city, _buildings);
            if (_buildings.Count == 0)
            {
                return row;
            }

            VisualElement box = UiBuilder.Box(row.Anchor, "gw-deposit-icons");
            box.pickingMode = PickingMode.Ignore;
            foreach (int building in _buildings)
            {
                VisualElement line = UiBuilder.Passive(box, "gw-deposit-line");
                VisualElement icon = _session.CreateDepositIcon(building, IconStroke);
                icon.AddToClassList("gw-deposit-icon");
                icon.pickingMode = PickingMode.Ignore;
                line.Add(icon);
                int density = FacilityCommands.DepositPermille(_session.World, city, building);
                UiBuilder.Text(line, "×" + NumberFormat.Milli(density), "gw-deposit-count", "gw-f-700");
            }

            return row;
        }
    }
}
