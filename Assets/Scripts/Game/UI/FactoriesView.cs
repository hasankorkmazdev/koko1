using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Fabrikalar ekranı: ülkenin bütün tesisleri tür tür. Önce üretimi duranlar, sonra geliştirmeye hazır olanlar gelir;
    // eksik kaynak ve toplu geliştirme satırın düğmesindedir, satıra dokununca türün şehirleri açılır.
    public sealed class FactoriesView : WindowBase
    {
        private const string PartSeparator = " · ";
        private const string NameSeparator = ", ";

        private static readonly Color Steel = UiColors.Hex("#9FBCC7");

        // FacilitySection sırasıyla aynıdır.
        private static readonly string[] SectionTitles = { "Üretimi duran", "Geliştirmeye hazır", "Çalışıyor" };

        private sealed class Section
        {
            public Label Title;
            public VisualElement Box;
            public readonly List<FactoryRow> Rows = new List<FactoryRow>();
            public readonly List<FacilityGroup> Groups = new List<FacilityGroup>();
        }

        private readonly GameSession _session;
        private readonly Action<int> _openType;
        private readonly Action<int> _upgradeAll;
        private readonly Action<int> _openMarket;
        private readonly Action _closed;
        private readonly ScrollView _scroll;
        private readonly Section[] _sections = new Section[SectionTitles.Length];
        private readonly List<FacilityGroup> _groups = new List<FacilityGroup>();

        // openType ve upgradeAll tesis türüyle, openMarket eksik kaynakla çağrılır.
        public FactoriesView(VisualElement frame, GameSession session, Action<int> openType, Action<int> upgradeAll, Action<int> openMarket, Action closed)
            : base(frame, session, WindowKind.Screen, "FABRİKALAR")
        {
            _session = session;
            _openType = openType;
            _upgradeAll = upgradeAll;
            _openMarket = openMarket;
            _closed = closed;
            SetIcon("factory");

            _scroll = UiBuilder.VerticalScroll(Root, "gw-builder-scroll");
            for (int i = 0; i < _sections.Length; i++)
            {
                _sections[i] = new Section
                {
                    Title = UiBuilder.Text(_scroll.contentContainer, SectionTitles[i], "gw-resource-group", "gw-f-oswald-600"),
                    Box = UiBuilder.Passive(_scroll.contentContainer)
                };
            }
        }

        public void Open()
        {
            Show();
            Refresh();
            _scroll.scrollOffset = Vector2.zero;
            Debug.Log("GeoWarUi factories open");
        }

        protected override void OnClosing()
        {
            _closed();
        }

        // Gün bitince ve bir tesis değişince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            FacilityOverview.Collect(_session.Definition, _session.World, _session.Player, _groups);
            foreach (Section section in _sections)
            {
                section.Groups.Clear();
            }

            int total = 0;
            foreach (FacilityGroup group in _groups)
            {
                total += group.Total;
                _sections[(int)group.Section].Groups.Add(group);
            }

            SetSubtitle(total + " tesis" + PartSeparator + _session.StoppedFacilityCount + " durdu" + PartSeparator + _session.ReadyFacilityCount + " geliştirmeye hazır");
            for (int i = 0; i < _sections.Length; i++)
            {
                RefreshSection(_sections[i]);
            }
        }

        private void RefreshSection(Section section)
        {
            int count = section.Groups.Count;
            section.Title.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            while (section.Rows.Count < count)
            {
                int index = section.Rows.Count;
                section.Rows.Add(new FactoryRow(section.Box, _session, () => _openType(section.Groups[index].Building)));
            }

            for (int i = 0; i < section.Rows.Count; i++)
            {
                section.Rows[i].SetVisible(i < count);
                if (i < count)
                {
                    FillRow(section.Rows[i], section.Groups[i]);
                }
            }
        }

        private void FillRow(FactoryRow row, FacilityGroup group)
        {
            BuildingViewData view = _session.BuildingViews[group.Building];
            row.SetIcon(view, () => _session.Icons.CreateBuildingIcon(view, UiColors.Gold, FactoryRow.IconStroke));
            row.SetMarks(group.Constructing > 0, group.Upgrading > 0, group.Demolishing > 0);
            row.SetText(view.Name, StateText(group), FactoryRow.BorderOf(group.Section == FacilitySection.Stopped, group.Section == FacilitySection.Ready));
            switch (group.Section)
            {
                case FacilitySection.Stopped:
                    row.ShowMarketButton(() => _openMarket(group.Missing[0].Resource));
                    break;
                case FacilitySection.Ready:
                    row.ShowUpgradeButton(() => _upgradeAll(group.Building));
                    break;
                default:
                    row.HideButton();
                    break;
            }
        }

        // "11 tesis · 6 durdu: petrol yok · 2 AR-GE'de"
        private string StateText(FacilityGroup group)
        {
            var parts = new List<string> { group.Total + " tesis" };
            if (group.Stopped > 0)
            {
                var names = new List<string>();
                foreach (FacilityShortage shortage in group.Missing)
                {
                    names.Add(NumberFormat.Lower(_session.ResourceViews[shortage.Resource].Name));
                }

                parts.Add(Colored(group.Stopped + " durdu: " + string.Join(NameSeparator, names) + " yok", UiColors.Warn));
            }

            AddPart(parts, group.Ready, " hazır", UiColors.FrameBlue);
            AddPart(parts, group.Waiting, " geçici durdu", UiColors.Warn);
            AddPart(parts, group.Upgrading, " AR-GE'de", Steel);
            AddPart(parts, group.Constructing, " inşaatta", Steel);
            AddPart(parts, group.Demolishing, " yıkılıyor", UiColors.Warn);
            AddPart(parts, group.Paused, " durduruldu", UiColors.Gold);
            return string.Join(PartSeparator, parts);
        }

        private static void AddPart(List<string> parts, int count, string text, Color color)
        {
            if (count > 0)
            {
                parts.Add(Colored(count + text, color));
            }
        }

        private static string Colored(string text, Color color)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";
        }
    }
}
