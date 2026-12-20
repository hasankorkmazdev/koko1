using System;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Ülke panelindeki "Savaş ilan et" düğmesinden açılan onay penceresi. Savaş yalnızca buradaki düğmeyle başlar.
    public sealed class DeclareWarView : WindowBase
    {
        private const int NoCountry = -1;

        private readonly GameSession _session;
        private readonly Action<int> _declared;
        private readonly Label _question;

        private int _country = NoCountry;

        public DeclareWarView(VisualElement frame, GameSession session, Action<int> declared)
            : base(frame, session, WindowKind.Popup, "SAVAŞ İLANI", "gw-tax")
        {
            _session = session;
            _declared = declared;
            Lead.AddToClassList("gw-window-lead-flag");

            VisualElement body = UiBuilder.Passive(Root, "gw-tax-body");
            _question = UiBuilder.Text(body, "", "gw-survey-question");

            VisualElement buttons = UiBuilder.Passive(body, "gw-survey-buttons");
            MetalPanel cancel = AddButton(buttons, UiBuilder.MetalButton(), Close);
            UiBuilder.Text(cancel, "VAZGEÇ", "gw-f-oswald-700");

            MetalPanel confirm = AddButton(buttons, UiBuilder.DangerButton(), OnConfirm);
            UiBuilder.SetBorder(confirm, UiColors.DangerBorder);
            UiBuilder.Text(confirm, "SAVAŞ İLAN ET", "gw-f-oswald-700").style.color = Color.white;
        }

        public void Open(int country)
        {
            if (!_session.CanDeclareWar(country))
            {
                return;
            }

            _country = country;
            string title = _session.CountryTitle(country);
            bool isAlly = _session.Relations[country] == CountryRelation.Ally;
            SetIcon(new FlagElement(_session.CountryFlag(country)));
            SetSubtitle(title);
            _question.text = title + " ile savaş başlayacak. "
                + (isAlly ? "İttifakınız bozulacak ve aranızdaki ticaret duracak." : "Aranızdaki ticaret duracak.")
                + " Emin misin?";
            Show();
            Debug.Log("GeoWarUi war confirm country=" + _session.CountryKey(country));
        }

        protected override void OnClosing()
        {
            _country = NoCountry;
        }

        // Gün bitince çağrılır; pencere açıkken ülke bütün şehirlerini kaybedebilir.
        protected override void RefreshContent()
        {
            if (!_session.CanDeclareWar(_country))
            {
                Close();
            }
        }

        private static MetalPanel AddButton(VisualElement parent, MetalPanel button, Action click)
        {
            button.WithClick(click);
            button.AddToClassList("gw-tax-all");
            button.AddToClassList("gw-survey-button");
            parent.Add(button);
            return button;
        }

        private void OnConfirm()
        {
            int country = _country;
            if (country == NoCountry || !_session.DeclareWar(country))
            {
                return;
            }

            Debug.Log("GeoWarUi war declared country=" + _session.CountryKey(country));
            Close();
            _declared(country);
        }
    }
}
