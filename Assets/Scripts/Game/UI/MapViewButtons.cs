using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Sağ alttaki harita görünümleri; düğmeleri yakınlaştırma düğmeleriyle aynıdır. Liste ui.json'dadır (MapViews); açık görünümün düğmesi altındır, tekrar dokununca kapanır.
    public sealed class MapViewButtons
    {
        public const string Resources = "resources";

        private const float IconStroke = 2f;

        private readonly List<MetalPanel> _buttons = new List<MetalPanel>();
        private readonly List<IconElement> _icons = new List<IconElement>();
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

                MetalPanel button = UiBuilder.MetalButton();
                button.pickingMode = PickingMode.Ignore;
                button.AddToClassList("gw-map-view-button");
                hitArea.Add(button);

                var icon = new IconElement(session.Icons.Get(view.Icon), UiColors.Text, IconStroke);
                icon.AddToClassList("gw-zoom-icon");
                button.Add(icon);

                _buttons.Add(button);
                _icons.Add(icon);
            }
        }

        // Açık görünümün anahtarı; hiçbiri açık değilse null.
        public string Active { get; private set; }

        public void Toggle(string key)
        {
            Active = Active == key ? null : key;
            for (int i = 0; i < _buttons.Count; i++)
            {
                bool active = _views[i].Key == Active;
                _buttons[i]
                    .WithGradient(active ? UiColors.ActiveTop : UiColors.ButtonTop, active ? UiColors.ActiveBottom : UiColors.ButtonBottom)
                    .WithInsets(active ? UiColors.ActiveInset : UiColors.ButtonInset, UiColors.Clear);

                _icons[i].SetColor(active ? UiColors.DarkText : UiColors.Text);
            }

            Debug.Log("GeoWarUi map view=" + (Active ?? "none"));
            _changed();
        }
    }
}
