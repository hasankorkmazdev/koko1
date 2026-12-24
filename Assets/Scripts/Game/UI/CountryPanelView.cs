using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Şehir panelinden veya uzak görünümde haritadan açılan panel: ilişki, savaş durumu, ittifaklar ve ülkenin genel bilgileri.
    // Savaş ilanı, savaş puanı, haraçlı barış ve teslimiyet çalışır; ittifak düğmeleri diplomasi mekaniği gelince bağlanacak.
    public sealed class CountryPanelView : WindowBase
    {
        private const int NoCountry = -1;
        private const int ScoreRange = 100;
        private const float StrokeChip = 2.4f;
        private const float StatGap = 4f;
        private const float ActionGap = 6f;
        private const int PercentDivisor = 10;

        private static readonly Color FriendlyTop = UiColors.Hex("#A3BA7C");
        private static readonly Color FriendlyBottom = UiColors.Hex("#829C60");
        private static readonly Color FriendlyBorder = UiColors.Hex("#3E5228");
        private static readonly Color FriendlyInset = UiColors.Hex("#C9D6A8");
        private static readonly Color FriendlyText = UiColors.Hex("#10241A");
        private static readonly Color PeaceChip = UiColors.Hex("#BDB69C");
        private static readonly Color PeaceText = UiColors.Hex("#1B2428");
        private static readonly Color WarChip = UiColors.Hex("#8E3B2E");
        private static readonly Color AllyChip = UiColors.Hex("#8FA86B");
        private static readonly Color Muted = UiColors.Hex("#B5AE92");

        private readonly GameSession _session;
        private readonly Action _returned;
        private readonly Action<int> _declareWar;
        private readonly Action<int> _openTribute;
        private readonly Action<int> _openSurrender;
        private readonly ScrollView _scroll;
        private readonly FlagElement _flag;
        private readonly VisualElement _status;
        private readonly VisualElement _scoreCell;
        private readonly Label _score;
        private readonly VisualElement _scoreFill;
        private readonly VisualElement _warGroup;
        private readonly Label _warScore;
        private readonly Label _warCities;
        private readonly Label _warUnits;
        private readonly Label _warCapital;
        private readonly Label _warNote;
        private readonly Label _tribute;
        private readonly Label _noEnemies;
        private readonly VisualElement _enemies;
        private readonly Label _noAllies;
        private readonly VisualElement _allies;
        private readonly Label _population;
        private readonly VisualElement _borderCell;
        private readonly Label _border;
        private readonly VisualElement _distanceCell;
        private readonly Label _distance;
        private readonly VisualElement _routeCell;
        private readonly Label _route;
        private readonly VisualElement _actions;
        private readonly List<int> _countries = new List<int>();

        private int _country = NoCountry;

        // Düğmelerin son yazıldığı hali; değişmediyse yeniden kurulmazlar, basılan düğme parmağın altından kaybolmaz.
        private string _shownActions;

        public CountryPanelView(VisualElement frame, GameSession session, Action exit, Action returned, Action<int> declareWar, Action<int> openTribute, Action<int> openSurrender)
            : base(frame, session, WindowKind.Panel, "", "gw-country-panel", exit, hasBack: true)
        {
            _session = session;
            _returned = returned;
            _declareWar = declareWar;
            _openTribute = openTribute;
            _openSurrender = openSurrender;

            _flag = new FlagElement(null);
            _flag.AddToClassList("gw-country-flag");
            Lead.Add(_flag);

            _scroll = UiBuilder.VerticalScroll(Root, "gw-country-scroll");
            VisualElement content = _scroll.contentContainer;

            VisualElement relationRow = UiBuilder.Passive(content, "gw-stats");
            VisualElement statusCell = UiBuilder.Passive(relationRow, "gw-stat");
            UiBuilder.Text(statusCell, "İlişki durumu", "gw-stat-caption");
            _status = UiBuilder.Passive(statusCell, "gw-status-chip", "gw-country-status");

            _scoreCell = UiBuilder.Passive(relationRow, "gw-stat");
            _scoreCell.style.marginLeft = StatGap;
            UiBuilder.Text(_scoreCell, "İlişki puanı", "gw-stat-caption");
            VisualElement scoreRow = UiBuilder.Passive(_scoreCell, "gw-sat-row");
            _score = UiBuilder.Text(scoreRow, "", "gw-stat-value", "gw-f-700");
            VisualElement scoreBar = UiBuilder.Passive(scoreRow, "gw-sat-bar");
            _scoreFill = UiBuilder.Passive(scoreBar, "gw-bar-fill");

            _tribute = UiBuilder.Text(content, "", "gw-info-text", "gw-country-note");

            _warGroup = UiBuilder.Passive(content);
            UiBuilder.Text(_warGroup, "Savaş puanı", "gw-resource-group", "gw-f-oswald-600");
            VisualElement warRow = UiBuilder.Passive(_warGroup, "gw-stats", "gw-country-info");
            _warScore = AddStat(warRow, "Toplam", 0f);
            _warCities = AddStat(warRow, "Şehirler", StatGap);
            _warUnits = AddStat(warRow, "Yenilen birlik", StatGap);
            _warCapital = AddStat(warRow, "Başkent", StatGap);
            _warNote = UiBuilder.Text(_warGroup, "", "gw-info-text", "gw-muted", "gw-country-note");

            UiBuilder.Text(content, "Savaş durumu", "gw-resource-group", "gw-f-oswald-600");
            _noEnemies = UiBuilder.Text(content, "Hiçbir ülkeyle savaşmıyor.", "gw-info-text", "gw-muted");
            _enemies = UiBuilder.Passive(content, "gw-country-list");

            UiBuilder.Text(content, "İttifaklar", "gw-resource-group", "gw-f-oswald-600");
            _noAllies = UiBuilder.Text(content, "Hiçbir ülkeyle ittifakı yok.", "gw-info-text", "gw-muted");
            _allies = UiBuilder.Passive(content, "gw-country-list");

            UiBuilder.Text(content, "Genel bilgi", "gw-resource-group", "gw-f-oswald-600");
            VisualElement infoRow = UiBuilder.Passive(content, "gw-stats", "gw-country-info");
            _population = AddStat(infoRow, "Nüfus", 0f);
            _border = AddStat(infoRow, "Kara sınırı", StatGap);
            _borderCell = _border.parent;
            _distance = AddStat(infoRow, "Mesafe", StatGap);
            _distanceCell = _distance.parent;
            _route = AddStat(infoRow, "Ticaret yolu", StatGap);
            _routeCell = _route.parent;

            _actions = UiBuilder.Passive(Root, "gw-foreign-actions");
        }

        public static string RelationName(CountryRelation relation)
        {
            switch (relation)
            {
                case CountryRelation.Own: return "Kendi ülken";
                case CountryRelation.Ally: return "İttifak";
                case CountryRelation.War: return "Savaş";
                default: return "Barış";
            }
        }

        // hasCity, altta dönülecek bir şehir paneli olduğunu söyler.
        public void Open(int country, bool hasCity)
        {
            _country = country;
            SetBack(hasCity);
            Show();
            _scroll.scrollOffset = Vector2.zero;

            bool isOwn = country == _session.Player;
            CountryRelation relation = _session.Relations[country];
            WorldState world = _session.World;

            _flag.SetFlag(_session.CountryFlag(country));
            Title.text = NumberFormat.Upper(_session.CountryTitle(country));
            SetSubtitle("Başkent: " + _session.CapitalName(country) + " · " + CountryReport.CityCount(world, country) + " şehir");

            FillStatus(_status, _session, relation);
            ShowScore(country, isOwn);

            CountryReport.CollectEnemies(world, country, _countries);
            FillCountries(_enemies, _noEnemies);
            _session.CollectAllies(country, _countries);
            FillCountries(_allies, _noAllies);

            DisplayStyle foreignOnly = isOwn ? DisplayStyle.None : DisplayStyle.Flex;
            _borderCell.style.display = foreignOnly;
            _distanceCell.style.display = foreignOnly;
            _routeCell.style.display = foreignOnly;

            _shownActions = null;
            _warGroup.style.display = relation == CountryRelation.War ? DisplayStyle.Flex : DisplayStyle.None;
            Refresh();
            Debug.Log("GeoWarUi country=" + _session.CountryKey(country));
        }

        // Ok ve geri hareketi alttaki şehir paneline döner, kapatma düğmesi haritaya.
        public override void GoBack()
        {
            base.GoBack();
            _returned();
        }

        protected override void OnClosing()
        {
            _country = NoCountry;
        }

        // Gün bitince çağrılır; her karede değil.
        protected override void RefreshContent()
        {
            WorldState world = _session.World;
            _population.text = NumberFormat.Compact(world.CountryPopulation[_country]);
            if (_country == _session.Player)
            {
                _tribute.style.display = DisplayStyle.None;
                RefreshActions();
                return;
            }

            int pair = _session.Player * world.CountryCount + _country;
            _border.text = CountryReport.AreNeighbors(world, _session.Player, _country) ? "Var" : "Yok";
            _distance.text = NumberFormat.Compact(world.CountryDistanceKm[pair]) + " km";

            int route = CountryRoutes.Route(_session.Definition, world, _session.Player, _country);
            _route.text = world.CountryAtWar[pair] ? "Savaş" : route == CountryRoutes.NoRoute ? "Yok" : _session.TransportName(route);
            ShowWarScore();
            ShowTribute();
            RefreshActions();
        }

        // Puanların her biri iki tarafın farkıdır.
        private void ShowWarScore()
        {
            if (_session.Relations[_country] != CountryRelation.War)
            {
                return;
            }

            WorldState world = _session.World;
            BalanceData balance = _session.Definition.Balance;
            int player = _session.Player;
            ShowPoints(_warScore, _session.WarScoreAgainst(_country));
            ShowPoints(_warCities, WarScore.CityPoints(world, player, _country) - WarScore.CityPoints(world, _country, player));
            ShowPoints(_warUnits, WarScore.UnitPoints(balance, world, player, _country) - WarScore.UnitPoints(balance, world, _country, player));
            ShowPoints(_warCapital, WarScore.CapitalPoints(balance, world, player, _country) - WarScore.CapitalPoints(balance, world, _country, player));
            _warNote.text = balance.TributeMinScore + " puanda haraç, " + balance.SurrenderMinScore + " puanda koşulsuz teslimiyet istenir.";
        }

        private static void ShowPoints(Label label, int points)
        {
            label.text = points > 0 ? "+" + points : points < 0 ? "−" + -points : "0";
            label.style.color = points > 0 ? UiColors.Good : points < 0 ? UiColors.Warn : UiColors.Text;
        }

        private void ShowTribute()
        {
            WorldState world = _session.World;
            Tribute received = Tributes.Find(world, _country, _session.Player);
            Tribute tribute = received ?? Tributes.Find(world, _session.Player, _country);
            _tribute.style.display = tribute != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (tribute == null)
            {
                return;
            }

            _tribute.text = (received != null ? "Sana haraç ödüyor: günde " : "Haraç ödüyorsun: günde ") + NumberFormat.Amount(Tributes.DailyMilli(world, tribute))
                + " nakit (vergisinin %" + NumberFormat.Milli((long)tribute.Permille * EconomyDefinition.MilliPerUnit / PercentDivisor) + " kadarı), " + tribute.DaysLeft + " gün kaldı.";
            _tribute.style.color = received != null ? UiColors.Good : UiColors.Warn;
        }

        public static Label AddStat(VisualElement parent, string caption, float marginLeft)
        {
            VisualElement cell = UiBuilder.Passive(parent, "gw-stat");
            cell.style.marginLeft = marginLeft;
            UiBuilder.Text(cell, caption, "gw-stat-caption");
            return UiBuilder.Text(cell, "", "gw-stat-value", "gw-f-700");
        }

        private void ShowScore(int country, bool isOwn)
        {
            _scoreCell.style.display = isOwn ? DisplayStyle.None : DisplayStyle.Flex;
            if (isOwn)
            {
                return;
            }

            CountryViewData view = _session.CountryViewAt(country);
            int score = view != null ? view.Score : 0;
            Color color = score > 0 ? UiColors.Good : score < 0 ? UiColors.Warn : Muted;
            _score.text = score > 0 ? "+" + score : score.ToString();
            _score.style.color = color;
            _scoreFill.style.width = Length.Percent((score + ScoreRange) * 100f / (2f * ScoreRange));
            _scoreFill.style.backgroundColor = color;
        }

        // İlişkinin renkli kutucuğu; yabancı şehir panelindeki ülke şeridi de bunu kullanır.
        public static void FillStatus(VisualElement chip, GameSession session, CountryRelation relation)
        {
            chip.Clear();
            Color fill = relation == CountryRelation.Own ? UiColors.OwnChip
                : relation == CountryRelation.Ally ? AllyChip
                : relation == CountryRelation.War ? WarChip
                : PeaceChip;
            Color text = relation == CountryRelation.Ally ? FriendlyText
                : relation == CountryRelation.Peace ? PeaceText
                : Color.white;
            string iconKey = relation == CountryRelation.Ally ? "shield" : relation == CountryRelation.War ? "swords" : null;

            chip.style.backgroundColor = fill;
            if (iconKey != null)
            {
                var icon = new IconElement(session.Icons.Get(iconKey), text, StrokeChip);
                icon.AddToClassList("gw-status-chip-icon");
                chip.Add(icon);
            }

            Label name = UiBuilder.Text(chip, RelationName(relation), "gw-f-700");
            name.style.color = text;
        }

        // Liste boşsa açıklama yazısı görünür; doluysa her ülke bayrağı ve adıyla yazılır.
        private void FillCountries(VisualElement list, Label empty)
        {
            list.Clear();
            bool isEmpty = _countries.Count == 0;
            empty.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;
            list.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;

            foreach (int country in _countries)
            {
                VisualElement chip = UiBuilder.Passive(list, "gw-chip", "gw-country-chip");
                var flag = new FlagElement(_session.CountryFlag(country));
                flag.AddToClassList("gw-chip-flag");
                chip.Add(flag);
                UiBuilder.Text(chip, _session.CountryTitle(country), "gw-f-600");
            }
        }

        // Düğmeler ilişkiye, savaş puanına ve kalan günlere göre değişir.
        private void RefreshActions()
        {
            CountryRelation relation = _session.Relations[_country];
            PeaceBlock peace = _session.CheckPeace(_country);
            int days = relation == CountryRelation.War ? _session.PeaceOfferDaysLeft(_country) : _session.TruceDaysLeft(_country);
            bool isAhead = _session.WarScoreAgainst(_country) > 0;
            bool canDemand = _session.CanDemandSurrender(_country);
            string actions = relation + " " + peace + " " + days + " " + isAhead + " " + canDemand;
            if (actions == _shownActions)
            {
                return;
            }

            _shownActions = actions;
            _actions.Clear();
            if (relation == CountryRelation.War)
            {
                AddPeaceActions(peace, days, isAhead, canDemand);
            }
            else if (relation == CountryRelation.Ally)
            {
                AddWarAction(days);
                AddAction(_actions, "İttifakı boz", UiBuilder.MetalButton(), MapPalette.CountryLine, UiColors.Text, ActionGap, UiBuilder.NoAction);
            }
            else if (relation == CountryRelation.Peace)
            {
                AddWarAction(days);
                MetalPanel friendly = new MetalPanel().WithGradient(FriendlyTop, FriendlyBottom).WithInsets(FriendlyInset, UiColors.Clear);
                AddAction(_actions, "İttifak teklif et", friendly, FriendlyBorder, FriendlyText, ActionGap, UiBuilder.NoAction);
            }
        }

        private void AddPeaceActions(PeaceBlock peace, int days, bool isAhead, bool canDemand)
        {
            int country = _country;
            if (peace == PeaceBlock.None)
            {
                AddAction(_actions, isAhead ? "Haraç iste" : "Haraç öde, barış yap", UiBuilder.MetalButton(), MapPalette.CountryLine, UiColors.Text, 0f, () => _openTribute(country));
            }
            else
            {
                string reason = peace == PeaceBlock.TooSoon
                    ? (isAhead ? "Haraç istemeye " : "Barışa ") + days + " gün var"
                    : "Haraç için " + _session.Definition.Balance.TributeMinScore + " puan gerek";
                AddAction(_actions, reason, UiBuilder.MetalButton(), MapPalette.CountryLine, Muted, 0f, UiBuilder.NoAction);
            }

            if (canDemand)
            {
                AddAction(_actions, "Teslimiyet iste", UiBuilder.GoldButton(), MapPalette.CountryLine, UiColors.DarkText, ActionGap, () => _openSurrender(country));
            }
        }

        private void AddWarAction(int truceDays)
        {
            int country = _country;
            if (truceDays > 0)
            {
                AddAction(_actions, "Ateşkes: " + truceDays + " gün", UiBuilder.MetalButton(), MapPalette.CountryLine, Muted, 0f, UiBuilder.NoAction);
                return;
            }

            AddAction(_actions, "Savaş ilan et", UiBuilder.DangerButton(), UiColors.DangerBorder, Color.white, 0f, () => _declareWar(country));
        }

        public static void AddAction(VisualElement parent, string text, MetalPanel button, Color border, Color textColor, float marginLeft, Action click)
        {
            button.WithHitOutset(0f, UiBuilder.SmallButtonHitOutset).WithClick(click);
            button.AddToClassList("gw-foreign-action");
            button.style.marginLeft = marginLeft;
            UiBuilder.SetBorder(button, border);
            Label label = UiBuilder.Text(button, text, "gw-f-oswald-700");
            label.style.color = textColor;
            parent.Add(button);
        }
    }
}
