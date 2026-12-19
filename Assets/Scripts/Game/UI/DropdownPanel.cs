using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Düğmenin hemen altında açılan liste. Dışına dokununca kapanır.
    public sealed class DropdownPanel
    {
        private readonly VisualElement _root;
        private readonly VisualElement _scrim;

        public readonly VisualElement Content;

        public bool IsOpen { get; private set; }

        public DropdownPanel(VisualElement root, params string[] classes)
        {
            _root = root;
            _scrim = new MetalPanel().WithGradient(UiColors.Clear, UiColors.Clear).WithClick(Close);
            _scrim.AddToClassList("gw-layer");
            root.Add(_scrim);
            Content = UiBuilder.Box(root, classes);
            Close();
        }

        public void Open(VisualElement button)
        {
            Rect bounds = button.worldBound;
            Vector2 corner = _root.WorldToLocal(new Vector2(bounds.xMin, bounds.yMax));
            Content.style.left = corner.x;
            Content.style.top = corner.y;
            SetOpen(true);
        }

        public void Close()
        {
            SetOpen(false);
        }

        private void SetOpen(bool open)
        {
            IsOpen = open;
            _scrim.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            Content.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
