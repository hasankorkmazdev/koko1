using System;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Ülke panelindeki "Haraç iste" ve "Haraç öde" düğmelerinden açılan onay penceresi. Haraçlı barış yalnızca buradan yapılır.
    public sealed class TributeView : WindowBase
    {
        private const int NoCountry = -1;
        private const int PercentDivisor = 10;

        private readonly GameSession _session;
        private readonly Action<int> _signed;
        private readonly Label _question;

        private int _country = NoCountry;

        public TributeView(VisualElement frame, GameSession session, Action<int> signed)
            : base(frame, session, WindowKind.Popup, "BARIŞ", "gw-tax")
        {
            _session = session;
            _signed = signed;
            Lead.AddToClassList("gw-window-lead-flag");

            VisualElement body = UiBuilder.Passive(Root, "gw-tax-body");
            _question = UiBuilder.Text(body, "", "gw-survey-question");

            VisualElement buttons = UiBuilder.Passive(body, "gw-survey-buttons");
            MetalPanel cancel = UiBuilder.AddPopupButton(buttons, UiBuilder.MetalButton(), Close);
            UiBuilder.Text(cancel, "VAZGEÇ", "gw-f-oswald-700");
            MetalPanel confirm = UiBuilder.AddPopupButton(buttons, UiBuilder.GoldButton(), OnConfirm);
            UiBuilder.Text(confirm, "BARIŞ YAP", "gw-f-oswald-700").style.color = UiColors.DarkText;
        }

        public void Open(int country)
        {
            if (_session.CheckPeace(country) != PeaceBlock.None)
            {
                return;
            }

            _country = country;
            SetIcon(new FlagElement(_session.CountryFlag(country)));
            SetSubtitle(_session.CountryTitle(country));
            Show();
            Refresh();
            Debug.Log("GeoWarUi tribute confirm country=" + _session.CountryKey(country));
        }

        protected override void OnClosing()
        {
            _country = NoCountry;
        }

        // Gün bitince çağrılır; puan ve vergi geliri her gün değişir.
        protected override void RefreshContent()
        {
            if (_session.CheckPeace(_country) != PeaceBlock.None)
            {
                Close();
                return;
            }

            BalanceData balance = _session.Definition.Balance;
            WorldState world = _session.World;
            int score = _session.WarScoreAgainst(_country);
            int payer = score > 0 ? _country : _session.Player;
            int permille = PeaceCommands.TributePermille(balance, Math.Abs(score));
            string daily = NumberFormat.Amount(world.CountryTaxIncomeMilli[payer] * permille / EconomyDefinition.Permille);
            string percent = NumberFormat.Milli((long)permille * EconomyDefinition.MilliPerUnit / PercentDivisor);
            _question.text = (score > 0 ? _session.CountryTitle(_country) + " " : "Sen ")
                + balance.TributeDays + " gün boyunca günlük vergi gelirinin %" + percent + (score > 0 ? " kadarını ödeyecek" : " kadarını ödeyeceksin")
                + ": şu anki gelirle günde " + daily + " nakit. Şehirler bugün kimin elindeyse onda kalacak. "
                + balance.TruceDays + " gün yeniden savaş ilan edilemeyecek.";
        }

        private void OnConfirm()
        {
            int country = _country;
            if (country == NoCountry || !_session.MakeTributePeace(country))
            {
                return;
            }

            Debug.Log("GeoWarUi tribute peace country=" + _session.CountryKey(country));
            Close();
            _signed(country);
        }
    }
}
