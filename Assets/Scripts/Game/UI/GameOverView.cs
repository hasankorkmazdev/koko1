using System;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Oyuncunun ülkesi düşünce açılır. Zaman bir daha akmaz; pencere kapanınca harita incelenebilir.
    public sealed class GameOverView : WindowBase
    {
        private const int PercentDivisor = 10;

        private readonly GameSession _session;
        private readonly Label _text;

        public GameOverView(VisualElement frame, GameSession session, Action openMenu)
            : base(frame, session, WindowKind.Popup, "ÜLKEN DÜŞTÜ", "gw-tax")
        {
            _session = session;
            SetIcon("swords");
            SetSubtitle("Oyun bitti");
            VisualElement body = UiBuilder.Passive(Root, "gw-tax-body");
            _text = UiBuilder.Text(body, "", "gw-survey-question");

            VisualElement buttons = UiBuilder.Passive(body, "gw-survey-buttons");
            UiBuilder.AddPopupButton(buttons, ButtonTone.Gold, "ANA MENÜ", openMenu);
        }

        public void Open(CountryFall fall)
        {
            int percent = _session.Definition.Balance.CountryFallPermille / PercentDivisor;
            string owner = _session.CountryTitle(fall.Conqueror) + " yönetimine geçti.";
            _text.text = fall.Cities > 0
                ? "Kaybettiğin nüfus %" + percent + " sınırına ulaştı. Kalan " + fall.Cities + " şehrin, hazinen ve stoğun " + owner
                : "Elinde şehir kalmadı. Hazinen ve stoğun " + owner;
            Show();
            Debug.Log("GeoWarUi game over conqueror=" + _session.CountryKey(fall.Conqueror) + " cities=" + fall.Cities);
        }

        protected override void RefreshContent()
        {
        }
    }
}
