using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using GeoWar.Map;

namespace GeoWar.Tools.Wiki
{
    // Oyunun kendi haritasından SVG çizer. Köşeler ortak bir ızgaraya oturtulur; komşu iller aynı köşelere düştüğü için arada boşluk kalmaz.
    public sealed class MapSvg
    {
        // MapLayout.LonScale ve LatScale ile aynıdır.
        private const float LonScale = 30f;
        private const float LatScale = 38.6f;
        private const double WorldGrid = 1.5;
        private const double DetailSteps = 700;
        private const double MarginShare = 0.04;

        // Dünya görünümü: Rusya'nın doğusu sığmaz, oyunun asıl bölgesi gösterilir.
        private const float West = 17f;
        private const float East = 66f;
        private const float South = 15f;
        private const float North = 53f;

        private readonly WikiData _data;
        private readonly MapData _map;

        public MapSvg(WikiData data)
        {
            _data = data;
            _map = data.Map;
        }

        public string World(WikiSite site)
        {
            double x0 = West * LonScale, x1 = East * LonScale, y0 = South * LatScale, y1 = North * LatScale;
            var svg = new StringBuilder();
            svg.Append(Open(x0, y1, x1 - x0, y1 - y0, "Oyundaki ülkelerin haritası"));
            svg.Append("<path class=\"far\" d=\"").Append(string.Concat(Enumerable.Range(_data.CityCount, _map.ProvinceCount - _data.CityCount).Select(p => Shape(p, WorldGrid, x0, y0, x1, y1)))).Append("\"/>");
            for (int country = 0; country < _map.Countries.Length; country++)
            {
                CountryView view = _data.Country(country);
                svg.Append("<a href=\"").Append(WikiSite.CountryFile(view)).Append("\"><title>").Append(Html.Text(view.Title)).Append("</title><path fill=\"").Append(view.MapColor).Append("\" d=\"");
                foreach (int city in _data.Cities(country))
                {
                    svg.Append(Shape(city, WorldGrid, x0, y0, x1, y1));
                }

                svg.Append("\"/></a>");
            }

            return svg.Append("</svg>").ToString();
        }

        // pins: şehrin üstünde alt alta duracak simgelerin adresi ve yoğunluğu. Simgeler SVG'nin içinde değil üstünde durur; boyları her ülkede aynıdır.
        public string Country(int country, Func<int, List<(string Icon, int Density)>> pins)
        {
            int[] cities = _data.Cities(country).ToArray();
            double x0 = cities.Min(c => _map.MinX[c]), x1 = cities.Max(c => _map.MaxX[c]);
            double y0 = cities.Min(c => _map.MinY[c]), y1 = cities.Max(c => _map.MaxY[c]);
            double margin = Math.Max(x1 - x0, y1 - y0) * MarginShare;
            double grid = Math.Max(x1 - x0, y1 - y0) / DetailSteps;
            CountryView view = _data.Country(country);
            var svg = new StringBuilder(Open(x0 - margin, y1 + margin, x1 - x0 + 2 * margin, y1 - y0 + 2 * margin, view.Title + " haritası"));
            foreach (int city in cities)
            {
                bool isCapital = _map.ProvinceIds[city] == view.Capital;
                svg.Append("<path class=\"city").Append(isCapital ? " capital" : "").Append("\" data-city=\"").Append(city).Append("\" tabindex=\"0\" role=\"button\" aria-label=\"").Append(Html.Text(_map.ProvinceNames[city])).Append("\" fill=\"").Append(view.MapColor).Append("\" d=\"")
                    .Append(Shape(city, grid, double.MinValue, double.MinValue, double.MaxValue, double.MaxValue)).Append("\"><title>")
                    .Append(Html.Text(_map.ProvinceNames[city])).Append(isCapital ? " (başkent)" : "").Append("</title></path>");
            }

            svg.Append("</svg>");
            double width = x1 - x0 + 2 * margin, height = y1 - y0 + 2 * margin;
            foreach (int city in cities)
            {
                svg.Append(Pin(city, pins(city), (_map.CenterX[city] - x0 + margin) / width, (y1 + margin - _map.CenterY[city]) / height));
            }

            return "<div class=\"frame\" style=\"--ratio:" + (width / height).ToString("0.####", CultureInfo.InvariantCulture) + "\"><div class=\"stage\">" + svg + "</div></div>";
        }

        // Yeri haritanın yüzdesiyle verilir; harita büyüyünce simge şehrin üstünde kalır.
        private static string Pin(int city, List<(string Icon, int Density)> items, double left, double top)
        {
            if (items.Count == 0)
            {
                return "";
            }

            return "<div class=\"pin\" data-city=\"" + city + "\" style=\"left:" + F(left * 100) + "%;top:" + F(top * 100) + "%\">"
                + string.Concat(items.Select(item => "<span><img src=\"" + item.Icon + "\" alt=\"\" draggable=\"false\"><b>×" + item.Density + "</b></span>")) + "</div>";
        }

        // SVG'de y aşağı artar; harita koordinatı ters çevrilir.
        private static string Open(double left, double top, double width, double height, string label)
        {
            return "<svg class=\"map\" viewBox=\"" + F(left) + " " + F(-top) + " " + F(width) + " " + F(height) + "\" role=\"img\" aria-label=\"" + Html.Text(label) + "\">";
        }

        private string Shape(int province, double grid, double x0, double y0, double x1, double y1)
        {
            if (_map.MaxX[province] < x0 || _map.MinX[province] > x1 || _map.MaxY[province] < y0 || _map.MinY[province] > y1)
            {
                return "";
            }

            var path = new StringBuilder();
            var points = new List<(long X, long Y)>();
            for (int ring = _map.ProvinceRingStart[province]; ring < _map.ProvinceRingStart[province + 1]; ring++)
            {
                points.Clear();
                for (int i = _map.RingStart[ring]; i < _map.RingStart[ring + 1]; i++)
                {
                    var point = ((long)Math.Round(_map.VertexX[i] / grid), (long)Math.Round(_map.VertexY[i] / grid));
                    if (points.Count == 0 || points[points.Count - 1] != point)
                    {
                        points.Add(point);
                    }
                }

                if (points.Count < 3)
                {
                    continue;
                }

                for (int i = 0; i < points.Count; i++)
                {
                    path.Append(i == 0 ? "M" : "L").Append(F(points[i].X * grid)).Append(' ').Append(F(-points[i].Y * grid));
                }

                path.Append('Z');
            }

            return path.ToString();
        }

        private static string F(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
