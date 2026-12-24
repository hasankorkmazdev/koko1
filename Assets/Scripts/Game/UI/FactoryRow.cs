using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Fabrikalar ekranlarının satırı: görsel, ad, durum ve gerekiyorsa sağda işin düğmesi. Satırın kendisine dokunmak ayrıntıyı açar.
    public sealed class FactoryRow
    {
        public const float IconStroke = 2f;
        private const string OpenIcon = "back";

        private static readonly Color Fill = UiColors.Hex("#14130C");
        private static readonly Color Border = UiColors.Hex("#3A392A");
        private static readonly Color ReadyBorder = UiColors.Hex("#3F6F94");

        private readonly GameSession _session;
        private readonly VisualElement _root;
        private readonly VisualElement _iconHolder;
        private readonly VisualElement _buildingMark;
        private readonly VisualElement _upgradingMark;
        private readonly VisualElement _demolishingMark;
        private readonly Label _name;
        private readonly Label _note;
        private readonly GameButton _button;
        private readonly VisualElement _buttonIconHolder;
        private readonly Label _buttonLabel;
        private readonly VisualElement _chevron;

        private object _shownIcon;
        private string _shownButtonIcon;
        private Action _act = UiBuilder.NoAction;

        public FactoryRow(VisualElement parent, GameSession session, Action open)
        {
            _session = session;
            _root = UiBuilder.Passive(parent, "gw-factory-row");

            MetalPanel body = MakeBody(_root, open, "gw-factory-open");
            VisualElement iconBox = UiBuilder.Passive(body, "gw-factory-icon");
            _iconHolder = UiBuilder.Passive(iconBox, "gw-layer");
            _buildingMark = AddMark(iconBox, session.Icons.CreateConstructionStatusIcon(), "gw-factory-mark-building");
            _upgradingMark = AddMark(iconBox, session.Icons.CreateResearchStatusIcon(), "gw-factory-mark-upgrading");
            _demolishingMark = AddMark(iconBox, session.Icons.CreateDemolishStatusIcon(), "gw-factory-mark-demolishing");
            SetMarks(false, false, false);
            VisualElement text = UiBuilder.Passive(body, "gw-info-row-text");
            _name = UiBuilder.Text(text, "", "gw-factory-name", "gw-f-600");
            _note = UiBuilder.Text(text, "", "gw-factory-note");

            _button = new GameButton(ButtonSize.Normal, ButtonTone.Metal, () => _act());
            _button.AddToClassList("gw-factory-button");
            _root.Add(_button);
            _buttonIconHolder = UiBuilder.Passive(_button, "gw-btn-icon");
            _buttonLabel = _button.AddText("");
            _chevron = AddChevron(_root, session);
        }

        private static VisualElement AddMark(VisualElement parent, VisualElement icon, string className)
        {
            VisualElement mark = UiBuilder.Passive(parent, "gw-factory-mark", className);
            icon.AddToClassList("gw-factory-mark-icon");
            mark.Add(icon);
            return mark;
        }

        // Satır bir türün bütün tesislerini anlatır; inşaat, AR-GE ve yıkım işaretleri birlikte görünebilir.
        public void SetMarks(bool isBuilding, bool isUpgrading, bool isDemolishing)
        {
            _buildingMark.style.display = isBuilding ? DisplayStyle.Flex : DisplayStyle.None;
            _upgradingMark.style.display = isUpgrading ? DisplayStyle.Flex : DisplayStyle.None;
            _demolishingMark.style.display = isDemolishing ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Satırın dokunulan zemini.
        public static MetalPanel MakeBody(VisualElement parent, Action open, string className)
        {
            MetalPanel body = new MetalPanel().WithGradient(Fill, Fill).WithClick(open);
            body.AddToClassList(className);
            parent.Add(body);
            return body;
        }

        // Ayrıntısı olan satırın sağındaki ok; geri okunun ters çevrilmişidir.
        public static VisualElement AddChevron(VisualElement parent, GameSession session)
        {
            var chevron = new IconElement(session.Icons.Get(OpenIcon), UiColors.Text, IconStroke);
            chevron.AddToClassList("gw-factory-chevron");
            parent.Add(chevron);
            return chevron;
        }

        public static Color BorderOf(bool isStopped, bool isReady)
        {
            return isStopped ? UiColors.Alarm : isReady ? ReadyBorder : Border;
        }

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Satırlar her gün yeniden doldurulur; aynı simge yeniden kurulmaz.
        public void SetIcon(object key, Func<VisualElement> create)
        {
            if (!Equals(_shownIcon, key))
            {
                _shownIcon = key;
                Fit(_iconHolder, create());
            }
        }

        public void SetText(string name, string note, Color border)
        {
            _name.text = name;
            _note.text = note;
            UiBuilder.SetBorder(_root, border);
        }

        // Eksik kaynağın düğmesi Pazar'ı o kaynakla açar.
        public void ShowMarketButton(Action act)
        {
            ShowButton("chart", UiColors.Text, false, "Pazar", act);
        }

        public void ShowUpgradeButton(Action act)
        {
            ShowButton("upgrade", UiColors.Gold, true, "Geliştir", act);
        }

        public void HideButton()
        {
            SetButtonVisible(false);
        }

        private void ShowButton(string iconKey, Color iconColor, bool filled, string label, Action act)
        {
            _act = act;
            _buttonLabel.text = label;
            SetButtonVisible(true);
            if (_shownButtonIcon != iconKey)
            {
                _shownButtonIcon = iconKey;
                Fit(_buttonIconHolder, new IconElement(_session.Icons.Get(iconKey), iconColor, filled ? 0f : IconStroke, filled));
            }
        }

        private void SetButtonVisible(bool visible)
        {
            _button.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            _chevron.style.display = visible ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private static void Fit(VisualElement holder, VisualElement icon)
        {
            holder.Clear();
            icon.AddToClassList("gw-layer");
            holder.Add(icon);
        }
    }
}
