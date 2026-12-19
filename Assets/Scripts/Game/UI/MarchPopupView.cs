using System;
using GeoWar.Map;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Seçili birlikler için dokunulan şehrin hemen üstünde duran küçük balon: yolun uzunluğu, süresi ve Gönder düğmesi.
    // Ok şehre yukarıdan geliyorsa yolu kapatmasın diye altta durur.
    // Haritayla birlikte kayar; oyunu durdurmaz, arkasını kapatmaz.
    public sealed class MarchPopupView
    {
        // GeoWar.uss içindeki gw-march-popup genişliğiyle aynıdır.
        private const float PopupWidth = 138f;
        private const float EdgeGap = 6f;

        // Şehrin adı açıkta kalır.
        private const float CityGap = 11f;

        // Üst bara yakın şehirde balon alta, alt şeride yakın şehirde üste açılır.
        private const float MinCityY = 222f;
        private const float BottomRoom = 130f;

        private const string BelowClass = "gw-march-anchor-below";

        private readonly GameSession _session;
        private readonly VisualElement _anchor;
        private readonly Label _city;
        private readonly Label _detail;
        private readonly Label _note;
        private int _target = MapHitTest.NotFound;
        private bool _comesFromAbove;

        public MarchPopupView(VisualElement parent, GameSession session, Action send)
        {
            _session = session;
            _anchor = UiBuilder.Passive(parent, "gw-march-anchor");
            _anchor.style.display = DisplayStyle.None;

            MetalPanel popup = new MetalPanel().WithGradient(UiBuilder.PanelTop, UiBuilder.PanelBottom);
            popup.AddToClassList("gw-march-popup");
            _anchor.Add(popup);
            VisualElement text = UiBuilder.Passive(popup, "gw-march-text");
            _city = UiBuilder.Text(text, "", "gw-march-city", "gw-f-700");
            _detail = UiBuilder.Text(text, "", "gw-march-detail");
            _note = UiBuilder.Text(text, "", "gw-march-note");

            MetalPanel button = UiBuilder.GoldButton().WithHitOutset(UiBuilder.SmallButtonHitOutset, UiBuilder.SmallButtonHitOutset).WithClick(send);
            button.AddToClassList("gw-march-send");
            popup.Add(button);
            UiBuilder.Text(button, "Gönder", "gw-f-700");
        }

        public void Show(MarchPlan plan, int target)
        {
            _target = target;
            _comesFromAbove = plan.Route.Length > 1
                && _session.Map.CenterY[plan.Route[plan.Route.Length - 2]] > _session.Map.CenterY[target];
            _city.text = _session.Map.ProvinceNames[target];
            _detail.text = plan.Km == 0 ? "Hemen geri döner" : NumberFormat.Grouped(plan.Km) + " km · " + plan.Days + " gün";
            _note.text = plan.InTraining + " birlik eğitimde, kalır";
            _note.style.display = plan.InTraining > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _anchor.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            _target = MapHitTest.NotFound;
            _anchor.style.display = DisplayStyle.None;
        }

        // freeLeft: soldaki tablonun kapattığı genişlik. Balon ona ve ekran kenarına girmez ama şehrin üstünden de ayrılmaz.
        public void UpdatePosition(Vector2 center, float zoom, float freeLeft)
        {
            if (_target == MapHitTest.NotFound)
            {
                return;
            }

            float cityX = MapLayout.ViewWidth * 0.5f + (_session.Map.CenterX[_target] - center.x) * zoom;
            float cityY = MapLayout.ViewHeight * 0.5f - (_session.Map.CenterY[_target] - center.y) * zoom;
            float half = PopupWidth * 0.5f;
            float inside = Mathf.Clamp(cityX, freeLeft + EdgeGap + half, MapLayout.ViewWidth - EdgeGap - half);
            float x = Mathf.Clamp(inside, cityX - half, cityX + half);
            bool below = cityY < MinCityY || (_comesFromAbove && cityY < MapLayout.ViewHeight - BottomRoom);
            _anchor.EnableInClassList(BelowClass, below);
            _anchor.style.translate = new Translate(x, below ? cityY + CityGap : cityY - CityGap);
        }
    }
}
