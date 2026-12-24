using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Sağ alttaki harita görünümleri; düğmeleri yakınlaştırma düğmeleriyle aynıdır. Liste ui.json'dadır (MapViews); açık görünümün düğmesi seçili görünür, tekrar dokununca kapanır.
    public sealed class MapViewButtons
    {
        public const string Resources = "resources";
        public const string Economy = "economy";

        private const float IconStroke = 2f;

        private readonly List<GameButton> _buttons = new List<GameButton>();
        private readonly List<MapViewData> _views;
        private readonly Action _changed;

        public MapViewButtons(VisualElement frame, GameSession session, Action changed)
        {
            _views = session.Ui.MapViews;
            _changed = changed;

            VisualElement list = UiBuilder.Box(frame, "gw-map-views");
            list.pickingMode = PickingMode.Ignore;
            foreach (MapViewData view in _views)
            {
                string key = view.Key;
                // Dokunma alanı görünen düğmeden geniş, gerçek bir kutudur.
                MetalPanel hitArea = new MetalPanel().WithGradient(UiColors.Clear, UiColors.Clear).WithClick(() => Toggle(key));
                hitArea.AddToClassList("gw-map-view-hit");
                list.Add(hitArea);

                GameButton button = new GameButton(ButtonSize.Normal, ButtonTone.Metal, UiBuilder.NoAction).AsSquare();
                button.pickingMode = PickingMode.Ignore;
                button.AddIcon(session.Icons.Get(view.Icon), IconStroke);
                hitArea.Add(button);
                _buttons.Add(button);
            }
        }

        // Açık görünümün anahtarı; hiçbiri açık değilse null.
        public string Active { get; private set; }

        public void Toggle(string key)
        {
            Active = Active == key ? null : key;
            for (int i = 0; i < _buttons.Count; i++)
            {
                _buttons[i].SetSelected(_views[i].Key == Active);
            }

            Debug.Log("GeoWarUi map view=" + (Active ?? "none"));
            _changed();
        }
    }
}
