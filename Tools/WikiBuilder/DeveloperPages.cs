using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using GeoWar.Simulation;

namespace GeoWar.Tools.Wiki
{
    // Geliştirici bölümü: docs klasöründeki dosyalar olduğu gibi, maddeleri birbirine bağlı; yanında ham denge değerleri.
    public sealed class DeveloperPages
    {
        private const string Section = "Geliştirici";
        private const string BalanceFile = "gelistirici-denge.html";

        // Dosya adı -> sayfa başlığı ve ne anlattığı. Listede olmayan doküman dosya adıyla eklenir.
        private static readonly (string File, string Title, string Note)[] Known =
        {
            ("MECHANICS", "Oyun kuralları", "Bütün kuralların başladığı yer"),
            ("ECONOMY", "Ekonomi kuralları", "Para, ticaret, sevkiyat, olaylar"),
            ("RESOURCES", "Kaynak kuralları", "Yataklar ve reçeteler"),
            ("ENERGY", "Enerji kuralları", "Santraller, şebeke, dağıtım"),
            ("REBELLION", "İsyan kuralları", "İsyan, seçenekler, isyancı devlet"),
            ("MILITARY", "Ordu kuralları", "Şema, ekipman, sarf, hareket"),
            ("WAR", "Savaş kuralları", "Şehir savaşı, kayıplar, savaş puanı"),
            ("DIPLOMACY", "Diplomasi kuralları", "Barış, ittifak, ilişki puanı"),
            ("AI", "AI kuralları", "Pazar, tesis ve isyan kararları"),
            ("BALANCE", "Denge", "Yatak hesabı ve ülke payları"),
            ("INITIAL_DATA", "Başlangıç verisi", "Ülkelerin oyuna neyle başladığı"),
            ("TECH_PLAN", "Teknik plan", "Harita, arayüz, neyin hazır olduğu ve yapılacaklar"),
            ("ISSUES", "Bilinen sorunlar", "Düzeltilmeyi bekleyenler")
        };

        private sealed class Doc
        {
            public string Name;
            public string File;
            public string Title;
            public string Note;
            public List<(string Number, int Depth, string Text)> Items;
        }

        private readonly WikiData _data;
        private readonly WikiSite _site;
        private readonly Dictionary<string, Doc> _docs = new Dictionary<string, Doc>(StringComparer.Ordinal);

        public DeveloperPages(WikiData data, WikiSite site)
        {
            _data = data;
            _site = site;
        }

        public void AddAll()
        {
            foreach (string path in Directory.GetFiles(Path.Combine(_data.Root, "docs"), "*.md"))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                var known = Known.FirstOrDefault(item => item.File == name);
                _docs[name] = new Doc
                {
                    Name = name, File = "gelistirici-" + Html.Slug(name.Replace('_', '-').ToLowerInvariant()) + ".html",
                    Title = known.Title ?? name, Note = known.Note ?? "", Items = Parse(File.ReadAllLines(path))
                };
            }

            List<Doc> ordered = _docs.Values.OrderBy(doc => { int i = Array.FindIndex(Known, item => item.File == doc.Name); return i < 0 ? Known.Length : i; }).ToList();
            foreach (Doc doc in ordered)
            {
                _site.Add(new WikiPage { File = doc.File, Title = doc.Title, Section = Section, Lead = "Kaynak: <code>docs/" + doc.Name + ".md</code>. Miktar ve paralar dosyalardaki gibi 1'lik yazılıdır; oyunda " + _data.Economy.QuantityBase + " katı görünür.", Body = Render(doc) });
            }

            AddBalance();
            string list = Html.Table(new[] { "Sayfa", "İçinde ne var", "Dosya" }, ordered.Select(doc => new[] { "<a href=\"" + doc.File + "\">" + doc.Title + "</a>", doc.Note, "<code>docs/" + doc.Name + ".md</code>" })
                .Append(new[] { "<a href=\"" + BalanceFile + "\">Denge değerleri</a>", "Bütün denge sayıları, dosyadaki ve oyundaki haliyle", "<code>economy.json</code>, <code>military.json</code>" }));
            _site.Add(new WikiPage { File = "gelistirici.html", Title = "Geliştirici", Section = Section, Lead = "Kural ve plan dokümanlarının birbirine bağlı hali. Oyunda henüz olmayan kurallar da burada yazar; neyin hazır olduğu <a href=\"" + _docs["TECH_PLAN"].File + "#m4\">Teknik plan 4</a>'tedir.", Body = list });
        }

        private void AddBalance()
        {
            BalanceData raw = EconomyRaw();
            var rows = typeof(BalanceData).GetFields().Select(field => (field, File: Convert.ToInt64(field.GetValue(raw)), Game: Convert.ToInt64(field.GetValue(_data.Balance))))
                .Select(item => new[] { "<code>" + item.field.Name + "</code>", Html.Number(item.File), item.File == item.Game ? "" : Html.Number(item.Game) });
            var battle = typeof(BattleData).GetFields().Where(field => field.FieldType == typeof(int)).Select(field => new[] { "<code>" + field.Name + "</code>", Html.Number((int)field.GetValue(_data.Military.Battle)) });
            string body = "<p>Adı <code>Permille</code> ile biten değer bindedir, <code>Milli</code> ile biten binde birimdir.</p>\n<h2>economy.json, Balance</h2>\n"
                + Html.Table(new[] { "Alan", "Dosyada", "Oyunda (farklıysa)" }, rows, 1, 2) + "<h2>military.json, Battle</h2>\n" + Html.Table(new[] { "Alan", "Dosyada" }, battle, 1);
            _site.Add(new WikiPage { File = BalanceFile, Title = "Denge değerleri", Section = Section, Lead = "Sayılar doğrudan veri dosyalarından okunur.", Body = body });
        }

        private BalanceData EconomyRaw()
        {
            string json = File.ReadAllText(Path.Combine(_data.Root, WikiData.DataFolder, "economy.json"));
            return System.Text.Json.JsonSerializer.Deserialize<EconomyData>(json, new System.Text.Json.JsonSerializerOptions { IncludeFields = true }).Balance;
        }

        // Dokümanlar iç içe numaralı listedir; derinlik girintiden çıkar, tam numara (ör. 10.6) bağlantı adı olur.
        private static List<(string, int, string)> Parse(string[] lines)
        {
            var items = new List<(string, int, string)>();
            var indents = new List<int>();
            var numbers = new List<string>();
            foreach (string line in lines)
            {
                if (line.Trim().Length == 0)
                {
                    continue;
                }

                Match match = Regex.Match(line, @"^(\s*)(\d+)\.\s+(.*)$");
                if (!match.Success)
                {
                    throw new InvalidOperationException("Numaralı liste olmayan doküman satırı: " + line);
                }

                int indent = match.Groups[1].Length;
                while (indents.Count > 0 && indents[indents.Count - 1] >= indent)
                {
                    indents.RemoveAt(indents.Count - 1);
                    numbers.RemoveAt(numbers.Count - 1);
                }

                indents.Add(indent);
                numbers.Add(match.Groups[2].Value);
                items.Add((string.Join(".", numbers), indents.Count, match.Groups[3].Value));
            }

            return items;
        }

        private string Render(Doc doc)
        {
            var html = new StringBuilder("<div class=\"rules\">\n");
            foreach (var item in doc.Items)
            {
                html.Append("<p id=\"m").Append(item.Number).Append("\" class=\"d").Append(Math.Min(item.Depth, 4)).Append("\"><a class=\"no\" href=\"#m").Append(item.Number).Append("\">").Append(item.Number).Append("</a><span>")
                    .Append(Inline(item.Text)).Append("</span></p>\n");
            }

            return html.Append("</div>\n").ToString();
        }

        private string Inline(string text)
        {
            string html = Html.Text(text).Replace("&#39;", "'");
            html = Regex.Replace(html, @"\[([^\]]+)\]\(([A-Z_]+)\.md\)(?: (\d+(?:\.\d+)*))?", match => Reference(match.Groups[2].Value, match.Groups[3].Value) ?? match.Value);
            html = Regex.Replace(html, @"`(?:docs/)?([A-Z_]+)\.md`(?: (\d+(?:\.\d+)*))?", match => Reference(match.Groups[1].Value, match.Groups[2].Value) ?? match.Value);
            return Regex.Replace(html, "`([^`]+)`", "<code>$1</code>");
        }

        private string Reference(string name, string number)
        {
            if (!_docs.TryGetValue(name, out Doc doc))
            {
                return null;
            }

            bool hasItem = number.Length > 0 && doc.Items.Exists(item => item.Number == number);
            return "<a href=\"" + doc.File + (hasItem ? "#m" + number : "") + "\">" + doc.Title + (number.Length > 0 ? " " + number : "") + "</a>";
        }
    }
}
