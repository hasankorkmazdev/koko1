using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Askeri ekranların ortak parçaları: kare kartlar, skor kutuları, sayı düğmeleri ve ekipman listesi.
    public static class UnitUiParts
    {
        public const string MinusSign = "−";
        public const string PlusSign = "+";

        private const int CardsPerRow = 3;
        private const int EquipmentPerRow = 2;
        private const float CardGap = 6f;
        private const float StrokeAdd = 2f;
        private const float StrokeArrow = 2.5f;
        private const float StrokeIcon = 1.6f;
        private const float StrokeScore = 2f;
        private const string UnusedEquipmentClass = "gw-template-equipment-unused";

        public static readonly Color Muted = UiColors.Hex("#B5AE92");
        public static readonly Color CardTop = UiColors.Hex("#25241A");
        public static readonly Color CellBorder = UiColors.Hex("#3A392A");
        public static readonly Color SelectedFill = UiColors.Hex("#3A3826");

        // Tıklaması olmayan kart henüz açılmamış bir işi gösterir.
        public static MetalPanel NewCard(Action click)
        {
            MetalPanel card = new MetalPanel().WithGradient(CardTop, UiColors.Well);
            if (click != null)
            {
                card.WithClick(click);
            }

            card.AddToClassList("gw-unit-card");
            return card;
        }

        public static MetalPanel AddCard(GameSession session, string title, Action click)
        {
            MetalPanel card = NewCard(click);
            var icon = new IconElement(session.Icons.Get("plus"), UiColors.Gold, StrokeAdd);
            icon.AddToClassList("gw-unit-card-plus");
            card.Add(icon);
            UiBuilder.Text(card, title, "gw-unit-card-name", "gw-f-600");
            return card;
        }

        public static MetalPanel TemplateCard(GameSession session, UnitTemplate template, string sub, Action click)
        {
            UnitStats stats = session.Military.StatsOf(template.Counts);
            MetalPanel card = NewCard(click);
            AddCardIcon(session, card, template.Icon, template.Color);
            UiBuilder.Text(card, session.UnitName(template), "gw-unit-card-name", "gw-f-600");
            UiBuilder.Text(card, sub, "gw-unit-card-sub");
            VisualElement scores = UiBuilder.Passive(card, "gw-unit-card-scores");
            AddScore(session, scores, "swords").text = Score(stats.AttackMilli);
            AddScore(session, scores, "shield").text = Score(stats.DefenseMilli);
            return card;
        }

        public static void AddCardIcon(GameSession session, VisualElement card, string key, string color)
        {
            VisualElement icon = session.Icons.CreateUnitIcon(key, color);
            icon.AddToClassList("gw-unit-card-icon");
            card.Add(icon);
        }

        public static Label AddScore(GameSession session, VisualElement parent, string iconKey)
        {
            VisualElement score = UiBuilder.Passive(parent, "gw-unit-score");
            var icon = new IconElement(session.Icons.Get(iconKey), Muted, StrokeScore);
            icon.AddToClassList("gw-unit-score-icon");
            score.Add(icon);
            return UiBuilder.Text(score, "", "gw-f-700");
        }

        // Kartlar üçerli satırlara dizilir; son satırın boş yerleri kart genişliği bozulmasın diye doldurulur.
        public static void LayCards(VisualElement page, List<VisualElement> cards)
        {
            VisualElement row = null;
            int cells = (cards.Count + CardsPerRow - 1) / CardsPerRow * CardsPerRow;
            for (int i = 0; i < cells; i++)
            {
                if (i % CardsPerRow == 0)
                {
                    row = UiBuilder.Passive(page, "gw-unit-row");
                }

                VisualElement cell = i < cards.Count ? cards[i] : UiBuilder.Passive(row, "gw-unit-card-space");
                cell.style.marginLeft = i % CardsPerRow == 0 ? 0f : CardGap;
                row.Add(cell);
            }
        }

        public static void MarkSelected(MetalPanel card, bool selected, Color top, Color bottom)
        {
            card.WithGradient(selected ? SelectedFill : top, selected ? SelectedFill : bottom);
            UiBuilder.SetBorder(card, selected ? UiColors.SelectedBorder : CellBorder);
        }

        // Açılır liste düğmesinin oku.
        public static void AddArrow(GameSession session, VisualElement button)
        {
            var arrow = new IconElement(session.Icons.Get("back"), UiColors.Gold, StrokeArrow);
            arrow.AddToClassList("gw-template-type-arrow");
            button.Add(arrow);
        }

        public static GameButton AddStepButton(VisualElement parent, string text, Action click)
        {
            GameButton button = new GameButton(ButtonSize.Large, ButtonTone.Metal, click).AsSquare();
            button.AddToClassList("gw-template-step");
            button.AddText(text);
            parent.Add(button);
            return button;
        }

        public static Label AddStat(VisualElement parent, string caption, VisualElement icon = null, string widthClass = null)
        {
            VisualElement box = UiBuilder.Passive(parent, "gw-template-stat");
            if (widthClass != null)
            {
                box.AddToClassList(widthClass);
            }

            UiBuilder.Text(box, caption, "gw-stat-caption");
            VisualElement line = UiBuilder.Passive(box, "gw-template-stat-line");
            if (icon != null)
            {
                icon.AddToClassList("gw-template-stat-icon");
                line.Add(icon);
            }

            return UiBuilder.Text(line, "", "gw-template-stat-value", "gw-f-700");
        }

        // Hız kutusu; birimi sayının yanında küçük yazar.
        public static Label AddSpeed(VisualElement parent, out Label unit)
        {
            Label speed = AddStat(parent, "Hız");
            unit = UiBuilder.Text(speed.parent, " km/gün", "gw-template-stat-unit");
            return speed;
        }

        // Birlik kurulurken stoktan alınacak her ürün yazar. Sayı değişince alt bölüm zıplamasın diye istenmeyen ürün de sönük durur.
        public static Label[] AddEquipment(GameSession session, VisualElement parent, string caption)
        {
            MilitaryDefinition military = session.Military;
            UiBuilder.Text(parent, caption, "gw-template-caption");
            VisualElement list = UiBuilder.Passive(parent, "gw-template-equipment");
            var values = new Label[military.EquipmentKeys.Length];
            VisualElement row = null;
            for (int i = 0; i < values.Length; i++)
            {
                if (i % EquipmentPerRow == 0)
                {
                    row = UiBuilder.Passive(list, "gw-template-equipment-row");
                }

                values[i] = AddEquipmentCell(session, row, i);
            }

            return values;
        }

        // Terhiste stoğa dönen ürünler: yalnızca dönenler yazar. Tek kalan ürünün yanı, sütun genişliği bozulmasın diye boş bırakılır.
        public static void AddReturnedEquipment(GameSession session, VisualElement parent, long[] milli)
        {
            VisualElement list = UiBuilder.Passive(parent, "gw-disband-equipment");
            VisualElement row = null;
            int shown = 0;
            for (int i = 0; i < milli.Length; i++)
            {
                if (milli[i] <= 0)
                {
                    continue;
                }

                if (shown % EquipmentPerRow == 0)
                {
                    row = UiBuilder.Passive(list, "gw-template-equipment-row");
                }

                AddEquipmentCell(session, row, i).text = PlusSign + NumberFormat.Amount(milli[i]);
                shown++;
            }

            for (; shown % EquipmentPerRow != 0; shown++)
            {
                UiBuilder.Passive(row, "gw-template-equipment-cell").style.backgroundColor = Color.clear;
            }
        }

        private static Label AddEquipmentCell(GameSession session, VisualElement row, int equipment)
        {
            MilitaryDefinition military = session.Military;
            VisualElement cell = UiBuilder.Passive(row, "gw-template-equipment-cell");
            VisualElement icon = ResourceIcon(session, military.EquipmentKeys[equipment]);
            icon.AddToClassList("gw-template-stat-icon");
            cell.Add(icon);
            UiBuilder.Text(cell, session.ResourceViews[military.EquipmentResources[equipment]].Name, "gw-template-equipment-name");
            return UiBuilder.Text(cell, "", "gw-template-equipment-value", "gw-f-700");
        }

        public static void ShowEquipment(Label value, string text, bool used)
        {
            value.text = text;
            value.parent.EnableInClassList(UnusedEquipmentClass, !used);
        }

        public static VisualElement ResourceIcon(GameSession session, string key)
        {
            return session.Icons.CreateResourceIcon(session.ResourceViews[session.Definition.ResourceIndex(key)], StrokeIcon);
        }

        public static string Score(long milli)
        {
            return NumberFormat.Compact(milli / EconomyDefinition.MilliPerUnit);
        }
    }
}
