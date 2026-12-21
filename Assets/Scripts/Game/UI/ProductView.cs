using System;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Şehir panelinde üretilen ürüne dokununca açılan küçük pencere: çok ürünlü fabrikanın ne üreteceği buradan seçilir.
    // Satıra dokununca ürün hemen değişir ve pencere kapanır.
    public sealed class ProductView : WindowBase
    {
        private const int NoSlot = -1;
        private const float IconStroke = 2f;

        private static readonly Color SelectedFill = UiColors.Hex("#3D3B2A");
        private static readonly Color RowBorder = UiColors.Hex("#3A392A");

        private readonly GameSession _session;
        private readonly FacilityText _text;
        private readonly Action _changed;
        private readonly VisualElement _rows;

        private int _slot = NoSlot;

        public ProductView(VisualElement frame, GameSession session, FacilityText text, Action changed)
            : base(frame, session, WindowKind.Popup, "ÜRÜN", "gw-tax")
        {
            _session = session;
            _text = text;
            _changed = changed;

            _rows = UiBuilder.Passive(Root, "gw-tax-body");
        }

        public void Open(int slot)
        {
            if (!_session.CanChooseProduct(slot))
            {
                return;
            }

            _slot = slot;
            int building = _session.World.FacilityBuilding[slot];
            SetBuildingIcon(building);
            SetSubtitle(_session.BuildingViews[building].Name);
            BuildRows();

            Show();
            Debug.Log("GeoWarUi product open slot=" + slot);
        }

        protected override void OnClosing()
        {
            _slot = NoSlot;
        }

        // Gün bitince çağrılır: şehir isyanla elden çıkarsa pencere kapanır.
        protected override void RefreshContent()
        {
            if (!_session.CanChooseProduct(_slot))
            {
                Close();
            }
        }

        private void BuildRows()
        {
            _rows.Clear();
            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            int building = world.FacilityBuilding[_slot];
            for (int i = definition.BuildingRecipeStart[building]; i < definition.BuildingRecipeStart[building + 1]; i++)
            {
                AddRow(building, definition.BuildingRecipes[i], world.FacilityLevel[_slot], world.FacilityRecipe[_slot]);
            }
        }

        private void AddRow(int building, int recipe, int level, int current)
        {
            bool isCurrent = recipe == current;
            Color fill = isCurrent ? SelectedFill : UiColors.Well;
            MetalPanel row = new MetalPanel().WithGradient(fill, fill).WithClick(() => Choose(recipe));
            row.AddToClassList("gw-product-row");
            UiBuilder.SetBorder(row, isCurrent ? UiColors.Gold : RowBorder);
            _rows.Add(row);

            ResourceViewData view = _session.ResourceViews[_text.ProductResource(recipe)];
            VisualElement icon = _session.Icons.CreateResourceIcon(view, IconStroke);
            icon.AddToClassList("gw-product-row-icon");
            row.Add(icon);

            VisualElement text = UiBuilder.Passive(row, "gw-product-row-text");
            UiBuilder.Text(text, view.Name, "gw-product-row-name", "gw-f-700");
            new RecipeLine(text, _session, _text).ShowRecipe(building, recipe, level, EconomyDefinition.Permille);

            Label rate = UiBuilder.Text(row, _text.RateAmount(building, recipe, level), "gw-product-row-rate", "gw-f-700");
            rate.style.color = isCurrent ? UiColors.Gold : UiColors.Text;
        }

        private void Choose(int recipe)
        {
            int slot = _slot;
            if (slot != NoSlot && _session.SetRecipe(slot, recipe))
            {
                Debug.Log("GeoWarUi product slot=" + slot + " recipe=" + _session.Definition.RecipeKeys[recipe]);
                Close();
                _changed();
            }
        }
    }
}
