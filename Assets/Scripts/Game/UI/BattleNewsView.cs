using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Biten savaşın kısa haberi: üst barın altında birkaç saniye durur. Oyunu durdurmaz, dokunuşu tutmaz.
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

        private void Add(BattleNews news)
        {
            bool isGood = news.Outcome == BattleOutcome.CityTaken || news.Outcome == BattleOutcome.CityHeld;
            Color color = isGood ? UiColors.Good : UiColors.Warn;
            VisualElement box = UiBuilder.Passive(_list, "gw-news-item");
            UiBuilder.SetBorder(box, color);

            var icon = new IconElement(_session.Icons.Get("swords"), color, IconStroke);
            icon.AddToClassList("gw-news-icon");
            box.Add(icon);
            VisualElement text = UiBuilder.Passive(box, "gw-news-text");
            UiBuilder.Text(text, BattleText.Outcome(_session, news), "gw-news-title", "gw-f-700");
            UiBuilder.Text(text, "Kayıp: " + BattleText.Losses(_session, news), "gw-news-detail");
            box.schedule.Execute(box.RemoveFromHierarchy).StartingIn(ShownMilliseconds);
            Debug.Log("GeoWarUi battle news city=" + news.City + " outcome=" + news.Outcome + " people=" + news.LostPeople);
        }
    }
}
