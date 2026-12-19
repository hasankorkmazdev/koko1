using System.Collections.Generic;
using GeoWar.Map;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Haritanın üstündeki yazılar: il ve ülke adları, deniz adları, başkent ve alarm işaretleri.
    // Sadece kamera oynayınca güncellenir. Küçük kalan illerin adı yazılmaz, yabancı iller yakında görünür.
    public sealed class MapLabelsView
    {
        private const float ForeignProvinceMinZoom = 1.6f;
        private const float OwnCountryMaxZoom = 1f;
        private const float CountryLabelMaxZoom = 1.6f;
        private const float ProvinceCharWidth = 5.1f;
        private const float ProvinceFit = 0.9f;
        private const float TokenOffsetY = 16f;
        private const float CountryIconStroke = 2.4f;

        // Birlik kutusu il adının altında durur; adı yazılmayan ilde merkeze geçer.
        private const float UnitOffsetY = 17f;

        // Dokunma alanı kutudan büyüktür, parmakla kolay tutulsun. Üstteki il adına taşmaz: ada dokununca şehir açılır.
        public const float UnitTouchHalfWidth = 24f;
        private const float UnitTouchAbove = 10f;
        private const float UnitTouchBelow = 22f;

        private sealed class CountryLabel
        {
            public VisualElement Anchor;
            public Vector2 World;
            public bool IsOwn;
        }

        private sealed class SeaLabel
        {
            public VisualElement Anchor;
            public Vector2 World;
        }

        private sealed class CapitalToken
        {
            public VisualElement Anchor;
            public int Country;
        }

        private sealed class UnitToken
        {
            public VisualElement Anchor;
            public VisualElement Box;
            public VisualElement Icon;
            public string IconKey;
            public Label Count;

            // Yürüyen birliklerde hedef şehir.
            public int City;

            // Şehirde duran birliklerin kutusunda null.
            public UnitMarch March;
            public Vector2 World;
        }

        private readonly MapData _map;
        private readonly GameSession _session;
        private readonly VisualElement _layer;
        private readonly VisualElement[] _provinces;
        private readonly Label[] _provinceTexts;
        private readonly bool[] _provinceVisible;
        private readonly int[] _labelOwners;
        private readonly VisualElement[] _alarmTokens;
        private readonly VisualElement[] _alarmBoxes;
        private readonly bool[] _rebelLabeled;
        private readonly List<CountryLabel> _countries = new List<CountryLabel>();
        private readonly List<SeaLabel> _seas = new List<SeaLabel>();
        private readonly List<CapitalToken> _capitals = new List<CapitalToken>();

        // İlk _unitTokenCount tanesi ekrandadır, kalanı yeniden kullanılmak üzere gizli bekler.
        private readonly List<UnitToken> _unitTokens = new List<UnitToken>();
        private int _unitTokenCount;
        private readonly List<Vector2> _marchPoints = new List<Vector2>();

        private int _selectedProvince = MapHitTest.NotFound;

        public MapLabelsView(VisualElement parent, GameSession session)
        {
            _session = session;
            _map = session.Map;
            _layer = UiBuilder.Box(parent, "gw-layer");
            _layer.pickingMode = PickingMode.Ignore;

            _provinces = new VisualElement[_map.ProvinceCount];
            _provinceTexts = new Label[_map.ProvinceCount];
            _provinceVisible = new bool[_map.ProvinceCount];
            _labelOwners = (int[])session.ProvinceOwner.Clone();
            _alarmTokens = new VisualElement[_map.ProvinceCount];
            _alarmBoxes = new VisualElement[_map.ProvinceCount];
            _rebelLabeled = new bool[session.World.CountryCount];

            BuildSeas();
            BuildProvinces();
            BuildCountries();
            BuildCapitals();
        }

        public void SelectProvince(int province)
        {
            if (_selectedProvince != MapHitTest.NotFound)
            {
                _provinceTexts[_selectedProvince].RemoveFromClassList("gw-label-selected");
            }

            _selectedProvince = province;
            if (province != MapHitTest.NotFound)
            {
                _provinceTexts[province].AddToClassList("gw-label-selected");
            }
        }

        public void UpdatePositions(Vector2 center, float zoom)
        {
            float width = MapLayout.ViewWidth;
            float height = MapLayout.ViewHeight;
            float offsetX = width * 0.5f - center.x * zoom;
            float offsetY = height * 0.5f + center.y * zoom;

            UpdateSeas(zoom, offsetX, offsetY);
            UpdateProvinces(zoom, offsetX, offsetY, width, height);
            UpdateCountries(zoom, offsetX, offsetY);
            UpdateTokens(zoom, offsetX, offsetY);
        }

        private void BuildSeas()
        {
            foreach (SeaLabelData sea in _session.Ui.SeaLabels)
            {
                VisualElement anchor = MakeAnchor();
                Label text = UiBuilder.Text(anchor, sea.Name, "gw-sea-label", "gw-f-oswald-600");
                text.style.fontSize = sea.FontSize;
                text.style.letterSpacing = sea.LetterSpacing;
                _seas.Add(new SeaLabel { Anchor = anchor, World = MapLayout.ToWorld(sea.Lon, sea.Lat) });
            }
        }

        private void BuildProvinces()
        {
            for (int province = 0; province < _map.ProvinceCount; province++)
            {
                byte country = _map.ProvinceCountry[province];
                if (country == MapData.NoCountry)
                {
                    continue;
                }

                VisualElement anchor = MakeAnchor();
                anchor.style.display = DisplayStyle.None;
                _provinces[province] = anchor;
                _provinceTexts[province] = UiBuilder.Text(
                    anchor,
                    _map.ProvinceNames[province],
                    "gw-province-label",
                    "gw-f-600",
                    LabelClass(country));
            }
        }

        private void BuildCountries()
        {
            foreach (CountryViewData country in _session.Ui.Countries)
            {
                int index = System.Array.IndexOf(_map.Countries, country.Key);
                if (index < 0)
                {
                    continue;
                }

                AddCountryLabel(country.Name, MapLayout.ToWorld(country.Lon, country.Lat), index);
            }
        }

        private void AddCountryLabel(string name, Vector2 world, int country)
        {
            CountryRelation relation = _session.Relations[country];
            VisualElement anchor = MakeAnchor();
            VisualElement row = UiBuilder.Box(anchor, "gw-country-row");
            row.pickingMode = PickingMode.Ignore;

            string iconKey = relation == CountryRelation.Ally ? "shield" : relation == CountryRelation.War ? "swords" : null;
            if (iconKey != null)
            {
                Color tint = relation == CountryRelation.Ally ? UiColors.Hex("#10241A") : Color.white;
                var icon = new IconElement(_session.Icons.Get(iconKey), tint, CountryIconStroke);
                icon.AddToClassList("gw-country-icon");
                row.Add(icon);
            }

            UiBuilder.Text(row, name, "gw-country-label", "gw-f-oswald-700", LabelClass(country));

            _countries.Add(new CountryLabel
            {
                Anchor = anchor,
                World = world,
                IsOwn = relation == CountryRelation.Own
            });
        }

        // Şehir el değiştirince il adlarının rengi güncellenir, yeni isyancı devlete ad eklenir.
        public void RefreshOwners(Vector2 center, float zoom)
        {
            for (int province = 0; province < _labelOwners.Length; province++)
            {
                int owner = _session.ProvinceOwner[province];
                if (owner == _labelOwners[province] || _provinceTexts[province] == null)
                {
                    continue;
                }

                _provinceTexts[province].RemoveFromClassList(LabelClass(_labelOwners[province]));
                _provinceTexts[province].AddToClassList(LabelClass(owner));
                _labelOwners[province] = owner;
            }

            WorldState world = _session.World;
            for (int country = world.BaseCountryCount; country < world.CountryCount; country++)
            {
                int capital = world.CountryCapital[country];
                if (capital != WorldState.NoCity && !_rebelLabeled[country])
                {
                    _rebelLabeled[country] = true;
                    AddCountryLabel(NumberFormat.Upper(_session.CountryTitle(country)), new Vector2(_map.CenterX[capital], _map.CenterY[capital]), country);
                }
            }

            UpdatePositions(center, zoom);
        }

        // Oyuna başlayan her ülkenin başkenti kutusuz, soluk sarı bir yıldızla işaretlenir; başkent değişince yıldız da taşınır.
        private void BuildCapitals()
        {
            for (int country = 0; country < _session.World.BaseCountryCount; country++)
            {
                VisualElement anchor = MakeAnchor();
                var star = new IconElement(_session.Icons.Get("star"), UiColors.CapitalStar, 0f, true);
                star.AddToClassList("gw-capital-star");
                anchor.Add(star);
                _capitals.Add(new CapitalToken { Anchor = anchor, Country = country });
            }
        }

        private VisualElement MakeAnchor()
        {
            VisualElement anchor = UiBuilder.Box(_layer, "gw-anchor");
            anchor.pickingMode = PickingMode.Ignore;
            anchor.usageHints = UsageHints.DynamicTransform;
            return anchor;
        }

        // Koyu renkli ülkenin ve siyah isyancı devletin adı, ilişkisi ne olursa olsun açık renkle yazılır.
        private string LabelClass(int country)
        {
            if (_session.CountryColors.IsDark(country))
            {
                return "gw-label-dark";
            }

            switch (_session.Relations[country])
            {
                case CountryRelation.Ally: return "gw-label-light-ally";
                case CountryRelation.Peace: return "gw-label-light-peace";
                default: return "gw-label-dark";
            }
        }

        private void UpdateSeas(float zoom, float offsetX, float offsetY)
        {
            foreach (SeaLabel sea in _seas)
            {
                MoveTo(sea.Anchor, sea.World.x * zoom + offsetX, offsetY - sea.World.y * zoom);
                sea.Anchor.style.scale = new Scale(new Vector2(zoom, zoom));
            }
        }

        private void UpdateProvinces(float zoom, float offsetX, float offsetY, float width, float height)
        {
            for (int province = 0; province < _map.ProvinceCount; province++)
            {
                VisualElement anchor = _provinces[province];
                if (anchor == null)
                {
                    continue;
                }

                float x = _map.CenterX[province] * zoom + offsetX;
                float y = offsetY - _map.CenterY[province] * zoom;
                bool visible = x >= 0f && x <= width && y >= 0f && y <= height && ShouldShowProvince(province, zoom);

                if (visible != _provinceVisible[province])
                {
                    _provinceVisible[province] = visible;
                    anchor.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                }

                if (visible)
                {
                    MoveTo(anchor, x, y);
                }
            }
        }

        private bool ShouldShowProvince(int province, float zoom)
        {
            if (province == _selectedProvince)
            {
                return true;
            }

            bool foreign = _session.Relations[_session.ProvinceOwner[province]] != CountryRelation.Own;
            if (foreign && zoom < ForeignProvinceMinZoom)
            {
                return false;
            }

            float room = (_map.MaxX[province] - _map.MinX[province]) * zoom * ProvinceFit;
            return room >= _map.ProvinceNames[province].Length * ProvinceCharWidth;
        }

        private void UpdateCountries(float zoom, float offsetX, float offsetY)
        {
            foreach (CountryLabel country in _countries)
            {
                bool visible = zoom < CountryLabelMaxZoom && !(country.IsOwn && zoom >= OwnCountryMaxZoom);
                country.Anchor.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (!visible)
                {
                    continue;
                }

                // Ad ülkenin ortasında sabit durur; ülke ekrandan çıkınca adı da çıkar.
                MoveTo(country.Anchor, country.World.x * zoom + offsetX, offsetY - country.World.y * zoom);
            }
        }

        private void UpdateTokens(float zoom, float offsetX, float offsetY)
        {
            for (int i = 0; i < _unitTokenCount; i++)
            {
                UnitToken token = _unitTokens[i];
                MoveTo(token.Anchor, token.World.x * zoom + offsetX, offsetY - token.World.y * zoom + UnitOffset(token));
            }

            foreach (CapitalToken capital in _capitals)
            {
                int province = _session.World.CountryCapital[capital.Country];
                bool hasCapital = province != WorldState.NoCity;
                capital.Anchor.style.display = hasCapital ? DisplayStyle.Flex : DisplayStyle.None;
                if (hasCapital)
                {
                    MoveTo(capital.Anchor, _map.CenterX[province] * zoom + offsetX, offsetY - _map.CenterY[province] * zoom - TokenOffsetY);
                }
            }

            for (int province = 0; province < _alarmTokens.Length; province++)
            {
                VisualElement token = _alarmTokens[province];
                if (token != null && token.style.display != DisplayStyle.None)
                {
                    MoveTo(token, _map.CenterX[province] * zoom + offsetX, offsetY - _map.CenterY[province] * zoom - TokenOffsetY);
                }
            }
        }

        // Oyuncunun birliği olan her şehre ve yoldaki her gruba bir kutu koyar. Birliklerin yeri değişince çağrılır.
        public void RefreshUnits(Vector2 center, float zoom)
        {
            List<UnitPlace> places = UnitPlaces.Of(_session.World, _session.Player);
            List<UnitMarch> marches = _session.Marches;
            _unitTokenCount = places.Count + marches.Count;
            for (int i = 0; i < Mathf.Max(_unitTokenCount, _unitTokens.Count); i++)
            {
                if (i == _unitTokens.Count)
                {
                    _unitTokens.Add(MakeUnitToken());
                }

                UnitToken token = _unitTokens[i];
                token.Anchor.style.display = i < _unitTokenCount ? DisplayStyle.Flex : DisplayStyle.None;
                if (i < places.Count)
                {
                    UnitPlace place = places[i];
                    token.March = null;
                    token.City = place.City;
                    token.World = new Vector2(_map.CenterX[place.City], _map.CenterY[place.City]);
                    ShowUnits(token, place.Count, place.Icon);
                }
                else if (i < _unitTokenCount)
                {
                    token.March = marches[i - places.Count];
                    token.City = token.March.Target;
                    token.World = MarchPosition(token.March);
                    ShowUnits(token, token.March.Units.Count, token.March.Units[0].Template.Icon);
                }
            }

            float offsetX = MapLayout.ViewWidth * 0.5f - center.x * zoom;
            float offsetY = MapLayout.ViewHeight * 0.5f + center.y * zoom;
            UpdateTokens(zoom, offsetX, offsetY);
        }

        // Yoldaki birliklerin kutularını zamanla birlikte yürütür.
        public void MoveMarches(Vector2 center, float zoom)
        {
            float offsetX = MapLayout.ViewWidth * 0.5f - center.x * zoom;
            float offsetY = MapLayout.ViewHeight * 0.5f + center.y * zoom;
            for (int i = 0; i < _unitTokenCount; i++)
            {
                UnitToken token = _unitTokens[i];
                if (token.March != null)
                {
                    token.World = MarchPosition(token.March);
                    MoveTo(token.Anchor, token.World.x * zoom + offsetX, offsetY - token.World.y * zoom);
                }
            }
        }

        // Dokunulan yerdeki birlik kutusunu bulur; yürüyen grupta march dolu, city hedef şehirdir.
        // Kutular haritayı kaydırmayı engellemesin diye arayüz düğmesi değildir.
        public bool TryUnitsAt(Vector2 world, float zoom, out int city, out UnitMarch march)
        {
            for (int i = _unitTokenCount - 1; i >= 0; i--)
            {
                UnitToken token = _unitTokens[i];
                float x = (world.x - token.World.x) * zoom;
                float y = (token.World.y - world.y) * zoom - UnitOffset(token);
                if (Mathf.Abs(x) <= UnitTouchHalfWidth && y >= -UnitTouchAbove && y <= UnitTouchBelow)
                {
                    city = token.City;
                    march = token.March;
                    return true;
                }
            }

            city = MapHitTest.NotFound;
            march = null;
            return false;
        }

        private Vector2 MarchPosition(UnitMarch march)
        {
            MarchPath.Fill(_session, march, _marchPoints);
            return _marchPoints[0];
        }

        private float UnitOffset(UnitToken token)
        {
            return token.March == null && _provinceVisible[token.City] ? UnitOffsetY : 0f;
        }

        private UnitToken MakeUnitToken()
        {
            var token = new UnitToken { Anchor = MakeAnchor() };
            token.Box = UiBuilder.Box(token.Anchor, "gw-unit-token");
            token.Box.pickingMode = PickingMode.Ignore;
            token.Count = UiBuilder.Text(token.Box, "", "gw-unit-token-count", "gw-f-700");
            return token;
        }

        private void ShowUnits(UnitToken token, int count, string icon)
        {
            token.Count.text = count.ToString();
            if (token.IconKey == icon)
            {
                return;
            }

            if (token.Icon != null)
            {
                token.Icon.RemoveFromHierarchy();
            }

            token.IconKey = icon;
            token.Icon = _session.Icons.CreateUnitIcon(icon);
            token.Icon.AddToClassList("gw-unit-token-icon");
            token.Icon.pickingMode = PickingMode.Ignore;
            token.Box.Insert(0, token.Icon);
        }

        // Gün bitince çağrılır: alarmı veya isyanı olan illerin işaretini açar, biteninkini kapatır. İsyan kırmızı görünür.
        public void RefreshAlarms(Vector2 center, float zoom)
        {
            bool[] alarms = _session.ProvinceAlarm;
            bool[] rebellions = _session.ProvinceRebellion;
            for (int province = 0; province < alarms.Length; province++)
            {
                bool isShown = alarms[province] || rebellions[province];
                VisualElement token = _alarmTokens[province];
                if (isShown && token == null)
                {
                    token = MakeAnchor();
                    VisualElement box = UiBuilder.Box(token, "gw-token", "gw-token-alarm");
                    box.pickingMode = PickingMode.Ignore;
                    UiBuilder.Text(box, "!", "gw-token-text", "gw-f-oswald-700");
                    _alarmTokens[province] = token;
                    _alarmBoxes[province] = box;
                }

                if (token != null)
                {
                    token.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
                    _alarmBoxes[province].EnableInClassList("gw-token-rebel", rebellions[province]);
                }
            }

            float offsetX = MapLayout.ViewWidth * 0.5f - center.x * zoom;
            float offsetY = MapLayout.ViewHeight * 0.5f + center.y * zoom;
            UpdateTokens(zoom, offsetX, offsetY);
        }

        private static void MoveTo(VisualElement element, float x, float y)
        {
            element.style.translate = new Translate(x, y);
        }
    }
}
