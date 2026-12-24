using System;
using GeoWar.Simulation;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Üretimin akışı; reçete gösteren her ekran bunu kullanır.
    // Girdiler alt alta durur; çıktı sağlarındadır ve onlara göre dikeyde ortalanır: "→ x300 Çelik / gün".
    // Miktarlar reçeteden gelir; günlüktür ve verilen seviyenindir.
    public sealed class RecipeLine
    {
        private const float IconStroke = 2f;
        private const string Arrow = "→";
        private const string CountSign = "x";

        private readonly GameSession _session;
        private readonly FacilityText _text;
        private readonly VisualElement _root;
        private readonly VisualElement _inputs;
        private readonly VisualElement _output;

        public RecipeLine(VisualElement parent, GameSession session, FacilityText text)
        {
            _session = session;
            _text = text;
            _root = UiBuilder.Passive(parent, "gw-builder-flow");
            _inputs = UiBuilder.Passive(_root, "gw-builder-flow-inputs");
            _output = UiBuilder.Passive(_root, "gw-builder-flow-output");
        }

        // Madenin üretimi şehirdeki yatağın yoğunluğuna, kurulu fabrikanınki entegre bonusuna bağlıdır.
        // chooseProduct verilirse üretilen ürün düğme olur ve dokununca çağrılır.
        public void ShowRecipe(int building, int recipe, int level, int depositPermille, Action chooseProduct = null, int kombinaPermille = 0)
        {
            Clear();
            EconomyDefinition definition = _session.Definition;
            int first = definition.InputStart[recipe];
            int end = definition.InputStart[recipe + 1];
            for (int input = first; input < end; input++)
            {
                ResourceViewData view = _session.ResourceViews[definition.InputResource[input]];
                AddItem(
                    _inputs,
                    null,
                    _session.Icons.CreateResourceIcon(view, IconStroke),
                    _text.InputAmount(input, level),
                    view.Name);
            }

            if (first == end)
            {
                UiBuilder.Text(AddItem(_inputs), "Girdi istemez", "gw-muted");
            }

            int product = _text.ProductResource(recipe);
            bool isEnergy = product == FacilityText.NoResource;
            VisualElement icon = isEnergy
                ? CreateIcon(_session.BuildingViews[building].ProducesIcon)
                : _session.Icons.CreateResourceIcon(_session.ResourceViews[product], IconStroke);
            VisualElement made = AddItem(
                _output,
                Arrow,
                icon,
                _text.DailyAmount(recipe, level, depositPermille, kombinaPermille),
                isEnergy ? "Enerji" : _session.ResourceViews[product].Name,
                chooseProduct,
                isEnergy ? "" : CountSign);

            // MW zaten bir hızdır; güne bölünmez.
            if (!isEnergy)
            {
                UiBuilder.Text(made, "/ gün", "gw-builder-flow-sign");
            }

            _root.style.display = DisplayStyle.Flex;
        }

        // Reçetesi olmayan tesis: sevkiyat veya henüz tasarlanmamış. Simge verilmemişse yalnızca yazı durur.
        public void ShowText(string iconKey, string text)
        {
            Clear();
            AddItem(_inputs, null, string.IsNullOrEmpty(iconKey) ? null : CreateIcon(iconKey), null, text);
            _root.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            _root.style.display = DisplayStyle.None;
        }

        private void Clear()
        {
            _inputs.Clear();
            _output.Clear();
        }

        private VisualElement CreateIcon(string key)
        {
            return new IconElement(_session.Icons.Get(key), UiColors.Gold, IconStroke);
        }

        private static VisualElement AddItem(VisualElement row)
        {
            return UiBuilder.Passive(row, "gw-builder-flow-item");
        }

        private static VisualElement AddItem(VisualElement row, string sign, VisualElement icon, string amount, string name, Action click = null, string countSign = CountSign)
        {
            VisualElement item = AddItem(row);
            if (sign != null)
            {
                UiBuilder.Text(item, sign, "gw-builder-flow-sign");
            }

            if (click != null)
            {
                MetalPanel button = UiBuilder.MetalButton().WithClick(click);
                button.AddToClassList("gw-builder-flow-button");
                item.Add(button);
                item = button;
            }

            if (icon != null)
            {
                icon.AddToClassList("gw-builder-flow-icon");
                item.Add(icon);
            }

            if (amount != null)
            {
                UiBuilder.Text(item, countSign + amount, "gw-builder-flow-amount", "gw-f-700");
            }

            UiBuilder.Text(item, name, "gw-builder-flow-name");
            return item;
        }
    }
}
