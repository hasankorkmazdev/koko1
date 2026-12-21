using System;
using GeoWar.Map;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Seçili birlikler için dokunulan şehrin hemen üstünde duran küçük balon: yolun uzunluğu, süresi ve Gönder düğmesi; düşman şehrinde düğme Saldır olur ve yol saldırılacak komşuya kadar sayılır.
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
        private readonly Label _send;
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
            _send = UiBuilder.Text(button, "", "gw-f-700");
        }

        public void Show(MarchPlan plan, int target)
        {
            _target = target;
            _comesFromAbove = plan.Route.Length > 1
                && _session.CityPoint(plan.Route[plan.Route.Length - 2]).y > _session.CityPoint(target).y;
            _city.text = _session.Map.ProvinceNames[target];
            _send.text = _session.IsOwnProvince(target) ? "Gönder" : "Saldır";
            _detail.text = plan.Km > 0 ? NumberFormat.Grouped(plan.Km) + " km · " + plan.Days + " gün" : plan.IsAttack ? "Savaş hemen başlar" : "Hemen geri döner";
            string training = plan.InTraining > 0 ? plan.InTraining + " birlik eğitimde, kalır" : "";
            string fighting = plan.InBattle > 0 ? plan.InBattle + " birlik savaşta, kalır" : "";
            _note.text = training + (training.Length > 0 && fighting.Length > 0 ? "\n" : "") + fighting;
            _note.style.display = _note.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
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

            Vector2 city = _session.CityPoint(_target);
            float cityX = MapLayout.ViewWidth * 0.5f + (city.x - center.x) * zoom;
            float cityY = MapLayout.ViewHeight * 0.5f - (city.y - center.y) * zoom;
            float half = PopupWidth * 0.5f;
            float inside = Mathf.Clamp(cityX, freeLeft + EdgeGap + half, MapLayout.ViewWidth - EdgeGap - half);
            float x = Mathf.Clamp(inside, cityX - half, cityX + half);
            bool below = cityY < MinCityY || (_comesFromAbove && cityY < MapLayout.ViewHeight - BottomRoom);
            _anchor.EnableInClassList(BelowClass, below);
            _anchor.style.translate = new Translate(x, below ? cityY + CityGap : cityY - CityGap);
        }
    }
}
