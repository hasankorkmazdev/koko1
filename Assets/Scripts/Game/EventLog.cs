using System;

namespace GeoWar.Game
{
    public enum GameEventKind : byte
    {
        CityTaken,
        CityLost,
        CountryFell,
        CountryConquered,
        PlayerFell,
        Rebellion,
        FacilityReady
    }

    // Olay akışının bir satırı.
    public readonly struct GameEvent
    {
        public readonly GameEventKind Kind;
        public readonly int Day;
        public readonly string Title;
        public readonly string Detail;

        public GameEvent(GameEventKind kind, int day, string title, string detail)
        {
            Kind = kind;
            Day = day;
            Title = title;
            Detail = detail;
        }
    }

    // Oyuncuya gösterilen son olaylar. Yer baştan ayrılır; sınır dolunca yeni olay en eskisinin yerine yazılır.
    public sealed class EventLog
    {
        private readonly GameEvent[] _items;
        private int _next;

        public EventLog(int limit)
        {
            _items = new GameEvent[limit];
        }

        public int Limit
        {
            get { return _items.Length; }
        }

        // Oyunun başından beri yazılan olay sayısı, silinenler dahil. Akış kaç yeni olay geldiğini buradan bulur.
        public int Total { get; private set; }

        public int Count
        {
            get { return Math.Min(Total, _items.Length); }
        }

        public void Add(GameEvent item)
        {
            _items[_next] = item;
            _next = (_next + 1) % _items.Length;
            Total++;
        }

        // 0 en yeni olaydır.
        public GameEvent Newest(int age)
        {
            return _items[(_next - 1 - age + _items.Length + _items.Length) % _items.Length];
        }
    }
}
