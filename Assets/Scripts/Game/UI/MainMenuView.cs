using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Ana menü: alt şeritteki Seçenekler düğmesinden ve oyun bitti penceresinden açılır. Açıkken oyun durur.
    public sealed class MainMenuView : WindowBase
    {
        private const string GameName = "GEOWAR";

        private readonly GameSession _session;
        private readonly Action _closed;
        private readonly Label _state;

        public MainMenuView(VisualElement frame, GameSession session, Action newGame, Action closed)
            : base(frame, session, WindowKind.Screen, "ANA MENÜ")
        {
            _session = session;
            _closed = closed;
            Lead.AddToClassList("gw-window-lead-flag");
            SetIcon(new FlagElement(session.CountryFlag(session.Player)));

            VisualElement body = UiBuilder.Passive(Root, "gw-menu-body");
            UiBuilder.Text(body, GameName, "gw-menu-name");
            _state = UiBuilder.Text(body, "", "gw-menu-state");
            AddButton(body, UiBuilder.GoldButton(), "OYUNA DÖN", Close).style.color = UiColors.DarkText;
            AddButton(body, UiBuilder.MetalButton(), "YENİ OYUN", newGame);
        }

        public void Open()
        {
            _state.text = _session.CountryTitle(_session.Player) + " · " + (_session.IsPlayerFallen ? "Oyun bitti" : _session.DateText());
            Show();
            Debug.Log("GeoWarUi menu open");
        }

        // Oyun durduğu için menü açıkken içerik değişmez.
        protected override void RefreshContent()
        {
        }

        protected override void OnClosing()
        {
            _closed();
        }

        private static Label AddButton(VisualElement parent, MetalPanel button, string text, Action click)
        {
            button.WithClick(click);
            button.AddToClassList("gw-menu-choice");
            parent.Add(button);
            return UiBuilder.Text(button, text, "gw-f-oswald-700");
        }
    }
}
