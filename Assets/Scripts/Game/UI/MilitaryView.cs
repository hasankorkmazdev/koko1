using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Askeri ekranı: birlikler ve birlik şemaları kare kartlarla durur, ilk kart yenisini açar. Kurallar docs/MILITARY.md dosyasındadır.
    // Birlikler kara, hava ve deniz diye ayrılır. Birlik kurmak için gereken ekipman henüz üretilmediğinden hepsi boştur.
    public sealed class MilitaryView
    {
        private const int UnitsTab = 0;
        private const int TemplatesTab = 1;
        private const int CardsPerRow = 3;
        private const float CardGap = 6f;
        private const float TabGap = 4f;
        private const float StrokeAdd = 2f;
        private const float StrokeScore = 2f;
        private const float DisabledOpacity = 0.5f;

        private static readonly string[] TabNames = { "Birlikler", "Şemalar" };
        private static readonly Color CardTop = UiColors.Hex("#25241A");
        private static readonly Color Muted = UiColors.Hex("#B5AE92");

        private readonly GameSession _session;
        private readonly Action _closed;
        private readonly ScreenFrame _screen;
        private readonly TemplateEditorView _editor;
        private readonly MetalPanel[] _tabButtons = new MetalPanel[TabNames.Length];
        private readonly Label[] _tabLabels = new Label[TabNames.Length];
        private readonly ScrollView[] _pages = new ScrollView[TabNames.Length];
        private readonly List<VisualElement> _cards = new List<VisualElement>();

        private readonly VisualElement _branchRow;
        private readonly MetalPanel[] _branchButtons;
        private readonly Label[] _branchLabels;
        private MetalPanel _newUnitCard;
        private Label _unitNote;

        private int _tab = TemplatesTab;
        private int _shownCities;

        public bool IsOpen { get; private set; }

        public MilitaryView(VisualElement frame, GameSession session, Action closed)
        {
            _session = session;
            _closed = closed;
            _screen = new ScreenFrame(frame, session, "ASKERİ", Close);

            VisualElement tabs = UiBuilder.Passive(_screen.Root, "gw-builder-tabs");
            _branchRow = UiBuilder.Passive(_screen.Root, "gw-unit-branches");
            _branchButtons = new MetalPanel[session.Ui.UnitBranches.Count];
            _branchLabels = new Label[_branchButtons.Length];
            for (int i = 0; i < TabNames.Length; i++)
            {
                int tab = i;
                MetalPanel button = new MetalPanel().WithClick(() => ShowTab(tab));
                button.AddToClassList("gw-builder-tab");
                button.style.marginLeft = i == 0 ? 0f : TabGap;
                tabs.Add(button);
                _tabButtons[i] = button;
                _tabLabels[i] = UiBuilder.Text(button, TabNames[i], "gw-f-600");
                _pages[i] = UiBuilder.VerticalScroll(_screen.Root, "gw-unit-scroll");
            }

            BuildBranches();
            BuildUnitsPage(_pages[UnitsTab].contentContainer);
            ShowBranch(0);
            _editor = new TemplateEditorView(frame, session, RebuildTemplates);
        }

        public void Open()
        {
            IsOpen = true;
            _screen.SetVisible(true);
            RebuildTemplates();
            ShowTab(_tab);
            Debug.Log("GeoWarUi military open templates=" + _session.Templates.Count);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _editor.Close();
            IsOpen = false;
            _screen.SetVisible(false);
            _closed();
        }

        // Geri hareketi önce şema ekranını kapatır.
        public void GoBack()
        {
            if (!_editor.GoBack())
            {
                Close();
            }
        }

        // Gün bitince çağrılır; garnizon kartındaki şehir sayısı dışında değişen bir şey yoktur.
        public void Refresh()
        {
            if (IsOpen && _shownCities != _session.PlayerCityCount)
            {
                RebuildTemplates();
            }
        }

        private void ShowTab(int tab)
        {
            _tab = tab;
            for (int i = 0; i < _pages.Length; i++)
            {
                ScreenFrame.StyleChoice(_tabButtons[i], _tabLabels[i], i == tab);
                _pages[i].style.display = i == tab ? DisplayStyle.Flex : DisplayStyle.None;
            }

            _branchRow.style.display = tab == UnitsTab ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void BuildBranches()
        {
            for (int i = 0; i < _branchButtons.Length; i++)
            {
                int branch = i;
                MetalPanel button = new MetalPanel().WithGradient(UiColors.Well, UiColors.Well).WithClick(() => ShowBranch(branch));
                button.AddToClassList("gw-unit-branch");
                button.style.marginLeft = i == 0 ? 0f : TabGap;
                _branchRow.Add(button);
                _branchButtons[i] = button;
                _branchLabels[i] = UiBuilder.Text(button, _session.Ui.UnitBranches[i].Name, "gw-f-600");
            }
        }

        private void ShowBranch(int branch)
        {
            for (int i = 0; i < _branchButtons.Length; i++)
            {
                _branchButtons[i].EnableInClassList("gw-unit-branch-active", i == branch);
                _branchLabels[i].style.color = i == branch ? UiColors.Gold : UiColors.Text;
                _branchLabels[i].style.opacity = i == branch || _session.Ui.UnitBranches[i].IsReady ? 1f : DisabledOpacity;
            }

            UnitBranchViewData view = _session.Ui.UnitBranches[branch];
            _newUnitCard.parent.style.display = view.IsReady ? DisplayStyle.Flex : DisplayStyle.None;
            _unitNote.text = view.Note;
        }

        private void BuildUnitsPage(VisualElement page)
        {
            _newUnitCard = AddCard("Birlik kur", null);
            _newUnitCard.style.opacity = DisabledOpacity;
            LayCards(page, _cards);
            _unitNote = UiBuilder.Text(page, "", "gw-info-text", "gw-muted", "gw-unit-note");
        }

        private void RebuildTemplates()
        {
            _shownCities = _session.PlayerCityCount;
            _screen.Subtitle.text = _session.Templates.Count + " şema";

            VisualElement page = _pages[TemplatesTab].contentContainer;
            page.Clear();
            AddCard("Yeni şema", () => _editor.Open(TemplateEditorView.NewTemplate));
            for (int i = 0; i < _session.Templates.Count; i++)
            {
                AddTemplateCard(i);
            }

            LayCards(page, _cards);
        }

        private MetalPanel AddCard(string title, Action click)
        {
            MetalPanel card = NewCard(click);
            var icon = new IconElement(_session.Icons.Get("plus"), UiColors.Gold, StrokeAdd);
            icon.AddToClassList("gw-unit-card-plus");
            card.Add(icon);
            UiBuilder.Text(card, title, "gw-unit-card-name", "gw-f-600");
            return card;
        }

        private void AddTemplateCard(int index)
        {
            UnitTemplate template = _session.Templates[index];
            UnitStats stats = _session.Military.StatsOf(template.Counts);

            MetalPanel card = NewCard(() => _editor.Open(index));
            VisualElement icon = _session.Icons.CreateUnitIcon(template.Icon);
            icon.AddToClassList("gw-unit-card-icon");
            card.Add(icon);
            UiBuilder.Text(card, _session.UnitName(template), "gw-unit-card-name", "gw-f-600");
            UiBuilder.Text(card, template.IsGarrison ? _shownCities + " şehir" : "0 birlik", "gw-unit-card-sub");

            VisualElement scores = UiBuilder.Passive(card, "gw-unit-card-scores");
            AddScore(scores, "swords", stats.AttackMilli);
            AddScore(scores, "shield", stats.DefenseMilli);
        }

        // Tıklaması olmayan kart henüz açılmamış bir işi gösterir.
        private MetalPanel NewCard(Action click)
        {
            MetalPanel card = new MetalPanel().WithGradient(CardTop, UiColors.Well);
            if (click != null)
            {
                card.WithClick(click);
            }

            card.AddToClassList("gw-unit-card");
            _cards.Add(card);
            return card;
        }

        private void AddScore(VisualElement parent, string iconKey, long milli)
        {
            VisualElement score = UiBuilder.Passive(parent, "gw-unit-score");
            var icon = new IconElement(_session.Icons.Get(iconKey), Muted, StrokeScore);
            icon.AddToClassList("gw-unit-score-icon");
            score.Add(icon);
            UiBuilder.Text(score, NumberFormat.Compact(milli / EconomyDefinition.MilliPerUnit), "gw-f-700");
        }

        // Kartlar üçerli satırlara dizilir; son satırın boş yerleri kart genişliği bozulmasın diye doldurulur.
        private static void LayCards(VisualElement page, List<VisualElement> cards)
        {
            VisualElement row = null;
            int cells = (cards.Count + CardsPerRow - 1) / CardsPerRow * CardsPerRow;
            for (int i = 0; i < cells; i++)
            {
                if (i % CardsPerRow == 0)
                {
                    row = UiBuilder.Passive(page, "gw-unit-row");
                }

                VisualElement cell = i < cards.Count ? cards[i] : UiBuilder.Passive(row, "gw-unit-card-space");
                cell.style.marginLeft = i % CardsPerRow == 0 ? 0f : CardGap;
                row.Add(cell);
            }

            cards.Clear();
        }
    }
}
