using System;
using System.IO;

namespace GeoWar.Tools.Wiki
{
    // Wikiyi oyun verisinden ve docs klasöründen üretir: Build/Wiki/index.html.
    // Kullanım: dotnet run --project Tools/WikiBuilder -c Release [-- <çıktı klasörü>]
    public static class Program
    {
        private const string DefaultOutput = "Build/Wiki";

        public static void Main(string[] args)
        {
            string root = FindRoot();
            var data = new WikiData(root);
            var site = new WikiSite(data, args.Length > 0 ? Path.GetFullPath(args[0]) : Path.Combine(root, DefaultOutput));
            var map = new MapSvg(data);
            var items = new ItemPages(data, site);
            new GuidePages(data, site, items, map).AddAll(Path.Combine(root, "Tools/WikiBuilder/Pages"));
            items.AddAll();
            new CountryPages(data, site, map).AddAll();
            new DeveloperPages(data, site).AddAll();
            site.Write();
            Console.WriteLine(site.PageCount + " sayfa yazıldı.");
        }

        private static string FindRoot()
        {
            string directory = AppContext.BaseDirectory;
            while (directory != null && !Directory.Exists(Path.Combine(directory, WikiData.DataFolder)))
            {
                directory = Path.GetDirectoryName(directory);
            }

            return directory ?? throw new DirectoryNotFoundException("Proje klasörü bulunamadı.");
        }
    }
}
