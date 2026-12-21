using System;
using System.Collections.Generic;
using GeoWar.Map;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Haritadaki savaş işaretinden açılan pencere: kimin önde olduğu, oyuncunun kendi gücü ve kaybı, Geri Çek düğmesi.
    // Düşmanın gücü ve savaşın ne kadar süreceği yazılmaz. Kurallar docs/WAR.md 4 ve 9'dadır.
    public sealed class BattleView : WindowBase
    {
        private const int PercentDivisor = 10;

        private readonly GameSession _session;
        private readonly Action _retreated;
        private readonly Label _lead;
        private readonly Label _scoreCaption;
        private readonly Label _score;
        private readonly Label _units;
        private readonly Label _endurance;
        private readonly VisualElement _enduranceFill;
        private readonly Label _losses;
        private readonly Label _supply;
        private readonly Label _note;
        private readonly MetalPanel _retreat;

        private int _city = MapHitTest.NotFound;

        public BattleView(VisualElement frame, GameSession session, Action retreated)
            : base(frame, session, WindowKind.Popup, "", "gw-tax")
        {
            _session = session;
            _retreated = retreated;
            SetIcon("swords");

            VisualElement body = UiBuilder.Passive(Root, "gw-tax-body");
            _lead = UiBuilder.Text(body, "", "gw-battle-lead", "gw-f-oswald-700");

            VisualElement stats = UiBuilder.Passive(body, "gw-battle-stats");
            _units = UnitUiParts.AddStat(stats, "Birliğin");
            _score = UnitUiParts.AddStat(stats, "Saldırı");
            _scoreCaption = _score.parent.parent.Q<Label>(className: "gw-stat-caption");
            _endurance = UnitUiParts.AddStat(stats, "Dayanıklılık");
            VisualElement bar = UiBuilder.Passive(body, "gw-battle-bar");
            _enduranceFill = UiBuilder.Passive(bar, "gw-bar-fill");

            _losses = UiBuilder.Text(body, "", "gw-battle-line");
            _supply = UiBuilder.Text(body, "", "gw-battle-line");
            _supply.style.color = UiColors.Warn;
            _note = UiBuilder.Text(body, "Geri çekilirsen birliklerin toplam kaybı %" + session.Military.Battle.RetreatLossPermille / PercentDivisor
                + " olur, ekipmanının %" + session.Military.Battle.RetreatCapturePermille / PercentDivisor + " kadarı düşmana kalır; dayanıklılıklarını korurlar.", "gw-battle-line", "gw-muted");

            _retreat = UiBuilder.DangerButton().WithClick(OnRetreat);
            _retreat.AddToClassList("gw-tax-all");
            UiBuilder.SetBorder(_retreat, UiColors.DangerBorder);
            body.Add(_retreat);
            UiBuilder.Text(_retreat, "GERİ ÇEK", "gw-f-oswald-700").style.color = Color.white;
        }

        public void Open(int city)
        {
            if (_session.BattleAt(city) == null)
            {
                return;
            }

            _city = city;
            Title.text = NumberFormat.Upper(_session.Map.ProvinceNames[city]);
            Show();
            Refresh();
            Debug.Log("GeoWarUi battle open city=" + city);
        }

        protected override void OnClosing()
        {
            _city = MapHitTest.NotFound;
        }

        // Gün bitince çağrılır; savaş bittiyse pencere kapanır, sonucu savaş haberi yazar.
        protected override void RefreshContent()
        {
            CityBattle battle = _session.BattleAt(_city);
            if (battle == null)
            {
                Close();
                return;
            }

            bool isAttacker = battle.Attacker == _session.Player;
            int enemy = isAttacker ? battle.Defender : battle.Attacker;
            SetSubtitle((isAttacker ? "Saldırıyorsun" : "Savunuyorsun") + " · " + _session.CountryTitle(enemy) + " · " + (battle.Days + 1) + ". gün");
            ShowLead(_session.LeadIn(battle), _session.ScoreIn(battle));

            List<BattleUnit> side = isAttacker ? battle.Attackers : battle.Defenders;
            int endurance = EndurancePercent(side);
            _units.text = side.Count.ToString();
            _scoreCaption.text = isAttacker ? "Saldırı" : "Savunma";
            _score.text = UnitUiParts.Score(isAttacker
                ? CityBattles.AttackScore(_session.Military, _session.World, battle)
                : CityBattles.DefenseScore(_session.Military, _session.World, battle));
            _endurance.text = "%" + endurance;
            _enduranceFill.style.width = Length.Percent(endurance);
            _enduranceFill.style.backgroundColor = EnduranceBar.ColorOf(endurance);
            _losses.text = "Kaybın: " + BattleText.Losses(_session, CityBattles.LossesOf(battle, _session.Player));
            ShowSupply(_session.World.CountrySupply[_session.Player]);

            bool canRetreat = _session.CanRetreat(_city);
            _retreat.style.display = canRetreat ? DisplayStyle.Flex : DisplayStyle.None;
            _note.style.display = canRetreat ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ShowLead(int lead, int score)
        {
            _lead.text = (lead > 0 ? "ÖNDESİN" : lead < 0 ? "GERİDESİN" : "DENK") + " · " + score;
            _lead.style.color = LeadColor(lead);
        }

        public static Color LeadColor(int lead)
        {
            return lead > 0 ? UiColors.Good : lead < 0 ? UiColors.Warn : UiColors.Gold;
        }

        // Sarf yetmiyorsa birlikler o kadar zayıf vurur; oyuncu nedenini görsün.
        private void ShowSupply(ArmySupply supply)
        {
            var missing = new List<string>();
            AddMissing(missing, _session.Definition.Ammunition, supply.AmmoPermille);
            AddMissing(missing, _session.Definition.Fuel, supply.FuelPermille);
            AddMissing(missing, _session.Definition.Food, supply.FoodPermille);
            _supply.text = "Stok yetmiyor, gücün düşük: " + string.Join(", ", missing);
            _supply.style.display = missing.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void AddMissing(List<string> missing, int resource, int permille)
        {
            if (permille < EconomyDefinition.Permille)
            {
                missing.Add(NumberFormat.Lower(_session.ResourceViews[resource].Name) + " %" + permille / PercentDivisor);
            }
        }

        private static int EndurancePercent(List<BattleUnit> side)
        {
            long left = 0;
            long full = 0;
            foreach (BattleUnit entry in side)
            {
                left += entry.FullEnduranceMilli * BattleText.EndurancePercent(entry.Unit);
                full += entry.FullEnduranceMilli;
            }

            return full > 0 ? (int)(left / full) : 0;
        }

        private void OnRetreat()
        {
            int city = _city;
            if (!_session.Retreat(city))
            {
                return;
            }

            Debug.Log("GeoWarUi battle retreat city=" + city);
            Close();
            _retreated();
        }
    }
}
