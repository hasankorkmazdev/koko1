using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Savunma ekranı: birlikler tabloda, birlik şemaları kare kartlarda durur. Kurallar docs/MILITARY.md dosyasındadır.
    // Birlikler kara, hava ve deniz diye ayrılır; şimdilik yalnızca kara birliği vardır.
    public sealed class MilitaryView : WindowBase
    {
        private const int UnitsTab = 0;
        private const int TemplatesTab = 1;
        private const float TabGap = 4f;
        private const float DisabledOpacity = 0.5f;

        private static readonly string[] TabNames = { "Birlikler", "Şemalar" };

        private readonly GameSession _session;
        private readonly Action _closed;
        private readonly Action<List<MilitaryUnit>> _disband;
        private readonly TemplateEditorView _editor;
        private readonly UnitRaiseView _raise;
        private readonly MetalPanel[] _tabButtons = new MetalPanel[TabNames.Length];
        private readonly Label[] _tabLabels = new Label[TabNames.Length];
        private readonly ScrollView[] _pages = new ScrollView[TabNames.Length];
        private readonly List<VisualElement> _cards = new List<VisualElement>();
        private readonly List<UnitRow> _unitRows = new List<UnitRow>();

        private readonly VisualElement _branchRow;
        private readonly MetalPanel[] _branchButtons;
        private readonly Label[] _branchLabels;

        // Tablo kayarken başlığı ve birlik kurma düğmesi yerinde kalır.
        private readonly VisualElement _unitHeader;
        private readonly VisualElement _unitFooter;
        private readonly Label _newUnitLabel;

        private int _tab = TemplatesTab;
        private int _branch;
        private int _shownCities;

        public MilitaryView(VisualElement frame, GameSession session, Action closed, Action<List<MilitaryUnit>> disband)
            : base(frame, session, WindowKind.Screen, "SAVUNMA")
        {
            _session = session;
            _closed = closed;
            _disband = disband;
            SetIcon("shield");

            VisualElement tabs = UiBuilder.Passive(Root, "gw-builder-tabs");
            _branchRow = UiBuilder.Passive(Root, "gw-unit-branches");
            _branchButtons = new MetalPanel[session.Ui.UnitBranches.Count];
            _branchLabels = new Label[_branchButtons.Length];
            _unitHeader = UnitRow.AddHeader(Root);
            for (int i = 0; i < TabNames.Length; i++)
            {
                int tab = i;
                MetalPanel button = new MetalPanel().WithClick(() => ShowTab(tab));
                button.AddToClassList("gw-builder-tab");
                button.style.marginLeft = i == 0 ? 0f : TabGap;
                tabs.Add(button);
                _tabButtons[i] = button;
                _tabLabels[i] = UiBuilder.Text(button, TabNames[i], "gw-f-600");
                _pages[i] = UiBuilder.VerticalScroll(Root, i == UnitsTab ? "gw-builder-scroll" : "gw-unit-scroll");
            }

            MetalPanel footer = new MetalPanel().WithGradient(UiBuilder.PanelTop, UiBuilder.PanelBottom);
            footer.AddToClassList("gw-builder-footer");
            Root.Add(footer);
            _unitFooter = footer;
            var newUnit = new GameButton(ButtonSize.Large, ButtonTone.Gold, OnNewUnit);
            footer.Add(newUnit);
            _newUnitLabel = newUnit.AddText("");

            BuildBranches();
            _editor = new TemplateEditorView(frame, session, Close, RebuildAll);
            _raise = new UnitRaiseView(frame, session, Close, RebuildAll);
        }

        public void Open()
        {
            Show();
            RebuildTemplates();
            ShowBranch(_branch);
            ShowTab(_tab);
            Debug.Log("GeoWarUi military open templates=" + _session.Templates.Count + " units=" + _session.Units.Count);
        }

        protected override void OnClosing()
        {
            _editor.Close();
            _raise.Close();
            _closed();
        }

        // Geri hareketi önce üstte açık olan ekranı kapatır.
        public override void GoBack()
        {
            WindowBase top = _editor.IsOpen ? _editor : _raise.IsOpen ? _raise : null;
            if (top != null)
            {
                top.GoBack();
            }
            else
            {
                base.GoBack();
            }
        }

        // Gün bitince çağrılır: eğitim ve ekipman ilerler, garnizon kartındaki şehir sayısı değişebilir.
        protected override void RefreshContent()
        {
            _raise.Refresh();
            foreach (UnitRow row in _unitRows)
            {
                row.Refresh();
            }

            if (_shownCities != _session.PlayerCityCount)
            {
                RebuildTemplates();
            }
        }

        private void ShowTab(int tab)
        {
            _tab = tab;
            for (int i = 0; i < _pages.Length; i++)
            {
                UiBuilder.StyleChoice(_tabButtons[i], _tabLabels[i], i == tab);
                _pages[i].style.display = i == tab ? DisplayStyle.Flex : DisplayStyle.None;
            }

            _branchRow.style.display = tab == UnitsTab ? DisplayStyle.Flex : DisplayStyle.None;
            ShowUnitFrame();
            RefreshSubtitle();
        }

        private void RefreshSubtitle()
        {
            SetSubtitle(_tab == UnitsTab ? _session.Units.Count + " birlik" : _session.Templates.Count + " şema");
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
            _branch = branch;
            for (int i = 0; i < _branchButtons.Length; i++)
            {
                _branchButtons[i].EnableInClassList("gw-unit-branch-active", i == branch);
                _branchLabels[i].style.color = i == branch ? UiColors.Gold : UiColors.Text;
                _branchLabels[i].style.opacity = i == branch || _session.Ui.UnitBranches[i].IsReady ? 1f : DisabledOpacity;
            }

            RebuildUnits();
        }

        // Başlık yalnızca satır varken, düğme yalnızca birlik kurulabilen sekmede görünür.
        private void ShowUnitFrame()
        {
            bool canRaise = _tab == UnitsTab && _session.Ui.UnitBranches[_branch].IsReady;
            _unitHeader.style.display = canRaise && _unitRows.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _unitFooter.style.display = canRaise ? DisplayStyle.Flex : DisplayStyle.None;
            _newUnitLabel.text = HasTemplate() ? "BİRLİK KONUŞLANDIR" : "ÖNCE ŞEMA HAZIRLA";
        }

        // Son kurulan birlik öndedir: yeni birlik tablonun başında hemen görünür.
        private void RebuildUnits()
        {
            VisualElement page = _pages[UnitsTab].contentContainer;
            page.Clear();
            _unitRows.Clear();
            UnitBranchViewData view = _session.Ui.UnitBranches[_branch];
            if (view.IsReady)
            {
                for (int i = _session.Units.Count - 1; i >= 0; i--)
                {
                    MilitaryUnit unit = _session.Units[i];
                    _unitRows.Add(new UnitRow(page, _session, unit, () => _disband(new List<MilitaryUnit> { unit })));
                }
            }

            if (_unitRows.Count == 0)
            {
                string note = !view.IsReady || HasTemplate() ? view.Note : "Birlikler şemaya göre konuşlandırılır. Asker ve araç sayısını şemada sen belirlersin.";
                UiBuilder.Text(page, note, "gw-info-text", "gw-muted", "gw-unit-note");
            }

            ShowUnitFrame();
        }

        private bool HasTemplate()
        {
            return _session.Templates.Exists(template => !template.IsGarrison);
        }

        // Şeması olmayan oyuncu önce şema kurar.
        private void OnNewUnit()
        {
            if (HasTemplate())
            {
                _raise.Open();
                return;
            }

            ShowTab(TemplatesTab);
            _editor.Open(TemplateEditorView.NewTemplate);
        }

        // Şema kaydedilince, birlik kurulunca veya terhis edilince iki sekme de değişir.
        public void RebuildAll()
        {
            RebuildTemplates();
            RebuildUnits();
        }

        private void RebuildTemplates()
        {
            _shownCities = _session.PlayerCityCount;
            VisualElement page = _pages[TemplatesTab].contentContainer;
            page.Clear();
            _cards.Clear();
            _cards.Add(UnitUiParts.AddCard(_session, "Yeni şema", () => _editor.Open(TemplateEditorView.NewTemplate)));
            for (int i = 0; i < _session.Templates.Count; i++)
            {
                int index = i;
                UnitTemplate template = _session.Templates[i];
                string sub = template.IsGarrison ? _shownCities + " şehir" : _session.UnitCount(i) + " birlik";
                _cards.Add(UnitUiParts.TemplateCard(_session, template, sub, () => _editor.Open(index)));
            }

            UnitUiParts.LayCards(page, _cards);
            RefreshSubtitle();
        }
    }
}
