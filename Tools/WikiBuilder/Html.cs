using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;

namespace GeoWar.Tools.Wiki
{
    // Sayı ve HTML parçaları. Sayılar Türkçe yazılır: 1.250,5.
    public static class Html
    {
        private static readonly NumberFormatInfo Turkish = new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." };

        public static string Text(string value)
        {
            return WebUtility.HtmlEncode(value ?? "");
        }

        public static string Number(double value)
        {
            return value.ToString("#,0.##", Turkish);
        }

        // Oyundaki 1 enerji 1 MW'tır; 1.000 MW'tan sonrası GW yazılır.
        public static string Power(double megawatts)
        {
            const double megawattPerGigawatt = 1000;
            return megawatts >= megawattPerGigawatt ? Number(megawatts / megawattPerGigawatt) + " GW" : Number(megawatts) + " MW";
        }

        public static string Percent(double permille)
        {
            return "%" + Number(permille / 10);
        }

        // Başlıklar ve hücreler hazır HTML'dir. Sayı sütunları sağa yaslanır.
        public static string Table(string[] heads, IEnumerable<string[]> rows, params int[] numericColumns)
        {
            string Cell(string tag, string content, int column)
            {
                string css = numericColumns.Contains(column) ? " class=\"num\"" : "";
                return "<" + tag + css + ">" + content + "</" + tag + ">";
            }

            string head = string.Concat(heads.Select((item, i) => Cell("th", item, i)));
            string body = string.Concat(rows.Select(row => "<tr>" + string.Concat(row.Select((item, i) => Cell("td", item, i))) + "</tr>\n"));
            return "<div class=\"scroll\"><table><thead><tr>" + head + "</tr></thead><tbody>\n" + body + "</tbody></table></div>\n";
        }

        public static string Facts(params (string Label, string Value)[] facts)
        {
            return "<dl class=\"facts\">" + string.Concat(facts.Select(fact => "<div><dt>" + fact.Label + "</dt><dd>" + fact.Value + "</dd></div>")) + "</dl>\n";
        }

        // Dosya adı ve başlık bağlantısı: "Çelik fabrikası" -> "celik-fabrikasi".
        public static string Slug(string name)
        {
            const string from = "çğıöşüâîûİÇĞÖŞÜ";
            const string to = "cgiosuaiuicgosu";
            var chars = new List<char>();
            foreach (char letter in name)
            {
                int known = from.IndexOf(letter);
                char c = known >= 0 ? to[known] : char.ToLowerInvariant(letter);
                if (c < 128 && char.IsLetterOrDigit(c))
                {
                    chars.Add(c);
                }
                else if (chars.Count > 0 && chars[chars.Count - 1] != '-')
                {
                    chars.Add('-');
                }
            }

            return new string(chars.ToArray()).Trim('-');
        }
    }
}
