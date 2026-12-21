using System;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    public enum WindowKind : byte
    {
        // Alt şeridin üstünde durur, haritanın üst kısmı açık kalır.
        Panel,

        // Haritanın solundaki ince tablo.
        Side,

        // Haritayı kapatan tam ekran.
        Screen,

        // Arkasını karartır, dışına dokununca da kapanır.
        Popup
    }

    // Bütün pencerelerin ortak temeli. Çerçeve, başlık, kapatma düğmesi, geri hareketi ve günlük yenileme buradadır;
    // pencere yalnızca kendi içeriğini kurar.
    // Kapatma düğmesi her pencerede sağ üsttedir. Geri oku yalnızca başka bir pencerenin yerine açılanlarda bulunur ve ona döner.
    public abstract class WindowBase
    {
        private const float IconStroke = 2f;

        private readonly GameSession _session;
        private readonly VisualElement _scrim;
        private readonly Action _exit;
        private readonly VisualElement _back;
        private bool _hasBack;

        protected readonly MetalPanel Root;
        protected readonly Label Title;
        protected readonly Label Subtitle;

        // Başlığın solu: simge veya bayrak.
        protected readonly VisualElement Lead;

        public readonly WindowKind Kind;

        public bool IsOpen { get; private set; }

        // exit, kapatma düğmesinin yaptığı iştir; verilmezse yalnızca bu pencere kapanır.
        protected WindowBase(VisualElement frame, GameSession session, WindowKind kind, string title, string layoutClass = null, Action exit = null, bool hasBack = false)
        {
            _session = session;
            _exit = exit ?? Close;
            _hasBack = hasBack;
            Kind = kind;

            if (kind == WindowKind.Popup)
            {
                _scrim = new MetalPanel().WithGradient(UiColors.Clear, UiColors.Clear).WithClick(Close);
                _scrim.AddToClassList("gw-scrim");
                frame.Add(_scrim);
            }

            bool isScreen = kind == WindowKind.Screen;
            Root = new MetalPanel().WithGradient(isScreen ? UiBuilder.PanelBottom : UiBuilder.PanelTop, UiBuilder.PanelBottom).WithRivets();
            string kindClass = KindClass(kind);
            if (kindClass != null)
            {
                Root.AddToClassList(kindClass);
            }

            if (layoutClass != null)
            {
                Root.AddToClassList(layoutClass);
            }

            frame.Add(Root);
            SetVisible(false);

            VisualElement header = isScreen
                ? new MetalPanel().WithGradient(UiBuilder.PanelTop, UiColors.HeaderBottom)
                : new VisualElement { pickingMode = PickingMode.Ignore };
            header.AddToClassList("gw-window-header");
            Root.Add(header);

            if (hasBack)
            {
                _back = UiBuilder.HeaderButton(header, session, "back", "gw-back-icon", GoBack);
                _back.AddToClassList("gw-window-back");
            }

            Lead = UiBuilder.Passive(header, "gw-window-lead");
            VisualElement titles = UiBuilder.Passive(header, "gw-window-titles");
            Title = UiBuilder.Text(titles, title, "gw-tag", "gw-tag-small");
            Subtitle = UiBuilder.Text(titles, "", "gw-window-subtitle");
            SetSubtitle("");
            UiBuilder.HeaderButton(header, session, "close", "gw-close-icon", _exit);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            OnClosing();
            SetVisible(false);
        }

        // Geri oku olan pencere, dönülecek pencere yokken de açılabilir; o zaman ok gizlenir.
        protected void SetBack(bool hasBack)
        {
            _hasBack = hasBack;
            _back.style.display = hasBack ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Telefonun geri hareketi ve başlıktaki ok. Önceki pencere yoksa kapatma düğmesiyle aynı işi yapar.
        public virtual void GoBack()
        {
            if (_hasBack)
            {
                Close();
            }
            else
            {
                _exit();
            }
        }

        // Gün bitince ve içerik değişince çağrılır; her karede değil. Kapalı pencere iş yapmaz.
        public void Refresh()
        {
            if (IsOpen)
            {
                RefreshContent();
            }
        }

        protected abstract void RefreshContent();

        // Pencere kapanırken, gizlenmeden hemen önce.
        protected virtual void OnClosing()
        {
        }

        // Panel ve tablo kendi sırasında kalır: şehir el değiştirince panel, açık ekranın arkasında yenilenebilir.
        protected void Show()
        {
            IsOpen = true;
            if (Kind == WindowKind.Screen || Kind == WindowKind.Popup)
            {
                _scrim?.BringToFront();
                Root.BringToFront();
            }

            SetVisible(true);
        }

        protected void SetSubtitle(string text)
        {
            Subtitle.text = text;
            Subtitle.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        protected void ShowResourceTitle(int resource)
        {
            ResourceViewData view = _session.ResourceViews[resource];
            Title.text = NumberFormat.Upper(view.Name);
            SetIcon(_session.Icons.CreateResourceIcon(view, IconStroke));
        }

        // Adın solundaki simge. Her pencerede bulunur; şehir ve ülke panelinde yerinde bayrak durur.
        protected void SetIcon(VisualElement icon)
        {
            Lead.Clear();
            icon.AddToClassList("gw-window-icon");
            Lead.Add(icon);
        }

        protected void SetIcon(string key, bool filled = false)
        {
            SetIcon(new IconElement(_session.Icons.Get(key), UiColors.Gold, filled ? 0f : IconStroke, filled));
        }

        protected void SetBuildingIcon(int building)
        {
            SetIcon(_session.Icons.CreateBuildingIcon(_session.BuildingViews[building], UiColors.Gold, IconStroke));
        }

        private void SetVisible(bool visible)
        {
            DisplayStyle display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            Root.style.display = display;
            if (_scrim != null)
            {
                _scrim.style.display = display;
            }
        }

        private static string KindClass(WindowKind kind)
        {
            switch (kind)
            {
                case WindowKind.Panel: return "gw-panel";
                case WindowKind.Screen: return "gw-builder";
                case WindowKind.Popup: return "gw-popup";
                default: return null;
            }
        }
    }
}
