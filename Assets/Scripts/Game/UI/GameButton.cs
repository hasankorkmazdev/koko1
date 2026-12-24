using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    public enum ButtonSize
    {
        Xs,
        Small,
        Normal,
        Large
    }

    // Metal normal işlem, altın ana işlem, kırmızı geri alınamayan işlem.
    public enum ButtonTone
    {
        Metal,
        Gold,
        Danger
    }

    // Bütün ekranların ortak düğmesi: simgeli, yazılı veya ikisi birden. Ölçüler GeoWar.uss içindeki gw-btn sınıflarındadır; ekranlar yalnızca genişliği ve boşluğu belirler.
    // Alt şerit, sekmeler, liste satırları ve ana menünün büyük düğmeleri bu yapıyı kullanmaz.
    public sealed class GameButton : MetalPanel
    {
        private const string BaseClass = "gw-btn";
        private const string SquareClass = "gw-btn-square";
        private const string IconClass = "gw-btn-icon";
        private const string GoldClass = "gw-btn-gold";
        private const string DangerClass = "gw-btn-danger";
        private const string SelectedClass = "gw-btn-selected";

        // ButtonSize sırasıyla.
        private static readonly string[] SizeClasses = { "gw-btn-xs", "gw-btn-s", "gw-btn-m", "gw-btn-l" };
        private static readonly float[] TouchMargins = { 4f, 6f, 6f, 2f };

        private static readonly Color DisabledFill = UiColors.Hex("#2C2B20");
        private static readonly Color DisabledContent = UiColors.Hex("#B5AE92");

        private readonly ButtonTone _tone;
        private readonly VisualElement _touchArea;
        private IconElement _icon;
        private VisualElement _image;
        private Label _label;
        private bool _isAvailable = true;
        private bool _isSelected;

        public GameButton(ButtonSize size, ButtonTone tone, Action click)
        {
            _tone = tone;
            AddToClassList(BaseClass);
            AddToClassList(SizeClasses[(int)size]);
            _touchArea = UiBuilder.Passive(this, "gw-btn-touch");
            WithTouchMargin(0f, TouchMargins[(int)size]);
            WithClick(click);
            ApplyLook();
        }

        // Yazısız düğme: eni boyuna eşittir.
        public GameButton AsSquare()
        {
            AddToClassList(SquareClass);
            return this;
        }

        // Dokunma alanının görünenden taşan payı. Yan yana duran düğmelerde aradaki boşluğun yarısını geçmemelidir.
        // UI Toolkit düğmenin kutusu dışına bakmadığı için görünmeyen bir çocuk kutuyu o kadar büyütür.
        public GameButton WithTouchMargin(float x, float y)
        {
            WithHitOutset(x, y);
            _touchArea.style.left = -x;
            _touchArea.style.right = -x;
            _touchArea.style.top = -y;
            _touchArea.style.bottom = -y;
            return this;
        }

        public IconElement AddIcon(List<PathCommand> path, float strokeWidth, bool filled = false)
        {
            _icon = new IconElement(path, UiColors.Text, strokeWidth, filled);
            _icon.AddToClassList(IconClass);
            Add(_icon);
            ApplyLook();
            return _icon;
        }

        // Tek renkli görsel; rengini düğmeden alır.
        public void AddFlatImage(VisualElement image)
        {
            _image = image;
            AddImage(image);
            ApplyLook();
        }

        // Kendi renklerini koruyan görsel.
        public void AddImage(VisualElement image)
        {
            image.AddToClassList(IconClass);
            Add(image);
        }

        public Label AddText(string text)
        {
            _label = UiBuilder.Text(this, text, "gw-f-oswald-700");
            ApplyLook();
            return _label;
        }

        // Seçili düğmenin çerçevesi, yazısı ve simgesi altındır.
        public void SetSelected(bool isSelected)
        {
            if (_isSelected != isSelected)
            {
                _isSelected = isSelected;
                ApplyLook();
            }
        }

        // Yalnızca görünümü değiştirir; dokunuş yine gelir, komut kendi denetimini yapar.
        public void SetAvailable(bool isAvailable)
        {
            if (_isAvailable != isAvailable)
            {
                _isAvailable = isAvailable;
                ApplyLook();
            }
        }

        private void ApplyLook()
        {
            EnableInClassList(GoldClass, _isAvailable && _tone == ButtonTone.Gold);
            EnableInClassList(DangerClass, _isAvailable && _tone == ButtonTone.Danger);
            EnableInClassList(SelectedClass, _isSelected);
            Color content = ApplyFill();
            if (_isSelected)
            {
                content = UiColors.Gold;
            }

            if (_label != null)
            {
                _label.style.color = content;
            }

            if (_icon != null)
            {
                _icon.SetColor(content);
            }

            if (_image != null)
            {
                _image.style.unityBackgroundImageTintColor = content;
            }
        }

        // Zemini boyar, üstündeki yazının ve simgenin rengini döndürür.
        private Color ApplyFill()
        {
            if (!_isAvailable)
            {
                WithGradient(DisabledFill, DisabledFill).WithInsets(UiColors.Clear, UiColors.Clear);
                return DisabledContent;
            }

            switch (_tone)
            {
                case ButtonTone.Gold:
                    WithGradient(UiColors.ActiveTop, UiColors.ActiveBottom).WithInsets(UiColors.ActiveInset, UiColors.Clear);
                    return UiColors.DarkText;
                case ButtonTone.Danger:
                    WithGradient(UiColors.DangerTop, UiColors.DangerBottom).WithInsets(UiColors.DangerInset, UiColors.Clear);
                    return Color.white;
                default:
                    WithGradient(UiColors.ButtonTop, UiColors.ButtonBottom).WithInsets(UiColors.ButtonInset, UiColors.Clear);
                    return UiColors.Text;
            }
        }
    }
}
