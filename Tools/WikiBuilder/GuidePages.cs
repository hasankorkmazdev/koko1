using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GeoWar.Simulation;

namespace GeoWar.Tools.Wiki
{
    // Elle yazılmış anlatım sayfaları: Pages/*.html. İlk satır başlık, ikinci satır kısa giriş, kalanı gövdedir.
    // Sayılar metne yazılmaz, veriden çağrılır:
    //   {{TrainingDays}} olduğu gibi, {{LevelBonusPermille%}} bindelik oran yüzde olarak, {{FoodMilliPerMillion/}} binde birim tam olarak,
    //   {{AidSatisfactionGainPermille#}} bindelik oran puan olarak.
    //   {{tablo:...}} hazır tablo, [[r:steel]] kaynak, [[b:port]] tesis, [[c:TR]] ülke bağlantısı.
    public sealed class GuidePages
    {
        private const int HeaderLines = 2;
        private const double PermillePerPoint = 10;

        private readonly WikiData _data;
        private readonly WikiSite _site;
        private readonly Dictionary<string, Func<string>> _tables;

        public GuidePages(WikiData data, WikiSite site, ItemPages items, MapSvg map)
        {
            _data = data;
            _site = site;
            _tables = new Dictionary<string, Func<string>>
            {
                ["harita"] = () => map.World(site),
                ["enerji"] = () => Html.Table(new[] { "Santral", "1. seviyede üretim" }, data.Economy.Buildings.Where(building => building.Tab == "energy").Select(building => new[] { site.BuildingLink(building.Key), items.RecipeLine(data.Recipe(building.Recipes[0])) })),
                ["sebeke"] = Grid,
                ["parcalar"] = Parts,
                ["ulasim"] = Transports,
                ["bonuslar"] = Bonuses,
                ["savaslar"] = () => "<ul>" + string.Concat(data.Ui.StartingWars.Select(war => "<li>" + site.CountryLink(war.A) + " – " + site.CountryLink(war.B) + "</li>")) + "</ul>"
            };
        }

        public void AddAll(string folder)
        {
            foreach (string path in Directory.GetFiles(folder, "*.html"))
            {
                string[] lines = File.ReadAllLines(path);
                string title = Fill(lines[0], path);
                _site.Add(new WikiPage
                {
                    File = Path.GetFileName(path), Title = title, Section = "Rehber", Lead = Fill(lines[1], path),
                    Body = Fill(string.Join("\n", lines.Skip(HeaderLines)), path) + "\n"
                });
            }
        }

        private string Fill(string text, string path)
        {
            text = Regex.Replace(text, @"\{\{([^}]+)\}\}", match => Value(match.Groups[1].Value, path));
            return Regex.Replace(text, @"\[\[([rbc]):(\w+)\]\]", match =>
            {
                string key = match.Groups[2].Value;
                return match.Groups[1].Value == "r" ? _site.ResourceLink(key) : match.Groups[1].Value == "b" ? _site.BuildingLink(key) : _site.CountryLink(key);
            });
        }

        private string Value(string token, string path)
        {
            if (token.StartsWith("tablo:", StringComparison.Ordinal))
            {
                return _tables[token.Substring("tablo:".Length)]();
            }

            char unit = token[token.Length - 1];
            string name = token.TrimEnd('%', '/', '#');
            foreach (object source in new object[] { _data.Balance, _data.Military.Battle, _data.Military, _data.Economy })
            {
                FieldInfo field = source.GetType().GetField(name);
                if (field != null)
                {
                    double value = Convert.ToDouble(field.GetValue(source));
                    return unit == '%' ? Html.Percent(value) : Html.Number(unit == '/' ? value / EconomyDefinition.MilliPerUnit : unit == '#' ? value / PermillePerPoint : value);
                }
            }

            throw new InvalidOperationException(Path.GetFileName(path) + ": veride olmayan değer " + token);
        }

        private string Grid()
        {
            return Html.Table(new[] { "Seviye", "Kapasite", "Kayıp", "Süre", "Şehir başına bedel" }, _data.Economy.GridLevels.Select((level, i) => new[]
            {
                (i + 1).ToString(), Html.Power(level.CapacityUnits), Html.Percent(level.LossPermille),
                level.Materials == null ? "–" : "×" + Html.Number(level.DaysPermille / (double)EconomyDefinition.Permille),
                level.Materials == null ? "–" : Html.Number(level.Money) + " nakit + " + string.Join(" + ", level.Materials.Select(item => Html.Number(item.Amount) + " " + _site.ResourceLink(item.Key)))
            }), 1, 2);
        }

        private string Parts()
        {
            string Milli(int value, int scale)
            {
                return Html.Number(value * (double)scale / EconomyDefinition.MilliPerUnit);
            }

            int fuel = _data.Definition.ResourceScale[_data.Definition.Fuel];
            int ammo = _data.Definition.ResourceScale[_data.Definition.Ammunition];
            return Html.Table(new[] { "Parça", "Saldırı", "Savunma", "Dayanıklılık", "Hız (km/gün)", "Yakıt (hareket)", "Mühimmat (savaş)", "Ekipman" }, _data.Military.Parts.Select(part => new[]
            {
                WikiData.Name(_data.Ui.UnitParts, part.Key), Milli(part.AttackMilli, 1), Milli(part.DefenseMilli, 1), Milli(part.EnduranceMilli, 1), part.SpeedKmPerDay.ToString(),
                Milli(part.FuelMilli, fuel), Milli(part.AmmoMilli, ammo), string.Join(" + ", part.Equipment.Select(item => item.Amount + " " + _site.ResourceLink(item.Key)))
            }), 1, 2, 3, 4, 5, 6);
        }

        private string Transports()
        {
            BalanceData balance = _data.Balance;
            return Html.Table(new[] { "Yol", "Günde", "Sefer başına", "100 km ücreti", "İki uçta gereken" }, _data.Economy.Transport.Select(item => new[]
            {
                WikiData.Name(_data.Ui.Transports, item.Key), Html.Number((double)balance.RoadKmPerDay * item.SpeedPermille / EconomyDefinition.Permille) + " km",
                Html.Number((double)balance.RoadCapacityUnits * item.CapacityPermille / EconomyDefinition.Permille * _data.Economy.QuantityBase),
                Html.Percent(100.0 / balance.RoadFeeStepKm * balance.RoadFeePermillePerStep * item.CostPermille / EconomyDefinition.Permille),
                string.IsNullOrEmpty(item.Building) ? "–" : _site.BuildingLink(item.Building)
            }), 1, 2, 3);
        }

        private string Bonuses()
        {
            var names = new Dictionary<string, string> { ["defender"] = "Savunan taraf", ["core"] = "Savunanın çekirdek toprağı" };
            return Html.Table(new[] { "Durum", "Saldırı", "Savunma" }, _data.Military.Battle.Bonuses.Select(bonus => new[]
            {
                names[bonus.Key], bonus.AttackPermille == 0 ? "–" : "+" + Html.Percent(bonus.AttackPermille), bonus.DefensePermille == 0 ? "–" : "+" + Html.Percent(bonus.DefensePermille)
            }), 1, 2);
        }
    }
}
