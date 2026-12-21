using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Birlik simgesinin hemen altında, simge genişliğinde duran dayanıklılık barı; sayı yazmaz.
    // Simgenin içine eklenir, genişliğini ondan alır.
    public sealed class EnduranceBar
    {
        private const int FullPercent = 100;
        private const int Hidden = -1;

        // Simgenin altında bara yer açar.
        private const string IconClass = "gw-endurance-icon";

        private readonly VisualElement _track;
        private readonly VisualElement _fill;
        private VisualElement _icon;
        private int _percent = Hidden;

        public EnduranceBar(VisualElement icon)
        {
            _track = UiBuilder.Passive(icon, "gw-endurance-bar");
            _track.style.display = DisplayStyle.None;
            _fill = UiBuilder.Passive(_track, "gw-bar-fill");
            _icon = icon;
        }

        // Haritadaki kutunun simgesi değişince bar yeni simgeye geçer.
        public void MoveTo(VisualElement icon)
        {
            _icon = icon;
            _icon.Add(_track);
            _icon.EnableInClassList(IconClass, _percent != Hidden);
        }

        // Yalnızca yüzde değişince bir şey yapar.
        public void Show(int percent)
        {
            if (percent == _percent)
            {
                return;
            }

            if (_percent == Hidden)
            {
                SetVisible(true);
            }

            _percent = percent;
            _fill.style.width = Length.Percent(percent);
            _fill.style.backgroundColor = ColorOf(percent);
        }

        public void Hide()
        {
            if (_percent != Hidden)
            {
                _percent = Hidden;
                SetVisible(false);
            }
        }

        // Yarısı biten dayanıklılık uyarı rengine döner.
        public static Color ColorOf(int percent)
        {
            return percent * 2 > FullPercent ? UiColors.Good : UiColors.Warn;
        }

        private void SetVisible(bool visible)
        {
            _track.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            _icon.EnableInClassList(IconClass, visible);
        }
    }
}
