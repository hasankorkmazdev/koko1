using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Sol üstteki olay akışı: en yeni olay üstte, eskiler aşağı kaydırınca görünür. Süresi dolan satır silinir, olay yokken yer tutmaz.
    // Haritaya yalnızca kendi kutusunun üstünde engel olur. Yalnızca yeni olay gelince yenilenir.
    public sealed class EventFeedView
    {
        // GeoWar.uss içindeki .gw-event yüksekliğiyle aynıdır.
        private const float RowHeight = 28f;

        private sealed class Row
        {
            public VisualElement Box;
            public Label Title;
            public Label Detail;
            public Label Date;
            public float AddedAt;
        }

        private readonly GameSession _session;
        private readonly ScrollView _list;

        // Ekrandaki sırayla: ilk satır en yeni olaydır.
        private readonly List<Row> _rows = new List<Row>();

        // Süresi dolup gizlenen satırlar; yeni olay gelince yeniden kullanılır.
        private readonly Stack<Row> _spareRows = new Stack<Row>();
        private int _shownTotal;

        // Akışın göründüğü toplam süre; akış gizliyken ilerlemez.
        private float _shownSeconds;
        private bool _isCovered;

        public EventFeedView(VisualElement frame, GameSession session)
        {
            _session = session;
            _list = UiBuilder.VerticalScroll(frame, "gw-events");
            ApplyVisibility();
            Refresh();
        }

        // Birlik tablosu aynı yerde açılır; akış o sırada gizlenir. Her karede sorulur, değişmediyse iş yapmaz.
        public void SetCovered(bool isCovered)
        {
            if (_isCovered != isCovered)
            {
                _isCovered = isCovered;
                ApplyVisibility();
            }
        }

        // Süresi dolan satırları siler. En eski satır hep sonda olduğundan yalnızca sona bakılır.
        public void Tick(float deltaSeconds)
        {
            if (_isCovered || _rows.Count == 0)
            {
                return;
            }

            _shownSeconds += deltaSeconds;
            int before = _rows.Count;
            while (_rows.Count > 0 && _shownSeconds - _rows[_rows.Count - 1].AddedAt >= _session.Ui.EventLogSeconds)
            {
                Row expired = RemoveOldest();
                expired.Box.style.display = DisplayStyle.None;
                _spareRows.Push(expired);
            }

            if (_rows.Count == before)
            {
                return;
            }

            if (_rows.Count == 0)
            {
                _list.scrollOffset = Vector2.zero;
            }

            ApplyHeight();
            ApplyVisibility();
        }

        public void Refresh()
        {
            EventLog log = _session.Events;
            int added = Mathf.Min(log.Total - _shownTotal, log.Limit);
            if (added == 0)
            {
                return;
            }

            _shownTotal = log.Total;
            for (int age = added - 1; age >= 0; age--)
            {
                Fill(TakeTopRow(log.Limit), log.Newest(age));
            }

            ApplyHeight();

            // Eski olaylara bakan oyuncunun okuduğu satır yeni olayla aşağı kaymaz.
            if (_list.scrollOffset.y > 0f)
            {
                _list.scrollOffset += new Vector2(0f, added * RowHeight);
            }

            ApplyVisibility();
        }

        // Önce süresi dolmuş satır kullanılır, yoksa sınır dolana kadar satır kurulur; sonra en eski olayın satırı başa geçer.
        private Row TakeTopRow(int limit)
        {
            Row row;
            if (_spareRows.Count > 0)
            {
                row = _spareRows.Pop();
                row.Box.style.display = DisplayStyle.Flex;
            }
            else if (_rows.Count < limit)
            {
                row = BuildRow();
            }
            else
            {
                row = RemoveOldest();
            }

            row.AddedAt = _shownSeconds;
            _rows.Insert(0, row);
            row.Box.SendToBack();
            return row;
        }

        private Row RemoveOldest()
        {
            Row row = _rows[_rows.Count - 1];
            _rows.RemoveAt(_rows.Count - 1);
            return row;
        }

        private Row BuildRow()
        {
            VisualElement box = UiBuilder.Passive(_list, "gw-event");
            Label title = UiBuilder.Text(box, "", "gw-event-title", "gw-f-600");
            VisualElement line = UiBuilder.Passive(box, "gw-event-line");
            return new Row
            {
                Box = box,
                Title = title,
                Detail = UiBuilder.Text(line, "", "gw-event-detail"),
                Date = UiBuilder.Text(line, "", "gw-event-date")
            };
        }

        private void Fill(Row row, GameEvent item)
        {
            Color color = ColorOf(item.Kind);
            row.Box.style.borderLeftColor = color;
            row.Title.style.color = color;
            row.Title.text = item.Title;
            row.Detail.text = item.Detail;
            row.Date.text = _session.ShortDateText(item.Day);
        }

        private void ApplyHeight()
        {
            _list.style.height = Mathf.Min(_rows.Count, _session.Ui.EventLogVisible) * RowHeight;
        }

        private void ApplyVisibility()
        {
            _list.style.display = _rows.Count > 0 && !_isCovered ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static Color ColorOf(GameEventKind kind)
        {
            switch (kind)
            {
                case GameEventKind.CityTaken:
                case GameEventKind.CountryConquered:
                    return UiColors.Good;
                case GameEventKind.CityLost:
                    return UiColors.Warn;
                case GameEventKind.PlayerFell:
                case GameEventKind.Rebellion:
                    return UiColors.Alarm;
                case GameEventKind.FacilityReady:
                    return UiColors.FrameBlue;
                default:
                    return UiColors.Gold;
            }
        }
    }
}
