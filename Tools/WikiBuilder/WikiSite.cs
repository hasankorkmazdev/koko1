using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GeoWar.Tools.Wiki
{
    public sealed class WikiPage
    {
        public string File;
        public string Title;
        public string Section;
        public string Icon;
        public string Lead;
        public string Body;
    }

    // Alan adları kısadır: arama.js her sayfada yüklenir. Dosya, başlık, bölüm, metin.
    public sealed class SearchEntry
    {
        public string f;
        public string t;
        public string s;
        public string x;
    }

    // Sayfaları ortak çerçeveyle yazar, arama dizinini çıkarır ve kırık iç bağlantıyı hata sayar.
    public sealed class WikiSite
    {
        private const string IconSource = "Assets/Art/Resources/Icons";
        private const string FontSource = "Assets/Art/Resources/Fonts";
        private const string IconFolder = "simgeler";
        private const string FontFolder = "yazi";
        private const string Marker = ".geowar-wiki";
        private const int SearchTextLength = 1500;

        private static readonly (string File, string Label)[] Navigation =
        {
            ("baslangic.html", "Başlangıç"), ("sehirler.html", "Şehirler"), ("ekonomi.html", "Ekonomi"), ("enerji.html", "Enerji"),
            ("isyan.html", "İsyan"), ("ordu.html", "Ordu"), ("savas.html", "Savaş"), ("diplomasi.html", "Barış"),
            ("kaynaklar.html", "Kaynaklar"), ("tesisler.html", "Tesisler"), ("ulkeler.html", "Ülkeler"), ("gelistirici.html", "Geliştirici")
        };

        private readonly WikiData _data;
        private readonly string _output;
        private readonly List<WikiPage> _pages = new List<WikiPage>();
        private readonly List<SearchEntry> _places = new List<SearchEntry>();
        private readonly HashSet<string> _icons = new HashSet<string>(StringComparer.Ordinal);

        public WikiSite(WikiData data, string output)
        {
            _data = data;
            _output = output;
        }

        public int PageCount
        {
            get { return _pages.Count; }
        }

        public void Add(WikiPage page)
        {
            _pages.Add(page);
        }

        // Sayfası olmayan ama aranabilen yer: ülke sayfasındaki şehir satırı.
        public void AddPlace(string file, string title, string section)
        {
            _places.Add(new SearchEntry { f = file, t = title, s = section, x = "" });
        }

        // path: Icons klasöründeki yol, uzantısız. Görseli olmayan simge boş döner.
        public string Icon(string path, string css = "icon")
        {
            string url = IconFile(path);
            return url == null ? "" : "<img class=\"" + css + "\" src=\"" + url + "\" alt=\"\">";
        }

        // Simgenin sitedeki adresi; dosyası da siteye kopyalanır. Görseli yoksa null.
        public string IconFile(string path)
        {
            if (path == null || !File.Exists(Path.Combine(_data.Root, IconSource, path + ".png")))
            {
                return null;
            }

            _icons.Add(path);
            return IconUrl(path);
        }

        public string ResourceIcon(string key, string css = "icon")
        {
            return Icon(ResourceIconPath(key), css);
        }

        public string ResourceIconPath(string key)
        {
            GroupView group = _data.Ui.ResourceGroups.Find(item => item.Keys.Contains(key));
            return group.IconFolder.Substring("Icons/".Length) + "/" + key;
        }

        public string ResourceLink(string key)
        {
            string name = _data.ResourceName(key);
            return "<a class=\"item\" href=\"" + ResourceFile(key) + "\">" + ResourceIcon(key) + Html.Text(name) + "</a>";
        }

        public string BuildingLink(string key)
        {
            string name = _data.BuildingName(key);
            return "<a class=\"item\" href=\"" + BuildingFile(key) + "\">" + Icon("Facilities/" + key) + Html.Text(name) + "</a>";
        }

        public string CountryLink(string key)
        {
            CountryView country = _data.Ui.Countries.Find(item => item.Key == key);
            return "<a class=\"item\" href=\"" + CountryFile(country) + "\">" + Flag(key) + Html.Text(country.Title) + "</a>";
        }

        public string Flag(string key, string css = "flag")
        {
            FlagView flag = _data.Ui.Flags.Find(item => item.Key == key);
            string layers = string.Concat(flag.Layers.Select(layer => "<path d=\"" + layer.Path + "\" fill=\"" + layer.Fill + "\"/>"));
            return "<svg class=\"" + css + "\" viewBox=\"0 0 " + flag.Width + " " + flag.Height + "\" aria-hidden=\"true\">" + layers + "</svg>";
        }

        public string ResourceFile(string key)
        {
            return "kaynak-" + Html.Slug(_data.ResourceName(key)) + ".html";
        }

        public string BuildingFile(string key)
        {
            return "tesis-" + Html.Slug(_data.BuildingName(key)) + ".html";
        }

        public static string CountryFile(CountryView country)
        {
            return "ulke-" + Html.Slug(country.Title) + ".html";
        }

        private const int VersionLength = 8;

        public void Write()
        {
            PrepareFolder();
            string source = Path.Combine(_data.Root, "Tools/WikiBuilder/Site");
            string search = "window.WIKI=" + SearchIndex() + ";";
            string content = search + File.ReadAllText(Path.Combine(source, "wiki.css")) + File.ReadAllText(Path.Combine(source, "wiki.js"));
            string version = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content))).Substring(0, VersionLength);
            foreach (WikiPage page in _pages)
            {
                File.WriteAllText(Path.Combine(_output, page.File), Frame(page, version));
            }

            File.WriteAllText(Path.Combine(_output, "arama.js"), search);
            CopyAll(source, _output);
            CopyAll(Path.Combine(_data.Root, FontSource), Path.Combine(_output, FontFolder), "*.ttf");
            foreach (string icon in _icons)
            {
                string target = Path.Combine(_output, IconUrl(icon));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(Path.Combine(_data.Root, IconSource, icon + ".png"), target, true);
            }

            CheckLinks();
        }

        // Yalnızca bu aracın işaretlediği klasör temizlenir; başka bir klasör verilirse dokunulmaz.
        private void PrepareFolder()
        {
            string marker = Path.Combine(_output, Marker);
            if (Directory.Exists(_output) && Directory.EnumerateFileSystemEntries(_output).Any())
            {
                if (!File.Exists(marker))
                {
                    throw new InvalidOperationException("Çıktı klasörü boş değil ve wikiye ait değil: " + _output);
                }

                Directory.Delete(_output, true);
            }

            Directory.CreateDirectory(_output);
            File.WriteAllText(marker, "");
        }

        private static string IconUrl(string path)
        {
            return IconFolder + "/" + path + ".png";
        }

        private static void CopyAll(string from, string to, string pattern = "*")
        {
            Directory.CreateDirectory(to);
            foreach (string file in Directory.GetFiles(from, pattern))
            {
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);
            }
        }

        // version: betik ve stil değişince adresleri de değişir; tarayıcı eskisini kullanmaz.
        private static string Frame(WikiPage page, string version)
        {
            string links = string.Concat(Navigation.Select(item =>
                "<a href=\"" + item.File + "\"" + (item.File == page.File || item.Label == page.Section ? " aria-current=\"page\"" : "") + ">" + item.Label + "</a>"));
            bool isHome = page.File == "index.html";
            string head = isHome ? "" : "<header class=\"title\">" + page.Icon + "<div><h1>" + Html.Text(page.Title) + "</h1>"
                + (string.IsNullOrEmpty(page.Lead) ? "" : "<p>" + page.Lead + "</p>") + "</div></header>\n";
            return "<!DOCTYPE html>\n<html lang=\"tr\">\n<head>\n<meta charset=\"utf-8\">\n<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">\n"
                + "<title>" + Html.Text(isHome ? "GeoWar Wiki" : page.Title + " · GeoWar Wiki") + "</title>\n<link rel=\"stylesheet\" href=\"wiki.css?" + version + "\">\n</head>\n<body>\n"
                + "<div class=\"top\"><a class=\"brand\" href=\"index.html\">GeoWar <span>Wiki</span></a>"
                + "<div class=\"search\"><input id=\"search\" type=\"search\" placeholder=\"Wikide ara\" aria-label=\"Wikide ara\" autocomplete=\"off\"><div id=\"results\" hidden></div></div></div>\n"
                + "<nav aria-label=\"Bölümler\">" + links + "</nav>\n<main" + (isHome ? " class=\"home\"" : "") + ">\n" + head + page.Body
                + "</main>\n<footer>Bu sayfalar oyunun veri dosyalarından üretilir.</footer>\n"
                + "<script src=\"arama.js?" + version + "\"></script>\n<script src=\"wiki.js?" + version + "\"></script>\n</body>\n</html>\n";
        }

        private string SearchIndex()
        {
            var entries = _pages.Where(page => page.File != "index.html").Select(page =>
            {
                string text = WebUtility.HtmlDecode(Regex.Replace(Regex.Replace(page.Lead + " " + page.Body, "<svg.*?</svg>|<div class=\"pin\".*?</div>|<[^>]+>", " ", RegexOptions.Singleline), "\\s+", " ")).Trim();
                return new SearchEntry { f = page.File, t = page.Title, s = page.Section, x = text.Length > SearchTextLength ? text.Substring(0, SearchTextLength) : text };
            }).Concat(_places);
            return JsonSerializer.Serialize(entries, new JsonSerializerOptions { IncludeFields = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All) });
        }

        private void CheckLinks()
        {
            var broken = new StringBuilder();
            foreach (WikiPage page in _pages)
            {
                string html = File.ReadAllText(Path.Combine(_output, page.File));
                foreach (Match match in Regex.Matches(html, "(?:href|src)=\"([^\"]+)\""))
                {
                    string[] parts = match.Groups[1].Value.Split('#');
                    if (parts[0].Contains("://"))
                    {
                        continue;
                    }

                    string target = parts[0].Length == 0 ? page.File : parts[0].Split('?')[0];
                    string path = Path.Combine(_output, target);
                    if (!File.Exists(path) || (parts.Length > 1 && !File.ReadAllText(path).Contains("id=\"" + parts[1] + "\"")))
                    {
                        broken.AppendLine(page.File + " -> " + match.Groups[1].Value);
                    }
                }
            }

            if (broken.Length > 0)
            {
                throw new InvalidOperationException("Kırık bağlantılar:\n" + broken);
            }
        }
    }
}
