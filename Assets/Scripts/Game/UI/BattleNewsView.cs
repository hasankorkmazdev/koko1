using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Biten savaşın, yapılan barışın ve düşen ülkenin kısa haberi: üst barın altında birkaç saniye durur. Oyunu durdurmaz, dokunuşu tutmaz.
    public sealed class BattleNewsView
    {
        private const long ShownMilliseconds = 7000;
        private const float IconStroke = 2f;

        private readonly GameSession _session;
        private readonly VisualElement _list;

        public BattleNewsView(VisualElement frame, GameSession session)
        {
            _session = session;
            _list = UiBuilder.Passive(frame, "gw-news");
        }

        public void Show(List<BattleNews> news)
        {
            foreach (BattleNews item in news)
            {
                Add(item);
            }
        }

        public void ShowFall(CountryFall fall)
        {
            bool isOurs = fall.Conqueror == _session.Player;
            string owner = isOurs ? "sana" : _session.CountryTitle(fall.Conqueror) + " yönetimine";
            string what = fall.Cities > 0 ? "Kalan " + fall.Cities + " şehri, hazinesi ve stoğu " : "Hazinesi ve stoğu ";
            Add(_session.CountryTitle(fall.Country) + " düştü", what + owner + " geçti.", isOurs ? UiColors.Good : UiColors.Gold);
            Debug.Log("GeoWarUi country fell country=" + _session.CountryKey(fall.Country) + " conqueror=" + _session.CountryKey(fall.Conqueror) + " cities=" + fall.Cities);
        }

        // Haraçlı barış; ödeyen taraf ülke paneline yazılan haraçtan okunur.
        public void ShowTribute(int country)
        {
            bool isReceived = Tributes.Find(_session.World, country, _session.Player) != null;
            Add(_session.CountryTitle(country) + " ile barış yapıldı", (isReceived ? "Sana " : "Ona ") + _session.Definition.Balance.TributeDays + " gün haraç "
                + (isReceived ? "ödeyecek." : "ödeyeceksin."), isReceived ? UiColors.Good : UiColors.Gold);
        }

        public void ShowSurrender(int country, int cities)
        {
            Add(_session.CountryTitle(country) + " teslim oldu", cities + " şehir senin oldu, ordusu dağıldı.", UiColors.Good);
        }

        private void Add(BattleNews news)
        {
            bool isGood = news.Outcome == BattleOutcome.CityTaken || news.Outcome == BattleOutcome.CityHeld;
            string loot = BattleText.Loot(_session, news);
            string detail = "Kayıp: " + BattleText.Losses(_session, news) + (loot.Length > 0 ? "\nGanimet: " + loot : "");
            Add(BattleText.Outcome(_session, news), detail, isGood ? UiColors.Good : UiColors.Warn);
            Debug.Log("GeoWarUi battle news city=" + news.City + " outcome=" + news.Outcome + " people=" + news.LostPeople);
        }

        private void Add(string title, string detail, Color color)
        {
            VisualElement box = UiBuilder.Passive(_list, "gw-news-item");
            UiBuilder.SetBorder(box, color);

            var icon = new IconElement(_session.Icons.Get("swords"), color, IconStroke);
            icon.AddToClassList("gw-news-icon");
            box.Add(icon);
            VisualElement text = UiBuilder.Passive(box, "gw-news-text");
            UiBuilder.Text(text, title, "gw-news-title", "gw-f-700");
            UiBuilder.Text(text, detail, "gw-news-detail");
            box.schedule.Execute(box.RemoveFromHierarchy).StartingIn(ShownMilliseconds);
        }
    }
}
