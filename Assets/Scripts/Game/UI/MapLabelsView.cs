using System.Collections.Generic;
using System.Globalization;
using GeoWar.Map;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    public enum MapTokenKind : byte
    {
        // Oyuncunun şehirde duran birlikleri.
        Units,
        March,
        Enemy,
        Battle
    }

    // Haritada dokunulan kutu. Yürüyen grupta March dolu, City hedef şehirdir.
    public readonly struct MapToken
    {
        public readonly MapTokenKind Kind;
        public readonly int City;
        public readonly UnitMarch March;

        public MapToken(MapTokenKind kind, int city, UnitMarch march)
        {
            Kind = kind;
            City = city;
            March = march;
        }
    }

    // Haritanın üstündeki yazılar: il ve ülke adları, deniz adları, başkent ve alarm işaretleri.
    // Sadece kamera oynayınca güncellenir. Uzakta ülkelerin, yakında şehirlerin adı yazar; küçük kalan şehrin adı yazılmaz.
    public sealed class MapLabelsView
    {
        // Bu yakınlığa kadar ülkelerin, sonrasında şehirlerin adı yazar.
        private const float CountryViewMaxZoom = 1.6f;

        // Şehir adlarının yazıldığı en uzak görünüm; sınırın biraz üstündedir ki yuvarlama farkı onu geri almasın.
        public const float CityViewZoom = 1.7f;
        private const float ProvinceFit = 0.9f;

        // Ülke adı, ülkenin içindeki en uzun çizgiyi boydan boya kaplar: yazının boyu ülkeyle orantılıdır, harflerin arası kalan yere açılır.
        // Ad haritaya çizilmiş gibidir; haritayla kayar ve büyür. Okunur kalsın diye belli bir açıdan çok eğilmez; az yer kazandıran eğim de kullanılmaz.
        // Ölçek GeoWar.uss içindeki .gw-country-label yazısına göredir; ekranda MinCountryScale altında kalan ad yazılmaz.
        private const float MaxCountryAngle = 40f;
        private const float MinTiltGain = 1.1f;
        private const float CountryFill = 0.8f;

        // Harfler sığabilecekleri boyun bu kadarıdır; ad yine ülkeyi boydan boya kaplar, harflerin arası açılır.
        private const float CountryLetterShare = 0.78f;
        private const float CountryCharWidth = 5.6f;
        private const float CountryFontSize = 12f;
        private const float CountryTextHeight = 11f;
        private const float MinCountryScale = 0.62f;
        private const float TokenOffsetY = 16f;
        private const float CountryIconStroke = 2.4f;

        // Düşman birliğinin türü ve sayısı bilinmez; hepsinde aynı simge ve soru işareti durur.
        private const string EnemyIcon = "infantry";
        private const string EnemyCount = "?";
        private const string BattleIcon = "swords";
        private const float BattleIconStroke = 2.6f;

        // Birlik kutusu il adının altında durur.
        private const float UnitOffsetY = 17f;

        // Dokunma alanı kutudan büyüktür, parmakla kolay tutulsun. Üstteki il adına taşmaz: ada dokununca şehir açılır.
        public const float UnitTouchHalfWidth = 24f;
        private const float UnitTouchAbove = 10f;
        private const float UnitTouchBelow = 22f;

        // Kaynak simgelerinin üstüne gelmemesi gereken işaretlerin ekrandaki boyu.
        private const float UnitTokenWidth = 36f;
        private const float UnitTokenHeight = 20f;
        private const float MarkAboveSize = 20f;

        // Başkent yıldızının yakındaki boyu (.gw-capital-star) ve en uzak görünümde bunun ne kadarına indiği.
        private const float CapitalStarSize = 20f;
        private const float FarStarScale = 0.7f;

        private sealed class CountryLabel
        {
            public VisualElement Anchor;
            public VisualElement Row;
            public Label Text;
            public IconElement Icon;
            public string Name;
            public int Country;
            public LabelSpan Span;

            // Yazının harita birimindeki büyüklüğü; ekrandaki ölçek bunun yakınlıkla çarpımıdır.
            public float Scale;
        }

        private sealed class SeaLabel
        {
            public VisualElement Anchor;
            public Vector2 World;
        }

        private sealed class CapitalToken
        {
            public VisualElement Anchor;
            public CountryLabel Label;
        }

        private sealed class UnitToken
        {
            public VisualElement Anchor;
            public VisualElement Box;
            public VisualElement Icon;
            public string IconKey;

            // Oyuncunun birliklerinde ilk gösterişte kurulur; düşman ve savaş kutusunda görünmez.
            public EnduranceBar Endurance;
            public Label Count;
            public MapTokenKind Kind;

            // Yürüyen birliklerde hedef şehir.
            public int City;

            // Yalnızca yürüyen birliklerin kutusunda doludur.
            public UnitMarch March;
            public Vector2 World;
        }

        private readonly MapData _map;
        private readonly GameSession _session;
        private readonly VisualElement _layer;

        // Ülke adları şehir adlarının altında kalır.
        private readonly VisualElement _countryLayer;
        private readonly VisualElement[] _provinces;
        private readonly Label[] _provinceTexts;
        private readonly bool[] _provinceVisible;
        private readonly int[] _labelOwners;
        private readonly VisualElement[] _alarmTokens;
        private readonly VisualElement[] _alarmIcons;
        private readonly bool[] _rebelLabeled;
        private readonly bool[] _countryChanged;
        private readonly List<int> _countryProvinces = new List<int>();
        private readonly LabelSpanFinder _spans;
        private readonly List<CountryLabel> _countries = new List<CountryLabel>();
        private readonly List<SeaLabel> _seas = new List<SeaLabel>();
        private readonly List<CapitalToken> _capitals = new List<CapitalToken>();

        // İlk _unitTokenCount tanesi ekrandadır, kalanı yeniden kullanılmak üzere gizli bekler.
        private readonly List<UnitToken> _unitTokens = new List<UnitToken>();
        private int _unitTokenCount;

        // Birlik kutusu duran şehirler.
        private readonly bool[] _cityHasToken;
        private readonly List<Vector2> _marchPoints = new List<Vector2>();
        private readonly List<int> _enemyCities = new List<int>();
        private readonly List<CityBattle> _battles = new List<CityBattle>();
        private readonly List<int> _battleOrigins = new List<int>();

        private int _selectedProvince = MapHitTest.NotFound;

        // Teslimiyette masadaki iller ve onları bırakan ülke; seçim ekranı kapalıyken null.
        private bool[] _offered;
        private int _offeredBy;

        public MapLabelsView(VisualElement parent, GameSession session)
        {
            _session = session;
            _map = session.Map;
            _spans = new LabelSpanFinder(_map);
            _layer = UiBuilder.Box(parent, "gw-layer");
            _layer.pickingMode = PickingMode.Ignore;
            _countryLayer = UiBuilder.Box(_layer, "gw-layer");
            _countryLayer.pickingMode = PickingMode.Ignore;

            _provinces = new VisualElement[_map.ProvinceCount];
            _provinceTexts = new Label[_map.ProvinceCount];
            _provinceVisible = new bool[_map.ProvinceCount];
            _labelOwners = (int[])session.ProvinceOwner.Clone();
            _alarmTokens = new VisualElement[_map.ProvinceCount];
            _alarmIcons = new VisualElement[_map.ProvinceCount];
            _rebelLabeled = new bool[session.World.CountryCount];
            _countryChanged = new bool[session.World.CountryCount];
            _cityHasToken = new bool[_map.ProvinceCount];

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

        // Teslimiyet ekranında masadaki şehirlerin adı uzaktan da görünür, ülkenin adı kalkar.
        public void ShowOffer(int country, bool[] offered)
        {
            _offeredBy = country;
            _offered = offered;
        }

        public void HideOffer()
        {
            _offered = null;
        }

        public void UpdatePositions(Vector2 center, float zoom)
        {
            float width = MapLayout.ViewWidth;
            float height = MapLayout.ViewHeight;
            float offsetX = width * 0.5f - center.x * zoom;
            float offsetY = height * 0.5f + center.y * zoom;

            UpdateSeas(zoom, offsetX, offsetY);
            UpdateCountries(zoom, offsetX, offsetY);
            UpdateProvinces(zoom, offsetX, offsetY, width, height);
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
                    "gw-f-700",
                    "gw-map-label");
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

                AddCountryLabel(country.Name, index);
            }
        }

        private void AddCountryLabel(string name, int country)
        {
            VisualElement anchor = MakeAnchor(_countryLayer);
            VisualElement row = UiBuilder.Box(anchor, "gw-country-row");
            row.pickingMode = PickingMode.Ignore;

            var label = new CountryLabel
            {
                Anchor = anchor,
                Row = row,
                Text = UiBuilder.Text(row, "", "gw-map-label", "gw-country-label", "gw-f-oswald-700"),
                Name = name,
                Country = country
            };
            ShowRelationIcon(label);
            PlaceCountry(label);
            _countries.Add(label);
        }

        // Ülke şehir alıp verince yeniden çağrılır; ad bugünkü sınırın içine yerleşir. Kamera oynayınca yeri değişmez.
        private void PlaceCountry(CountryLabel label)
        {
            _countryProvinces.Clear();
            for (int province = 0; province < _map.ProvinceCount; province++)
            {
                if (_session.ProvinceOwner[province] == label.Country)
                {
                    _countryProvinces.Add(province);
                }
            }

            if (_countryProvinces.Count == 0)
            {
                return;
            }

            float letters = label.Name.Length * CountryCharWidth;
            label.Span = _spans.FindTilted(_countryProvinces, CountryTextHeight / letters, MaxCountryAngle, MinTiltGain);
            float room = label.Span.Width * CountryFill;
            label.Scale = Mathf.Min(room / letters, label.Span.Height * CountryFill / CountryTextHeight) * CountryLetterShare;

            // Arayüzde açı saat yönünde artar, haritada tersine.
            label.Anchor.style.rotate = new Rotate(Angle.Degrees(-label.Span.Angle));

            // Harf aralığı ayarı bazı harf çiftlerinde uygulanmıyor (ör. S-Y, Y-A); araya konan boşluk hepsinde eşittir.
            float spread = (room / label.Scale - letters) / Mathf.Max(1, label.Name.Length - 1);
            string em = (spread / CountryFontSize).ToString("0.###", CultureInfo.InvariantCulture);
            label.Text.text = string.Join("<space=" + em + "em>", label.Name.ToCharArray());
        }

        private static bool IsReadable(CountryLabel label, float zoom)
        {
            return label.Scale * zoom >= MinCountryScale;
        }

        private void RemoveCountryLabel(int country)
        {
            int index = _countries.FindIndex(label => label.Country == country);
            _countries[index].Anchor.RemoveFromHierarchy();
            _countries.RemoveAt(index);
        }

        // Müttefikin adının solunda kalkan, düşmanınkinde kılıç durur.
        private void ShowRelationIcon(CountryLabel label)
        {
            if (label.Icon != null)
            {
                label.Icon.RemoveFromHierarchy();
                label.Icon = null;
            }

            CountryRelation relation = _session.Relations[label.Country];
            string iconKey = relation == CountryRelation.Ally ? "shield" : relation == CountryRelation.War ? "swords" : null;
            if (iconKey == null)
            {
                return;
            }

            label.Icon = new IconElement(_session.Icons.Get(iconKey), UiColors.Text, CountryIconStroke);
            label.Icon.AddToClassList("gw-country-icon");
            label.Row.Insert(0, label.Icon);
        }

        // Ülkeyle ilişki değişince adının simgesi güncellenir.
        public void RefreshRelation(int country)
        {
            foreach (CountryLabel label in _countries)
            {
                if (label.Country == country)
                {
                    ShowRelationIcon(label);
                }
            }
        }

        // Şehir el değiştirince iki ülkenin adı yeniden yerleşir, yeni isyancı devlete ad eklenir.
        public void RefreshOwners(Vector2 center, float zoom)
        {
            for (int province = 0; province < _labelOwners.Length; province++)
            {
                int owner = _session.ProvinceOwner[province];
                if (owner == _labelOwners[province] || _provinceTexts[province] == null)
                {
                    continue;
                }

                _countryChanged[_labelOwners[province]] = true;
                _countryChanged[owner] = true;
                _labelOwners[province] = owner;
            }

            WorldState world = _session.World;
            for (int country = world.BaseCountryCount; country < world.CountryCount; country++)
            {
                // Düşen isyancı devletin yerini sonra başka bir devlet alabilir.
                if (_rebelLabeled[country] && !Rebellions.IsRebelState(world, country))
                {
                    RemoveCountryLabel(country);
                    _rebelLabeled[country] = false;
                }

                int capital = world.CountryCapital[country];
                if (capital != WorldState.NoCity && !_rebelLabeled[country])
                {
                    _rebelLabeled[country] = true;
                    AddCountryLabel(NumberFormat.Upper(_session.CountryTitle(country)), country);
                }
            }

            foreach (CountryLabel label in _countries)
            {
                if (_countryChanged[label.Country])
                {
                    PlaceCountry(label);
                }
            }

            System.Array.Clear(_countryChanged, 0, _countryChanged.Length);
            UpdatePositions(center, zoom);
        }

        // Oyuna başlayan her ülkenin başkenti pirinç bir yıldızla işaretlenir; başkent değişince yıldız da taşınır.
        // Ülkenin adı okunmayacak kadar uzakta yıldız da görünmez.
        private void BuildCapitals()
        {
            for (int country = 0; country < _session.World.BaseCountryCount; country++)
            {
                VisualElement anchor = MakeAnchor();
                VisualElement star = _session.Icons.CreateCapitalIcon();
                star.AddToClassList("gw-capital-star");
                anchor.Add(star);
                _capitals.Add(new CapitalToken { Anchor = anchor, Label = _countries.Find(label => label.Country == country) });
            }
        }

        private VisualElement MakeAnchor()
        {
            return MakeAnchor(_layer);
        }

        private static VisualElement MakeAnchor(VisualElement parent)
        {
            VisualElement anchor = UiBuilder.Box(parent, "gw-anchor");
            anchor.pickingMode = PickingMode.Ignore;
            anchor.usageHints = UsageHints.DynamicTransform;
            return anchor;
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

                Vector2 point = _session.CityPoint(province);
                float x = point.x * zoom + offsetX;
                float y = offsetY - point.y * zoom;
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

        // Haritada şehirlerin değil ülkelerin adı yazıyor mu? Dokunuş da buna göre ülkeyi veya şehri seçer.
        public static bool IsCountryView(float zoom)
        {
            return zoom < CountryViewMaxZoom;
        }

        private bool ShouldShowProvince(int province, float zoom)
        {
            if (province == _selectedProvince)
            {
                return true;
            }

            bool isOffered = _offered != null && _offered[province];
            if (!isOffered && IsCountryView(zoom))
            {
                return false;
            }

            float room = _session.CitySpans[province].Width * zoom * ProvinceFit;
            return room >= _map.ProvinceNames[province].Length * MapLayout.CityCharWidth;
        }

        private void UpdateCountries(float zoom, float offsetX, float offsetY)
        {
            foreach (CountryLabel country in _countries)
            {
                // Bütün şehirleri alınan ülkenin adı kalkar.
                bool visible = IsCountryView(zoom)
                    && IsReadable(country, zoom)
                    && !(_offered != null && country.Country == _offeredBy)
                    && CountryReport.CityCount(_session.World, country.Country) > 0;
                country.Anchor.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (!visible)
                {
                    continue;
                }

                MoveTo(country.Anchor, country.Span.X * zoom + offsetX, offsetY - country.Span.Y * zoom);
                country.Anchor.style.scale = new Scale(new Vector2(country.Scale * zoom, country.Scale * zoom));
            }
        }

        private void UpdateTokens(float zoom, float offsetX, float offsetY)
        {
            for (int i = 0; i < _unitTokenCount; i++)
            {
                UnitToken token = _unitTokens[i];
                MoveTo(token.Anchor, token.World.x * zoom + offsetX, offsetY - token.World.y * zoom + UnitOffset(token, zoom));
            }

            float starScale = StarScale(zoom);
            foreach (CapitalToken capital in _capitals)
            {
                int province = _session.World.CountryCapital[capital.Label.Country];
                bool isShown = province != WorldState.NoCity && IsReadable(capital.Label, zoom);
                capital.Anchor.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
                if (isShown)
                {
                    capital.Anchor.style.scale = new Scale(new Vector2(starScale, starScale));
                    MoveMark(capital.Anchor, province, zoom, offsetX, offsetY + MarkOffset(_provinceVisible[province]));
                }
            }

            for (int province = 0; province < _alarmTokens.Length; province++)
            {
                VisualElement token = _alarmTokens[province];
                if (IsShownAlarm(province))
                {
                    MoveMark(token, province, zoom, offsetX, offsetY + MarkOffset(_provinceVisible[province]));
                }
            }
        }

        private void MoveMark(VisualElement token, int province, float zoom, float offsetX, float offsetY)
        {
            Vector2 point = _session.CityPoint(province);
            MoveTo(token, point.x * zoom + offsetX, offsetY - point.y * zoom);
        }

        // Yıldız ve alarm şehrin adı yazıyorsa adın üstünde, yazmıyorsa tam şehrin yerinde durur.
        private static float MarkOffset(bool hasName)
        {
            return hasName ? -TokenOffsetY : 0f;
        }

        // Yıldız uzakta küçülür; alarmın boyu değişmez.
        private static float StarScale(float zoom)
        {
            return Mathf.Lerp(FarStarScale, 1f, Mathf.InverseLerp(MapLayout.MinZoom, CountryViewMaxZoom, zoom));
        }

        // Oyuncunun birliği olan her şehre, yoldaki her gruba, görülen düşman birliklerine ve savaşlara bir kutu koyar.
        // Birliklerin yeri veya savaş değişince çağrılır.
        public void RefreshUnits(Vector2 center, float zoom)
        {
            _unitTokenCount = 0;
            System.Array.Clear(_cityHasToken, 0, _cityHasToken.Length);
            foreach (UnitPlace place in UnitPlaces.Of(_session.World, _session.Player))
            {
                UnitToken token = CityToken(MapTokenKind.Units, place.City);
                ShowUnits(token, place.Count.ToString(), place.Icon, place.Color);
                ShowEndurance(token);
            }

            foreach (UnitMarch march in _session.Marches)
            {
                UnitToken token = NextToken(MapTokenKind.March, march.Target, march, MarchPosition(march));
                ShowUnits(token, march.Units.Count.ToString(), march.Units[0].Template.Icon, march.Units[0].Template.Color);
                ShowEndurance(token);
            }

            _session.CollectEnemyUnits(_enemyCities);
            foreach (int city in _enemyCities)
            {
                ShowUnits(CityToken(MapTokenKind.Enemy, city), EnemyCount, EnemyIcon, _session.Ui.UnitColors[0]);
            }

            _session.CollectBattles(_battles);
            foreach (CityBattle battle in _battles)
            {
                Vector2 point = MarchPath.BattlePoint(_session, battle, _battleOrigins);
                ShowBattle(NextToken(MapTokenKind.Battle, battle.City, null, point), _session.ScoreIn(battle), _session.LeadIn(battle));
            }

            for (int i = _unitTokenCount; i < _unitTokens.Count; i++)
            {
                _unitTokens[i].Anchor.style.display = DisplayStyle.None;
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

        private UnitToken CityToken(MapTokenKind kind, int city)
        {
            _cityHasToken[city] = true;
            return NextToken(kind, city, null, _session.CityPoint(city));
        }

        private UnitToken NextToken(MapTokenKind kind, int city, UnitMarch march, Vector2 world)
        {
            if (_unitTokenCount == _unitTokens.Count)
            {
                _unitTokens.Add(MakeUnitToken());
            }

            UnitToken token = _unitTokens[_unitTokenCount++];
            token.Kind = kind;
            token.City = city;
            token.March = march;
            token.World = world;
            token.Anchor.style.display = DisplayStyle.Flex;
            token.Box.EnableInClassList("gw-unit-token-enemy", kind == MapTokenKind.Enemy);
            token.Box.EnableInClassList("gw-unit-token-battle", kind == MapTokenKind.Battle);
            if (kind == MapTokenKind.Enemy || kind == MapTokenKind.Battle)
            {
                token.Endurance?.Hide();
            }

            token.Count.style.color = StyleKeyword.Null;
            token.Box.style.borderTopColor = StyleKeyword.Null;
            token.Box.style.borderRightColor = StyleKeyword.Null;
            token.Box.style.borderBottomColor = StyleKeyword.Null;
            token.Box.style.borderLeftColor = StyleKeyword.Null;
            return token;
        }

        // Dokunulan yerdeki kutuyu bulur. Kutular haritayı kaydırmayı engellemesin diye arayüz düğmesi değildir.
        public bool TryTokenAt(Vector2 world, float zoom, out MapToken hit)
        {
            for (int i = _unitTokenCount - 1; i >= 0; i--)
            {
                UnitToken token = _unitTokens[i];
                float x = (world.x - token.World.x) * zoom;
                float y = (token.World.y - world.y) * zoom - UnitOffset(token, zoom);
                if (Mathf.Abs(x) <= UnitTouchHalfWidth && y >= -UnitTouchAbove && y <= UnitTouchBelow)
                {
                    hit = new MapToken(token.Kind, token.City, token.March);
                    return true;
                }
            }

            hit = new MapToken(MapTokenKind.Units, MapHitTest.NotFound, null);
            return false;
        }

        private Vector2 MarchPosition(UnitMarch march)
        {
            MarchPath.Fill(_session, march, _marchPoints);
            return _marchPoints[0];
        }

        // Şehrin adının, birlik kutusunun, yıldızının ve alarmının ekranda kapladığı yerler; şehrin merkezine göre, y aşağı doğru artar.
        // Şehir ekranın dışındayken de aynı sonucu verir.
        public void CollectMarks(int city, float zoom, List<Rect> marks)
        {
            marks.Clear();
            bool hasName = ShouldShowProvince(city, zoom);
            if (hasName)
            {
                marks.Add(Centered(0f, _map.ProvinceNames[city].Length * MapLayout.CityCharWidth, MapLayout.CityTextHeight));
            }

            if (_cityHasToken[city])
            {
                marks.Add(Centered(CityTokenOffset(city, hasName, zoom), UnitTokenWidth, UnitTokenHeight));
            }

            if (IsShownCapital(city, zoom) || IsShownAlarm(city))
            {
                marks.Add(Centered(MarkOffset(hasName), MarkAboveSize, MarkAboveSize));
            }
        }

        private bool IsShownAlarm(int city)
        {
            VisualElement alarm = _alarmTokens[city];
            return alarm != null && alarm.style.display != DisplayStyle.None;
        }

        private static Rect Centered(float y, float width, float height)
        {
            return new Rect(-width / 2f, y - height / 2f, width, height);
        }

        private bool IsShownCapital(int city, float zoom)
        {
            foreach (CapitalToken capital in _capitals)
            {
                if (_session.World.CountryCapital[capital.Label.Country] == city)
                {
                    return IsReadable(capital.Label, zoom);
                }
            }

            return false;
        }

        private float UnitOffset(UnitToken token, float zoom)
        {
            return token.March == null && token.Kind != MapTokenKind.Battle ? CityTokenOffset(token.City, _provinceVisible[token.City], zoom) : 0f;
        }

        // Şehirde duran birliğin kutusu adın, adı yazmayan şehirde alarmın veya başkent yıldızının altındadır; hiçbiri yoksa şehrin tam yerindedir.
        private float CityTokenOffset(int city, bool hasName, float zoom)
        {
            if (hasName)
            {
                return UnitOffsetY;
            }

            if (IsShownAlarm(city))
            {
                return (MarkAboveSize + UnitTokenHeight) / 2f;
            }

            return IsShownCapital(city, zoom) ? (CapitalStarSize * StarScale(zoom) + UnitTokenHeight) / 2f : 0f;
        }

        private UnitToken MakeUnitToken()
        {
            var token = new UnitToken { Anchor = MakeAnchor() };
            token.Box = UiBuilder.Box(token.Anchor, "gw-unit-token");
            token.Box.pickingMode = PickingMode.Ignore;
            token.Count = UiBuilder.Text(token.Box, "", "gw-unit-token-count", "gw-f-700");
            return token;
        }

        private void ShowUnits(UnitToken token, string count, string icon, string color)
        {
            token.Count.text = count;
            if (token.IconKey != icon)
            {
                SetTokenIcon(token, icon, _session.Icons.CreateUnitIcon(icon));
            }

            IconLibrary.SetUnitColor(token.Icon, color);
        }

        private void ShowEndurance(UnitToken token)
        {
            if (token.Endurance == null)
            {
                token.Endurance = new EnduranceBar(token.Icon);
            }

            token.Endurance.Show(BattleText.AverageEndurancePercent(_session.Units, token.City, token.March));
        }

        // Savaş işareti, birliklerin arasında durur: 0-100 skor, rengi kimin önde olduğu.
        private void ShowBattle(UnitToken token, int score, int lead)
        {
            Color color = BattleView.LeadColor(lead);
            UiBuilder.SetBorder(token.Box, color);
            token.Count.text = score.ToString();
            token.Count.style.color = color;
            SetTokenIcon(token, BattleIcon, new IconElement(_session.Icons.Get(BattleIcon), color, BattleIconStroke));
        }

        private static void SetTokenIcon(UnitToken token, string key, VisualElement icon)
        {
            if (token.Icon != null)
            {
                token.Icon.RemoveFromHierarchy();
            }

            token.IconKey = key;
            token.Icon = icon;
            token.Icon.AddToClassList("gw-unit-token-icon");
            token.Icon.pickingMode = PickingMode.Ignore;
            token.Box.Insert(0, token.Icon);
            token.Endurance?.MoveTo(token.Icon);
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
                    VisualElement icon = _session.Icons.CreateAlarmIcon();
                    icon.AddToClassList("gw-alarm-mark");
                    token.Add(icon);
                    _alarmTokens[province] = token;
                    _alarmIcons[province] = icon;
                }

                if (token != null)
                {
                    token.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
                    _session.Icons.ShowAlarm(_alarmIcons[province], rebellions[province]);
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
