using GeoWar.Map;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Arayüzün kökü: paneli açar, telefonun çentiğini boşlukla geçer, ekran parçalarını kurar ve seçimi yönetir.
    public sealed class GameUi
    {
        private const string PanelResource = "UI/GeoWarPanel";
        private const string StyleResource = "UI/GeoWar";
        private const float ZoomStep = 1.4f;
        private const float MinFocusZoom = 1.1f;

        // Ülkeye dokununca ikinci dokunuş bu kadar beklenir.
        private const float SecondTapSeconds = 0.3f;
        private const float HeaderHeight = 86f;
        private const float DockHeight = 52f;
        private const float ProvincePanelHeight = 442f;

        // Panelin boyu içeriğine göre değişir; bu, iki satır bilgisi ve yatağı olan şehirdeki boyudur.
        private const float ForeignPanelHeight = 166f;
        private const float CountryPanelHeight = 350f;
        private const float SurrenderPanelHeight = 245f;

        // Haritaya sığdırılan ülkenin ekran kenarlarına bıraktığı pay.
        private const float FitShare = 0.88f;
        private const int NoSlot = -1;
        private const int NoCell = -1;

        private readonly MapCameraController _camera;
        private readonly MapView _mapView;
        private readonly GameSession _session;
        private readonly IPanel _panel;
        private readonly HudView _hud;
        private readonly MarchLinesView _marchLines;
        private readonly MapLabelsView _labels;
        private readonly DepositIconsView _deposits;
        private readonly MapViewButtons _mapViews;
        private readonly EconomyMapColors _economyColors;
        private readonly MarchPopupView _marchPopup;
        private readonly ProvincePanelView _provincePanel;
        private readonly ForeignPanelView _foreignPanel;
        private readonly CountryPanelView _countryPanel;
        private readonly BuilderView _builder;
        private readonly ResourceWindowView _resourceWindow;
        private readonly ResourceDetailView _resourceDetail;
        private readonly StockView _stock;
        private readonly MarketView _market;
        private readonly EnergyView _energy;
        private readonly MilitaryView _military;
        private readonly RebellionView _rebellions;
        private readonly TaxView _tax;
        private readonly TreasuryView _treasury;
        private readonly ProductView _product;
        private readonly UpgradeView _upgrade;
        private readonly SurveyView _survey;
        private readonly CloseFacilityView _closeFacility;
        private readonly DeclareWarView _declareWar;
        private readonly TributeView _tribute;
        private readonly SurrenderView _surrender;
        private readonly FactoriesView _factories;
        private readonly FactoryTypeView _factoryType;
        private readonly CityUnitsView _cityUnits;
        private readonly DisbandView _disband;
        private readonly BattleView _battle;
        private readonly BattleNewsView _battleNews;
        private readonly GameOverView _gameOver;
        private readonly MainMenuView _mainMenu;
        private readonly NewGameView _newGame;
        private readonly EventFeedView _eventFeed;

        // Bütün pencereler, üstte duran önce: geri hareketi bu sırayla kapatır.
        private readonly WindowBase[] _windows;

        // Seçili şehre ait pencereler; seçim değişince kapanır.
        private readonly WindowBase[] _cityWindows;
        private readonly GameObject _documentObject;
        private readonly PanelSettings _panelSettings;
        private readonly VisualElement _frame;
        private readonly VisualElement _safeTopBar;
        private readonly VisualElement _safeBottomBar;
        private float _safeTop;
        private float _safeBottom;
        private int _screenWidth;
        private int _screenHeight;
        private int _selectedOwner;

        // Uzak görünümde haritadan seçilen ülke; şehir seçiliyken boştur.
        private int _selectedCountry = WorldState.NoCountry;

        // Ülkeyi seçen dokunuşun şehri ve o andaki kamera; panel açılana kadar doludur.
        private int _tappedProvince = MapHitTest.NotFound;
        private Vector2 _tappedCenter;
        private float _countryOpenTime;

        // Seçili birlikler için haritada dokunulan hedef; yoksa MapHitTest.NotFound.
        private int _marchTarget = MapHitTest.NotFound;

        // İsyan penceresi oyunu durdurur; pencere kapanınca oyun bu hızla devam eder.
        private int _speedBeforeRebellions;

        // Teslimiyet ekranı da oyunu durdurur.
        private int _speedBeforeSurrender;

        // Ana menü de oyunu durdurur.
        private int _speedBeforeMenu;

        // startNewGame, onay düğmesinin içinden çağrılır; arayüz o sırada çalıştığı için burada silinmez, Remove daha sonra çağrılır.
        public GameUi(GameObject host, GameSession session, MapView mapView, MapCameraController cameraController, System.Action startNewGame)
        {
            _session = session;
            _mapView = mapView;
            _camera = cameraController;

            var documentObject = new GameObject("UI");
            documentObject.transform.SetParent(host.transform, false);
            documentObject.SetActive(false);
            var document = documentObject.AddComponent<UIDocument>();
            // Kopya kullanılır: ölçek kuralı oyun sırasında değişir, dosyadaki ayar bozulmasın.
            _panelSettings = Object.Instantiate(Resources.Load<PanelSettings>(PanelResource));
            _panelSettings.match = MapLayout.PanelMatch;
            document.panelSettings = _panelSettings;
            documentObject.SetActive(true);
            _documentObject = documentObject;

            VisualElement documentRoot = document.rootVisualElement;
            documentRoot.pickingMode = PickingMode.Ignore;
            documentRoot.styleSheets.Add(Resources.Load<StyleSheet>(StyleResource));
            _panel = documentRoot.panel;

            VisualElement root = UiBuilder.Passive(documentRoot, "gw-root");

            var vignette = new VignetteElement();
            vignette.AddToClassList("gw-layer");
            root.Add(vignette);

            RefreshDams();
            _marchLines = new MarchLinesView(root, session);
            _labels = new MapLabelsView(root, session);
            _deposits = new DepositIconsView(root, session, _labels);
            _marchPopup = new MarchPopupView(root, session, SendMarch);

            VisualElement frame = UiBuilder.Passive(root, "gw-layer");
            _frame = frame;

            var text = new FacilityText(session);
            _hud = new HudView(
                frame,
                session,
                () => cameraController.AnimateZoom(ZoomStep),
                () => cameraController.AnimateZoom(1f / ZoomStep),
                FitCountry,
                ToggleRebellions,
                ToggleResource,
                ToggleStock,
                ToggleFactories,
                ToggleMarket,
                ToggleEnergy,
                ToggleMilitary,
                ToggleTreasury,
                ToggleMenu);

            // Pencerelerden önce kurulur, onların arkasında kalır.
            _economyColors = new EconomyMapColors(session);
            _mapViews = new MapViewButtons(frame, session, OnMapViewChanged);
            _eventFeed = new EventFeedView(frame, session);

            _provincePanel = new ProvincePanelView(frame, session, text, ClearSelection, OpenCountry, OpenBuilder, OpenTax, OpenProduct, OpenUpgrade, OpenSurvey, OpenClose, OnFacilityChanged);
            _foreignPanel = new ForeignPanelView(frame, session, ClearSelection, OpenCountry);
            _countryPanel = new CountryPanelView(frame, session, ClearSelection, FocusOnSelected, OpenDeclareWar, country => _tribute.Open(country), OpenSurrender);
            _surrender = new SurrenderView(frame, session, ShowSurrenderSelection, OnSurrenderClosed, ReturnToCountry, OnSurrenderSigned);
            _builder = new BuilderView(frame, session, text, ClearSelection, OnFacilityBuilt, OnStateChanged);
            _resourceDetail = new ResourceDetailView(frame, session, OnAdvice);
            _resourceWindow = new ResourceWindowView(frame, session, _resourceDetail, () => _hud.SetOpenCell(NoCell), () => _hud.RebuildBar(), OnAdvice);
            _stock = new StockView(frame, session, _resourceDetail, () => _hud.SetActiveDock(HudView.NoDock));
            _factories = new FactoriesView(frame, session, building => _factoryType.Open(building), building => _upgrade.OpenAll(building), OpenOffers, () => _hud.SetActiveDock(HudView.NoDock));
            _factoryType = new FactoryTypeView(frame, session, text, building => _upgrade.OpenAll(building), OpenOffers, OpenFacility, CloseScreens);
            _market = new MarketView(frame, session, _resourceDetail, () => _hud.SetActiveDock(HudView.NoDock), OnStateChanged);
            _energy = new EnergyView(frame, session, () => _hud.SetActiveDock(HudView.NoDock), OnStateChanged);
            _military = new MilitaryView(frame, session, OnMilitaryClosed, units => _disband.Open(units));
            _rebellions = new RebellionView(frame, session, OnRebellionsClosed, OnRebellionAnswered);
            _tax = new TaxView(frame, session, () => _provincePanel.Refresh());
            _treasury = new TreasuryView(frame, session, () => _provincePanel.Refresh());
            _product = new ProductView(frame, session, text, OnFacilityChanged);
            _upgrade = new UpgradeView(frame, session, text, OnFacilityChanged);
            _survey = new SurveyView(frame, session, OnFacilityChanged);
            _closeFacility = new CloseFacilityView(frame, session, OnFacilityClosed);
            _declareWar = new DeclareWarView(frame, session, OnWarDeclared);
            _tribute = new TributeView(frame, session, OnTributePeace);
            _cityUnits = new CityUnitsView(frame, session, RefreshMarchTarget, units => _disband.Open(units));
            _disband = new DisbandView(frame, session, OnDisbanded);
            _battle = new BattleView(frame, session, OnRetreated);
            _battleNews = new BattleNewsView(frame, session);
            _gameOver = new GameOverView(frame, session, OpenMenu);
            _newGame = new NewGameView(frame, session, startNewGame);
            _mainMenu = new MainMenuView(frame, session, _newGame.Open, OnMenuClosed);
            _windows = new WindowBase[]
            {
                _newGame, _mainMenu, _gameOver, _resourceDetail, _resourceWindow, _tax, _product, _upgrade, _survey, _closeFacility, _declareWar, _tribute, _disband, _battle, _cityUnits, _builder,
                _military, _stock, _factoryType, _factories, _market, _energy, _treasury, _rebellions, _surrender, _countryPanel, _provincePanel, _foreignPanel
            };
            _cityWindows = new WindowBase[] { _tax, _product, _upgrade, _survey, _closeFacility, _declareWar, _tribute, _disband, _battle, _cityUnits, _builder, _countryPanel };

            _safeTopBar = UiBuilder.Box(root, "gw-safe-top");
            _safeBottomBar = UiBuilder.Box(root, "gw-safe-bottom");

            UiBuilder.Passive(root, "gw-grain");
            ApplySafeArea();

            _labels.RefreshAlarms(cameraController.Center, cameraController.Zoom);
            RefreshUnits();
            UpdateMapLayers();
            cameraController.Changed = false;
        }

        public int SelectedProvince { get; private set; } = MapHitTest.NotFound;

        // Ekran koordinatının altında dokunulabilir bir arayüz parçası var mı?
        public bool IsOverUi(Vector2 screenPoint)
        {
            Vector2 panelPoint = RuntimePanelUtils.ScreenToPanel(_panel, new Vector2(screenPoint.x, Screen.height - screenPoint.y));
            return _panel.Pick(panelPoint) != null;
        }

        public void SelectProvince(int province)
        {
            Select(province, NoSlot);
        }

        // Uzak görünümde yabancı ülkelerin yalnızca adı yazar: ilk dokunuş ülkeyi, aynı ülkeye ikinci dokunuş altındaki şehri açar.
        // Yakında ve oyuncunun toprağında ilk dokunuş şehri açar.
        public void TapProvince(int province)
        {
            if (province == MapHitTest.NotFound || _session.IsOwnProvince(province) || !MapLabelsView.IsCountryView(_camera.Zoom))
            {
                SelectProvince(province);
            }
            else if (_session.ProvinceOwner[province] != _selectedCountry)
            {
                SelectCountry(province);
            }
            else
            {
                // Şehir adlarının göründüğü yakınlığa gelinir; komşu şehirler artık tek dokunuşla açılır.
                SelectProvince(province);
                FocusOn(province, CityPanelHeight(province), MapLabelsView.CityViewZoom);
            }
        }

        // Birlik seçiliyken haritaya dokunmak şehir panelini açmaz, birliklerin gideceği şehri seçer.
        // Gidilemeyen yere veya denize dokunmak çizilmiş hedeften vazgeçmektir; uyarı yazılmaz.
        // Vazgeçilecek hedef de yoksa dokunuş olağan işini yapar: birlik tablosu kapanır, dokunulan ülke veya şehir seçilir.
        // Yürüyen grubun ve açık tablonun kendi kutusu hedef sayılmaz. Birliklerin durduğu şehre yeniden dokunmak şehri açar.
        public bool TryPickMarchTarget(Vector2 worldPoint)
        {
            if (!_cityUnits.HasSelection)
            {
                return false;
            }

            MapToken token;
            bool onToken = _labels.TryTokenAt(worldPoint, _camera.Zoom, out token);
            if (onToken && (token.March != null || _cityUnits.IsOpenFor(token.City, null)))
            {
                return false;
            }

            int city = onToken ? token.City : MapHitTest.FindProvince(_session.Map, worldPoint.x, worldPoint.y);

            if (city != MapHitTest.NotFound && _cityUnits.IsOpenFor(city, null))
            {
                SelectProvince(city);
                return true;
            }

            bool hadTarget = _marchTarget != MapHitTest.NotFound;
            _marchTarget = city;
            RefreshMarchTarget();
            return hadTarget || _marchTarget != MapHitTest.NotFound;
        }

        // Seçim, gün veya hedef değişince yol yeniden hesaplanır; ok ve balon ona göre çizilir.
        private void RefreshMarchTarget()
        {
            MarchPlan plan = _marchTarget != MapHitTest.NotFound && _cityUnits.HasSelection
                ? _session.PlanMarch(_cityUnits.Selection(), _marchTarget)
                : null;
            if (plan == null || plan.Block != MarchBlock.None)
            {
                _marchTarget = MapHitTest.NotFound;
                _marchLines.HidePlan();
                _marchPopup.Hide();
                return;
            }

            _marchLines.ShowPlan(plan);
            _marchPopup.Show(plan, _marchTarget);
            _marchPopup.UpdatePosition(_camera.Center, _camera.Zoom, CityUnitsView.CoveredWidth);
            Debug.Log("GeoWarUi march target city=" + _marchTarget + " km=" + plan.Km + " days=" + plan.Days);
        }

        private void SendMarch()
        {
            if (!_session.StartMarch(_cityUnits.Selection(), _marchTarget))
            {
                RefreshMarchTarget();
                return;
            }

            Debug.Log("GeoWarUi march start city=" + _marchTarget + " marches=" + _session.Marches.Count);
            _cityUnits.Close();
            RefreshUnits();
        }

        // Nüfus, stok, haritadaki kutular ve iki birlik listesi birlikte değişir.
        private void OnDisbanded()
        {
            _cityUnits.Refresh();
            RefreshMarchTarget();
            if (_military.IsOpen)
            {
                _military.RebuildAll();
            }

            _provincePanel.Refresh();
            _hud.Refresh();
            RefreshUnits();
        }

        private void RefreshUnits()
        {
            _labels.RefreshUnits(_camera.Center, _camera.Zoom);
            _deposits.Refresh(_camera.Center, _camera.Zoom);
            _marchLines.Refresh();
        }

        private void OnMapViewChanged()
        {
            _mapView.ShowTerrain(_mapViews.Active != MapViewButtons.Economy && _mapViews.Active != MapViewButtons.Resources);
            _deposits.SetOn(_mapViews.Active == MapViewButtons.Resources, _camera.Center, _camera.Zoom);
            bool isEconomy = _mapViews.Active == MapViewButtons.Economy;
            if (isEconomy)
            {
                _economyColors.Refresh();
            }

            _mapView.ShowCountryColors(isEconomy ? _economyColors.Colors : null);
        }

        // Sıralama görünümü açıkken gün bitince çağrılır; sıra değişmediyse harita yeniden boyanmaz.
        private void RefreshMapViewColors()
        {
            if (_mapViews.Active == MapViewButtons.Economy && _economyColors.Refresh())
            {
                _mapView.ShowCountryColors(_economyColors.Colors);
            }
        }

        // Otomatik test görünümü düğmesiz açar.
        public void ToggleMapView(string key)
        {
            _mapViews.Toggle(key);
        }

        // Kamera oynayınca haritanın üstündeki her şey onunla kayar.
        private void UpdateMapLayers()
        {
            _mapView.SetZoom(_camera.Zoom);
            _labels.UpdatePositions(_camera.Center, _camera.Zoom);
            _deposits.UpdatePositions(_camera.Center, _camera.Zoom);
            _marchLines.UpdateView(_camera.Center, _camera.Zoom);
            _marchPopup.UpdatePosition(_camera.Center, _camera.Zoom, CityUnitsView.CoveredWidth);
        }

        // Teslimiyet ekranı açıkken haritaya dokunmak yalnızca şehir seçer.
        public bool TryPickSurrenderCity(Vector2 worldPoint)
        {
            if (!_surrender.IsOpen)
            {
                return false;
            }

            _surrender.Toggle(MapHitTest.FindProvince(_session.Map, worldPoint.x, worldPoint.y));
            return true;
        }

        // Haritadaki birlik kutusuna dokunulduysa o birlikleri solda listeler; aynı kutuya tekrar dokununca kapatır.
        // Savaş işareti savaşın penceresini, düşman birliği kutusu şehrin panelini açar.
        public bool TryOpenTokenAt(Vector2 worldPoint)
        {
            MapToken token;
            if (!_labels.TryTokenAt(worldPoint, _camera.Zoom, out token))
            {
                return false;
            }

            if (token.Kind == MapTokenKind.Enemy)
            {
                SelectProvince(token.City);
                return true;
            }

            bool wasOpen = token.Kind != MapTokenKind.Battle && _cityUnits.IsOpenFor(token.City, token.March);
            ClearSelection();
            if (token.Kind == MapTokenKind.Battle)
            {
                _battle.Open(token.City);
            }
            else if (!wasOpen)
            {
                _cityUnits.Open(token.City, token.March);
                ShowRightOfUnits(worldPoint.x);
            }
            else if (token.March == null)
            {
                SelectProvince(token.City);
            }

            return true;
        }

        // Tablonun altında kalacak birlikler haritanın sağda açık kalan kısmına kayar.
        private void ShowRightOfUnits(float unitsX)
        {
            float halfView = MapLayout.ViewWidth * 0.5f;
            float freeCenter = (CityUnitsView.CoveredWidth + MapLayout.ViewWidth) * 0.5f;
            float screenX = halfView + (unitsX - _camera.Center.x) * _camera.Zoom;
            if (screenX < CityUnitsView.CoveredWidth + MapLabelsView.UnitTouchHalfWidth)
            {
                _camera.AnimateTo(new Vector2(unitsX + (halfView - freeCenter) / _camera.Zoom, _camera.Center.y), _camera.Zoom);
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool IsBuilderOpen
        {
            get { return _builder.IsOpen; }
        }

        public int OpenResourceCell
        {
            get { return _resourceWindow.OpenCell; }
        }

        // Tasarım koordinatında ekranda ne varsa ona basar: düğme, dokunuşu tutan panel veya harita.
        public string DebugTap(float x, float y)
        {
            VisualElement picked = _panel.Pick(new Vector2(x, y));
            if (picked == null)
            {
                float scale = MapLayout.UiScale;
                _camera.DebugTap(new Vector2(x * scale, Screen.height - y * scale));
                return "map";
            }

            for (VisualElement element = picked; element != null; element = element.parent)
            {
                var button = element as MetalPanel;
                if (button != null && button.ClickAction != null)
                {
                    button.ClickAction();
                    return "button";
                }
            }

            return "blocked by " + picked.GetType().Name + " " + string.Join(".", picked.GetClasses());
        }

        public string DebugTapText(string text)
        {
            foreach (Label label in _panel.visualTree.Query<Label>().ToList())
            {
                if (IsShown(label) && label.text != null && label.text.Contains(text))
                {
                    Rect area = label.worldBound;
                    return DebugTap(area.center.x, area.center.y) + " at " + area.center.x + "," + area.center.y;
                }
            }

            return "not found";
        }

        public string DebugLabels(bool overflowOnly)
        {
            var items = new System.Text.StringBuilder("[");
            bool first = true;
            foreach (Label label in _panel.visualTree.Query<Label>().ToList())
            {
                if (string.IsNullOrEmpty(label.text) || !IsShown(label))
                {
                    continue;
                }

                Rect area = label.worldBound;
                Vector2 measured = label.MeasureTextSize(label.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
                bool overflow = measured.x > area.width + 1f && label.resolvedStyle.whiteSpace == WhiteSpace.NoWrap;
                if (overflowOnly && !overflow)
                {
                    continue;
                }

                var json = new JsonText();
                json.Add("text", label.text);
                json.Add("x", area.x);
                json.Add("y", area.y);
                json.Add("w", area.width);
                json.Add("h", area.height);
                json.Add("overflow", overflow);
                items.Append(first ? "" : ",").Append(json.Close());
                first = false;
            }

            return items.Append(']').ToString();
        }

        private static bool IsShown(VisualElement element)
        {
            for (VisualElement current = element; current != null; current = current.parent)
            {
                if (current.resolvedStyle.display == DisplayStyle.None || current.resolvedStyle.visibility == Visibility.Hidden)
                {
                    return false;
                }
            }

            return true;
        }
#endif

        // Otomatik test bu ekranı açıp görüntüsünü alır.
        public void OpenBuilderForSelected()
        {
            if (SelectedProvince != MapHitTest.NotFound && _session.IsOwnProvince(SelectedProvince))
            {
                OpenBuilder(SelectedProvince);
            }
        }

        // Otomatik test bu ekranı açıp görüntüsünü alır.
        public void OpenTaxForSelected()
        {
            if (SelectedProvince != MapHitTest.NotFound && _session.IsOwnProvince(SelectedProvince))
            {
                OpenTax(SelectedProvince);
            }
        }

        // Otomatik test bu ekranı açıp görüntüsünü alır.
        public void OpenCountryForSelected()
        {
            OpenCountry();
        }

        // Otomatik test bu ekranı açıp görüntüsünü alır.
        public void OpenResourceDetail(int cell)
        {
            if (_resourceWindow.OpenCell != cell)
            {
                ToggleResource(cell);
            }

            _resourceWindow.ShowDetail(_session.Bar.Items[cell]);
        }

        public void OnDayFinished()
        {
            if (_session.TakeOwnersChange())
            {
                OnOwnersChanged();
            }

            _mapView.RefreshUnrest();
            RefreshDams();
            RefreshMapViewColors();
            _hud.Refresh();
            foreach (WindowBase window in _windows)
            {
                window.Refresh();
            }

            RefreshMarchTarget();
            _labels.RefreshAlarms(_camera.Center, _camera.Zoom);
            RefreshUnits();
            _battleNews.Show(_session.TakeBattleNews());
            ShowFalls();
            if (!_session.IsPlayerFallen)
            {
                ShowRebellionNews();
            }

            _eventFeed.Refresh();
        }

        private void RefreshDams()
        {
            if (_session.RefreshDams())
            {
                _mapView.ShowDams(_session.DamPoints, _session.IsDamBuilt);
            }
        }

        // Yeni oyun kurulmadan önce çağrılır: paneli ve üstündeki bütün ekranları siler.
        public void Remove()
        {
            _documentObject.SetActive(false);
            Object.Destroy(_documentObject);
            Object.Destroy(_panelSettings);
        }

        // Alt şeritteki Seçenekler düğmesi ana menüyü açar, menü açıkken kapatır.
        private void ToggleMenu()
        {
            if (_mainMenu.IsOpen)
            {
                CloseScreens();
            }
            else
            {
                OpenMenu();
            }
        }

        // Menü açıkken oyun durur; kapanınca önceki hızla devam eder.
        public void OpenMenu()
        {
            CloseScreens();
            _speedBeforeMenu = _session.Speed;
            _session.SetSpeed(0);
            _hud.RefreshSpeed();
            _mainMenu.Open();
            _hud.SetActiveDock(HudView.DockOptions);
        }

        private void OnMenuClosed()
        {
            _hud.SetActiveDock(HudView.NoDock);
            if (_speedBeforeMenu > 0 && _session.Speed == 0)
            {
                _session.SetSpeed(_speedBeforeMenu);
                _hud.RefreshSpeed();
            }

            _speedBeforeMenu = 0;
        }

        // Başka ülkenin düşmesi kısa haberdir; oyuncununki oyunu bitirir.
        private void ShowFalls()
        {
            foreach (CountryFall fall in _session.TakeFallNews())
            {
                if (fall.Country != _session.Player)
                {
                    _battleNews.ShowFall(fall);
                    continue;
                }

                ClearSelection();
                CloseScreens();
                _hud.RefreshSpeed();
                _gameOver.Open(fall);
            }
        }

        private void OnRetreated()
        {
            RefreshUnits();
            _battleNews.Show(_session.TakeBattleNews());
        }

        // Pencere yalnızca dalganın ilk isyanında kendiliğinden açılır ve oyunu durdurur. Sonraki isyanlar düğmedeki sayıyı,
        // şehir kayıpları haritayı değiştirir. Pencere zaten açıksa yeni kayıp hemen yazılır.
        private void ShowRebellionNews()
        {
            if (_session.TakeRebellionAlert() || (_rebellions.IsOpen && _session.HasUnreadLosses))
            {
                OpenRebellions();
            }
        }

        private void OpenRebellions()
        {
            if (!_rebellions.IsOpen)
            {
                CloseScreens();
                _speedBeforeRebellions = _session.Speed;
                _session.SetSpeed(0);
                _hud.RefreshSpeed();
            }

            _rebellions.Open(_session.TakeLostCities());
        }

        // Otomatik test pencereyi kapatıp haritanın görüntüsünü alır.
        public void CloseRebellions()
        {
            _rebellions.Close();
        }

        private void ToggleRebellions()
        {
            if (_rebellions.IsOpen)
            {
                _rebellions.Close();
            }
            else
            {
                OpenRebellions();
            }
        }

        private void OnRebellionsClosed()
        {
            if (_speedBeforeRebellions > 0 && _session.Speed == 0)
            {
                _session.SetSpeed(_speedBeforeRebellions);
                _hud.RefreshSpeed();
            }

            _speedBeforeRebellions = 0;
            _hud.Refresh();
        }

        private void OnRebellionAnswered()
        {
            _mapView.RefreshUnrest();
            _hud.Refresh();
            _provincePanel.Refresh();
            _labels.RefreshAlarms(_camera.Center, _camera.Zoom);
        }

        // Şehir el değiştirdi: harita yeniden boyanır; seçili şehir el değiştirdiyse paneli de değişir, seçili ülkenin şehri kalmadıysa paneli kapanır.
        private void OnOwnersChanged()
        {
            _mapView.RefreshOwners();
            _labels.RefreshOwners(_camera.Center, _camera.Zoom);
            _deposits.Refresh(_camera.Center, _camera.Zoom);
            if (SelectedProvince != MapHitTest.NotFound && _selectedOwner != _session.ProvinceOwner[SelectedProvince])
            {
                Select(SelectedProvince, NoSlot);
            }
            else if (_selectedCountry != WorldState.NoCountry && CountryReport.CityCount(_session.World, _selectedCountry) == 0)
            {
                ClearSelection();
            }
        }

        // Alt şeritteki düğme ekranı açar; aynı düğme kapatır, diğeri o ekrana geçer.
        public void ToggleStock()
        {
            bool wasOpen = _stock.IsOpen;
            CloseScreens();
            if (!wasOpen)
            {
                _stock.Open();
                _hud.SetActiveDock(HudView.DockStock);
            }
        }

        public void ToggleFactories()
        {
            bool wasOpen = _factories.IsOpen;
            CloseScreens();
            if (!wasOpen)
            {
                _factories.Open();
                _hud.SetActiveDock(HudView.DockFactories);
            }
        }

        // Eksik kaynağı satın almak için Pazar'ı o kaynağın teklifleriyle açar.
        private void OpenOffers(int resource)
        {
            CloseScreens();
            _market.OpenOffers(resource);
            _hud.SetActiveDock(HudView.DockMarket);
        }

        // Haritada tesisin şehrine gider ve tesisi seçer. Teslimiyet seçimi sürüyorsa ondan vazgeçilir.
        private void OpenFacility(int slot)
        {
            CloseScreens();
            _surrender.Close();
            Select(_session.World.FacilityCity[slot], slot);
        }

        public void ToggleMarket()
        {
            bool wasOpen = _market.IsOpen;
            CloseScreens();
            if (!wasOpen)
            {
                _market.Open();
                _hud.SetActiveDock(HudView.DockMarket);
            }
        }

        public void ToggleEnergy()
        {
            bool wasOpen = _energy.IsOpen;
            CloseScreens();
            if (!wasOpen)
            {
                _energy.Open();
                _hud.SetActiveDock(HudView.DockEnergy);
            }
        }

        public void ToggleMilitary()
        {
            bool wasOpen = _military.IsOpen;
            CloseScreens();
            if (!wasOpen)
            {
                _military.Open();
                _hud.SetActiveDock(HudView.DockMilitary);
            }
        }

        // Kurulan birlikler haritaya dönünce hemen görünür.
        private void OnMilitaryClosed()
        {
            _disband.Close();
            _hud.SetActiveDock(HudView.NoDock);
            RefreshUnits();
        }

        // Üst bardaki Hazine: ülkenin vergi oranı ve şehirlerin vergisi. Aynı yere dokunmak kapatır.
        public void ToggleTreasury()
        {
            bool wasOpen = _treasury.IsOpen;
            CloseScreens();
            if (!wasOpen)
            {
                _treasury.Open();
            }
        }

        // Kaynak penceresindeki önerinin düğmesi: docs/TECH_PLAN.md 3.3.1.
        private void OnAdvice(int resource, Advice advice)
        {
            switch (advice.Kind)
            {
                case AdviceKind.Energy:
                    if (!_energy.IsOpen)
                    {
                        ToggleEnergy();
                    }

                    break;
                case AdviceKind.Stopped:
                    _resourceDetail.Open(advice.Missing);
                    break;
                case AdviceKind.Upgrade:
                    OpenFacility(advice.Slot);
                    break;
                case AdviceKind.Build:
                    CloseScreens();
                    Select(advice.City, NoSlot);
                    _builder.Open(advice.City, advice.Building, advice.Recipe);
                    break;
                default:
                    OpenOffers(resource);
                    break;
            }
        }

        // Şehir ve ülke paneli açık kalır; ekran kapanınca altından çıkar.
        private void CloseScreens()
        {
            foreach (WindowBase window in _windows)
            {
                if (window.Kind != WindowKind.Panel)
                {
                    window.Close();
                }
            }
        }

        // Telefonun geri hareketi: yalnızca en üstte açık olanı kapatır. Haritada açık bir şey yoksa oyundan çıkmaz.
        public void GoBack()
        {
            WindowBase top = System.Array.Find(_windows, window => window.IsOpen);
            if (_marchTarget != MapHitTest.NotFound)
            {
                _marchTarget = MapHitTest.NotFound;
                RefreshMarchTarget();
            }
            else if (top != null)
            {
                top.GoBack();
            }

            Debug.Log("GeoWarUi back");
        }

        // Aynı kutuya tekrar dokununca pencere kapanır, başka kutuya dokununca o kutuya geçer.
        public void ToggleResource(int cell)
        {
            if (_resourceWindow.OpenCell == cell)
            {
                _resourceWindow.Close();
                return;
            }

            // Tesis Kur açık kalır: malzemeye bakılıp kuruluma dönülür.
            foreach (WindowBase window in _windows)
            {
                if (window.Kind != WindowKind.Panel && window != _builder)
                {
                    window.Close();
                }
            }

            _resourceWindow.Open(cell);
            _hud.SetOpenCell(cell);
        }

        public void OnFrame()
        {
            if (Screen.width != _screenWidth || Screen.height != _screenHeight)
            {
                OnScreenChanged();
            }

            _hud.SetDayProgress(_session.DayProgress);
            _eventFeed.SetCovered(_cityUnits.IsOpen);

            // deltaTime uzun karede sınırlıdır; arka plandan dönünce satırlar görülmeden silinmez.
            _eventFeed.Tick(Time.deltaTime);
            OpenTappedCountry();

            if (_marchLines.Advance(_camera.Zoom))
            {
                _labels.MoveMarches(_camera.Center, _camera.Zoom);
            }

            if (_camera.Changed)
            {
                _camera.Changed = false;
                UpdateMapLayers();
            }
        }

        // Pencere boyutu oyun sırasında değişirse ölçek, boşluklar ve kamera yeniden hesaplanır.
        private void OnScreenChanged()
        {
            _panelSettings.match = MapLayout.PanelMatch;
            ApplySafeArea();
            _mapView.ApplyLineScale();
            _camera.OnScreenChanged();
        }

        private void ApplySafeArea()
        {
            _screenWidth = Screen.width;
            _screenHeight = Screen.height;
            _safeTop = (Screen.height - Screen.safeArea.yMax) / MapLayout.UiScale;
            _safeBottom = Screen.safeArea.yMin / MapLayout.UiScale;
            _frame.style.top = _safeTop;
            _frame.style.bottom = _safeBottom;
            _safeTopBar.style.height = _safeTop;
            _safeBottomBar.style.height = _safeBottom;
        }

        private void Select(int province, int preferredSlot)
        {
            SelectedProvince = province;
            _selectedCountry = WorldState.NoCountry;
            _tappedProvince = MapHitTest.NotFound;
            _mapView.Select(province);
            _labels.SelectProvince(province);
            foreach (WindowBase window in _cityWindows)
            {
                window.Close();
            }

            bool hasSelection = province != MapHitTest.NotFound;

            if (!hasSelection)
            {
                _provincePanel.Close();
                _foreignPanel.Close();
                _labels.UpdatePositions(_camera.Center, _camera.Zoom);
                _deposits.UpdatePositions(_camera.Center, _camera.Zoom);
                return;
            }

            _selectedOwner = _session.ProvinceOwner[province];
            bool isOwn = _session.IsOwnProvince(province);
            if (isOwn)
            {
                _foreignPanel.Close();
                _provincePanel.Open(province, preferredSlot);
            }
            else
            {
                _provincePanel.Close();
                _foreignPanel.Open(province);
            }

            FocusOn(province, CityPanelHeight(province));
        }

        private float CityPanelHeight(int province)
        {
            return _session.IsOwnProvince(province) ? ProvincePanelHeight : ForeignPanelHeight;
        }

        private void ClearSelection()
        {
            Select(MapHitTest.NotFound, NoSlot);
        }

        // Şehir seçilmeden ülke seçilir. Çerçevesi hemen çizilir; panel ve kamera ikinci dokunuşu bekler,
        // yoksa harita kayar ve ikinci dokunuş başka şehre veya panelin düğmesine gelir.
        private void SelectCountry(int province)
        {
            ClearSelection();
            _selectedCountry = _session.ProvinceOwner[province];
            _mapView.SelectCountry(_selectedCountry);
            _tappedProvince = province;
            _tappedCenter = _camera.Center;
            _countryOpenTime = Time.unscaledTime + SecondTapSeconds;
        }

        // İkinci dokunuş gelmediyse ülkenin paneli açılır; yakınlık değişmez, dokunulan yer panelin üstünde kalır.
        private void OpenTappedCountry()
        {
            if (_tappedProvince == MapHitTest.NotFound || Time.unscaledTime < _countryOpenTime || _camera.IsTapStarted)
            {
                return;
            }

            int province = _tappedProvince;
            _tappedProvince = MapHitTest.NotFound;
            ShowCountryPanel(_selectedCountry);

            // Oyuncu bu arada haritayı kaydırdıysa kamera geri çekilmez.
            if (_camera.Center == _tappedCenter)
            {
                FocusOn(province, CountryPanelHeight, _camera.Zoom);
            }
        }

        private void ShowCountryPanel(int country)
        {
            _countryPanel.Open(country, SelectedProvince != MapHitTest.NotFound);
        }

        // Ülke paneli şehir panelinin üstünde açılır; geri oku yine o şehre döner, kapatma düğmesi haritaya.
        private void OpenCountry()
        {
            if (SelectedProvince == MapHitTest.NotFound)
            {
                return;
            }

            ShowCountryPanel(_session.ProvinceOwner[SelectedProvince]);
            FocusOn(SelectedProvince, CountryPanelHeight);
        }

        private void FocusOnSelected()
        {
            if (SelectedProvince != MapHitTest.NotFound)
            {
                FocusOn(SelectedProvince, CityPanelHeight(SelectedProvince));
            }
        }

        // Seçilen ili haritanın panelin üstünde kalan kısmının ortasına getirir.
        private void FocusOn(int province, float panelHeight)
        {
            FocusOn(province, panelHeight, Mathf.Max(_camera.Zoom, MinFocusZoom));
        }

        private void FocusOn(int province, float panelHeight, float zoom)
        {
            Focus(_session.CityPoint(province), panelHeight, zoom);
        }

        private void Focus(Vector2 world, float panelHeight, float zoom)
        {
            float focusY = _safeTop + (HeaderHeight + VisibleBottom(panelHeight)) * 0.5f;
            _camera.AnimateTo(MapCameraController.CenterFor(world, zoom, focusY), zoom);
        }

        // Haritanın panelin üstünde kalan kısmının alt kenarı, çerçevenin üstünden ölçülür.
        private float VisibleBottom(float panelHeight)
        {
            return MapLayout.ViewHeight - _safeTop - _safeBottom - DockHeight - panelHeight;
        }

        private void OpenBuilder(int city)
        {
            _builder.Open(city);
        }

        private void OpenTax(int city)
        {
            _tax.Open(city);
        }

        private void OpenProduct(int slot)
        {
            _product.Open(slot);
        }

        private void OpenUpgrade(int slot)
        {
            _upgrade.Open(slot);
        }

        private void OpenSurvey(int city)
        {
            _survey.Open(city);
        }

        private void OpenClose(int slot)
        {
            _closeFacility.Open(slot);
        }

        private void OpenDeclareWar(int country)
        {
            _declareWar.Open(country);
        }

        // Ülke paneli savaş durumuyla yeniden kurulur; haritadaki sınır, ad ve alttaki şehir paneli de değişir.
        private void OnWarDeclared(int country)
        {
            _mapView.RefreshWarBorders();
            _labels.RefreshRelation(country);
            RefreshUnits();
            _foreignPanel.ShowRelation();
            ShowCountryPanel(country);
        }

        // Savaşta alınan şehirler zaten oyuncunundur; ilişki, sınır ve adlar yenilenir.
        private void OnTributePeace(int country)
        {
            OnWarDeclared(country);
            _hud.Refresh();
            _battleNews.ShowTribute(country);
        }

        // Seçim ekranı oyunu durdurur ve haritayı o ülkeye götürür.
        private void OpenSurrender(int country)
        {
            if (!_session.CanDemandSurrender(country))
            {
                return;
            }

            CloseScreens();
            ClearSelection();
            _speedBeforeSurrender = _session.Speed;
            _session.SetSpeed(0);
            _hud.RefreshSpeed();
            _selectedCountry = country;
            _surrender.Open(country);
            FitCities(_surrender.Offered, SurrenderPanelHeight);
        }

        private void ShowSurrenderSelection()
        {
            _mapView.ShowOffer(_selectedCountry, _surrender.Offered, _surrender.Selected);
            _labels.ShowOffer(_selectedCountry, _surrender.Offered);
            _labels.UpdatePositions(_camera.Center, _camera.Zoom);
        }

        private void OnSurrenderClosed()
        {
            _mapView.HideOffer();
            _labels.HideOffer();
            ClearSelection();
            if (_speedBeforeSurrender > 0 && _session.Speed == 0)
            {
                _session.SetSpeed(_speedBeforeSurrender);
                _hud.RefreshSpeed();
            }

            _speedBeforeSurrender = 0;
        }

        private void ReturnToCountry(int country)
        {
            _selectedCountry = country;
            _mapView.SelectCountry(country);
            ShowCountryPanel(country);
        }

        // Ülkenin tamamı alındıysa haberi düşen ülkeler yazar.
        private void OnSurrenderSigned(int country, int cities)
        {
            if (_session.TakeOwnersChange())
            {
                OnOwnersChanged();
            }

            _labels.RefreshRelation(country);
            _hud.Refresh();
            RefreshUnits();
            if (CountryReport.CityCount(_session.World, country) > 0)
            {
                _battleNews.ShowSurrender(country, cities);
            }

            ShowFalls();
            _eventFeed.Refresh();
        }

        // Verilen şehirlerin hepsini haritanın panelin üstünde kalan kısmına sığdırır.
        private void FitCities(bool[] cities, float panelHeight)
        {
            MapData map = _session.Map;
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            for (int city = 0; city < cities.Length; city++)
            {
                if (cities[city])
                {
                    minX = Mathf.Min(minX, map.MinX[city]);
                    minY = Mathf.Min(minY, map.MinY[city]);
                    maxX = Mathf.Max(maxX, map.MaxX[city]);
                    maxY = Mathf.Max(maxY, map.MaxY[city]);
                }
            }

            float height = VisibleBottom(panelHeight) - HeaderHeight;
            float zoom = FitShare * Mathf.Min(MapLayout.ViewWidth / (maxX - minX), height / (maxY - minY));
            zoom = Mathf.Clamp(zoom, MapLayout.MinZoom, MapLayout.MaxZoom);
            Focus(new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f), panelHeight, zoom);
        }

        private void OnFacilityChanged()
        {
            _provincePanel.Refresh();
            _factories.Refresh();
            _factoryType.Refresh();
            OnStateChanged();
        }

        private void OnStateChanged()
        {
            _hud.Refresh();
        }

        // Kutular yeniden dizilir: boşalan slot seçili kalır ve sona geçer.
        private void OnFacilityClosed(int slot)
        {
            _provincePanel.ShowSlot(slot);
            OnStateChanged();
        }

        private void OnFacilityBuilt(int slot)
        {
            _provincePanel.ShowSlot(slot);
        }

        private void FitCountry()
        {
            Vector2 world = MapLayout.ToWorld(MapLayout.CountryCenterLon, MapLayout.CountryCenterLat);
            _camera.AnimateTo(MapCameraController.CenterFor(world, MapLayout.StartZoom, MapLayout.OpenFocusY), MapLayout.StartZoom);
        }
    }
}
