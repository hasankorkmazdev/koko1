using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GeoWar.Simulation;

namespace GeoWar.Tools.Wiki
{
    // Kaynak ve tesis sayfaları: tarif, bedel, seviye ve yataklar veri dosyalarından gelir.
    public sealed class ItemPages
    {
        private const string ResourceSection = "Kaynaklar";
        private const string BuildingSection = "Tesisler";
        private const string EnergyKind = "energy";

        private readonly WikiData _data;
        private readonly WikiSite _site;

        public ItemPages(WikiData data, WikiSite site)
        {
            _data = data;
            _site = site;
        }

        public void AddAll()
        {
            AddResourceList();
            _data.Economy.Resources.ForEach(AddResource);
            AddBuildingList();
            _data.Economy.Buildings.ForEach(AddBuilding);
        }

        // Tek satırlık tarif: girdiler → çıktılar, süre.
        public string RecipeLine(RecipeData recipe)
        {
            string output = recipe.Kind == EnergyKind ? Energy(recipe.EnergyOutput) : Amounts(recipe.Outputs);
            string input = recipe.Inputs == null || recipe.Inputs.Count == 0 ? "" : Amounts(recipe.Inputs) + " <span class=\"arrow\">→</span> ";
            return "<span class=\"recipe\">" + input + output + " <span class=\"days\">" + recipe.Days + " gün</span></span>";
        }

        private void AddResourceList()
        {
            var body = new StringBuilder();
            foreach (GroupView group in _data.Ui.ResourceGroups)
            {
                body.Append("<h2>").Append(Html.Text(group.Name)).Append("</h2>\n<div class=\"tiles\">");
                foreach (string key in group.Keys)
                {
                    body.Append("<a href=\"").Append(_site.ResourceFile(key)).Append("\">").Append(_site.ResourceIcon(key, "")).Append("<b>").Append(Html.Text(_data.ResourceName(key)))
                        .Append("</b><span>Taban fiyat ").Append(Html.Number(Resource(key).BasePrice)).Append("</span></a>");
                }

                body.Append("</div>\n");
            }

            _site.Add(new WikiPage { File = "kaynaklar.html", Title = "Kaynaklar", Section = ResourceSection, Lead = "Üretilen, tüketilen ve pazarda alınıp satılan her şey. Hepsi ülkenin tek genel stoğunda durur; stoğun sınırı yoktur.", Body = body.ToString() });
        }

        private void AddResource(ResourceData resource)
        {
            string name = _data.ResourceName(resource.Key);
            BalanceData balance = _data.Balance;
            var body = new StringBuilder();
            body.Append(Html.Facts(
                ("Taban fiyat", Html.Number(resource.BasePrice)),
                ("Fiyat aralığı", Html.Number(resource.BasePrice / (double)balance.PriceFloorDivisor) + " – " + Html.Number(resource.BasePrice * balance.PriceCeilingMultiplier)),
                ("Grup", Html.Text(_data.Ui.ResourceGroups.Find(group => group.Keys.Contains(resource.Key)).Name))));

            body.Append("<h2>Nereden gelir</h2>\n");
            body.Append(RecipeTable(_data.Economy.Recipes.Where(recipe => Uses(recipe.Outputs, resource.Key))));

            body.Append("<h2>Nerede kullanılır</h2>\n");
            List<RecipeData> consumers = _data.Economy.Recipes.Where(recipe => Uses(recipe.Inputs, resource.Key)).ToList();
            if (consumers.Count > 0)
            {
                body.Append(RecipeTable(consumers));
            }

            List<string> others = OtherUses(resource.Key);
            if (others.Count > 0)
            {
                body.Append("<ul>").Append(string.Concat(others.Select(use => "<li>" + use + "</li>"))).Append("</ul>\n");
            }

            if (consumers.Count == 0 && others.Count == 0)
            {
                body.Append("<p>Hiçbir tesis veya birlik kullanmaz.</p>\n");
            }

            DepositResourceData deposit = _data.Deposits.Resources.Find(item => Uses(_data.Recipe(item.Building).Outputs, resource.Key));
            if (deposit != null)
            {
                body.Append("<h2>Bilinen yataklar</h2>\n").Append(DepositTable(deposit));
            }

            _site.Add(new WikiPage { File = _site.ResourceFile(resource.Key), Title = name, Section = ResourceSection, Icon = _site.ResourceIcon(resource.Key, "hero"), Body = body.ToString() });
        }

        // Tarif dışındaki kullanım: halk, bakım, inşaat, şebeke ve ordu.
        private List<string> OtherUses(string key)
        {
            BalanceData balance = _data.Balance;
            var uses = new List<string>();
            if (key == "food")
            {
                uses.Add("Halk: milyon kişi başına günde " + Milli(balance.FoodMilliPerMillion) + ". Asker " + SoldierFood() + " sivil kadar yer.");
            }

            if (key == "medicine" || key == "fuel")
            {
                uses.Add("Halk: milyon kişi başına günde " + Milli(balance.GoodsMilliPerMillion) + ".");
            }

            if (key == "fuel")
            {
                uses.Add("<a href=\"ordu.html\">Ordunun araçları</a>.");
            }

            if (key == "ammunition")
            {
                uses.Add("Savaşan birlikler ve garnizonlar: <a href=\"savas.html\">Savaş</a>.");
            }

            if (key == "spare")
            {
                uses.Add("Her fabrikanın bakımı: günde " + Milli(balance.FactorySpareMilli) + ".");
            }

            if (key == "machine")
            {
                uses.Add("Her fabrika bir makineyle çalışır; makinenin ömrü " + balance.MachineLifeDays + " çalışma günüdür.");
            }

            foreach (UnitPartData part in _data.Military.Parts.Where(part => part.Equipment.Any(item => item.Key == key)))
            {
                uses.Add("Birlik ekipmanı: her " + WikiData.Name(_data.Ui.UnitParts, part.Key).ToLowerInvariant() + " için " + part.Equipment.Find(item => item.Key == key).Amount + ".");
            }

            int buildings = _data.Economy.Buildings.Count(building => Uses(building.Materials, key));
            if (buildings > 0)
            {
                uses.Add(buildings + " tesisin <a href=\"tesisler.html#bedeller\">kurulumu ve geliştirilmesi</a>.");
            }

            if (_data.Economy.GridLevels.Any(level => Uses(level.Materials, key)))
            {
                uses.Add("<a href=\"enerji.html#sebeke\">Elektrik şebekesinin geliştirilmesi</a>.");
            }

            return uses;
        }

        private void AddBuildingList()
        {
            var body = new StringBuilder();
            foreach (TabView tab in _data.Ui.Tabs)
            {
                foreach (TabGroup group in tab.Groups)
                {
                    body.Append("<h2>").Append(Html.Text(group.Label.Length > 0 ? group.Label : tab.Label)).Append("</h2>\n");
                    if (group.Note.Length > 0)
                    {
                        body.Append("<p>").Append(Html.Text(group.Note)).Append("</p>\n");
                    }

                    body.Append("<div class=\"tiles\">");
                    foreach (BuildingData building in _data.Economy.Buildings.Where(item => item.Tab == group.Key))
                    {
                        body.Append("<a href=\"").Append(_site.BuildingFile(building.Key)).Append("\">").Append(_site.Icon("Facilities/" + building.Key, "")).Append("<b>").Append(Html.Text(_data.BuildingName(building.Key)))
                            .Append("</b><span>").Append(building.Locked ? "Henüz oyunda yok" : Html.Number(building.Money) + " nakit").Append("</span></a>");
                    }

                    body.Append("</div>\n");
                }
            }

            body.Append("<h2 id=\"bedeller\">Kurulum bedelleri</h2>\n");
            body.Append(Html.Table(
                new[] { "Tesis", "Nakit", _data.ResourceName("steel"), _data.ResourceName("cement"), _data.ResourceName("machine") },
                _data.Economy.Buildings.Where(building => !building.Locked).Select(building => new[]
                {
                    _site.BuildingLink(building.Key), Html.Number(building.Money), Material(building, "steel"), Material(building, "cement"), Material(building, "machine")
                }),
                1, 2, 3, 4));
            string lead = "Tesisler şehirlerin bina yerlerine kurulur. Her kurulum " + _data.Balance.BuildDays + " gün, her yıkım " + _data.Balance.DemolishDays + " gün sürer.";
            _site.Add(new WikiPage { File = "tesisler.html", Title = "Tesisler", Section = BuildingSection, Lead = lead, Body = body.ToString() });
        }

        private void AddBuilding(BuildingData building)
        {
            NamedView view = _data.Ui.Buildings.Find(item => item.Key == building.Key);
            var page = new WikiPage { File = _site.BuildingFile(building.Key), Title = view.Name, Section = BuildingSection, Icon = _site.Icon("Facilities/" + building.Key, "hero") };
            _site.Add(page);
            if (building.Locked)
            {
                page.Lead = "Henüz oyunda yok; Tesis Kur ekranında kilitli görünür.";
                page.Body = "";
                return;
            }

            BalanceData balance = _data.Balance;
            List<RecipeData> recipes = (building.Recipes ?? new List<string>()).Select(_data.Recipe).ToList();
            bool isFactory = recipes.Count > 0 && recipes[0].Kind == "factory";
            var body = new StringBuilder();
            body.Append(Html.Facts(
                ("Kurulum", Html.Number(building.Money) + " nakit"),
                ("Malzeme", Amounts(building.Materials)),
                ("Süre", balance.BuildDays + " gün")));

            body.Append("<h2>Ne yapar</h2>\n");
            if (recipes.Count > 0)
            {
                body.Append(Html.Table(new[] { "1. seviyede üretim" }, recipes.Select(recipe => new[] { RecipeLine(recipe) })));
            }
            else
            {
                body.Append("<p>").Append(Html.Text(view.Produces)).Append(" sağlar. ").Append(Html.Text(view.Note)).Append(" <a href=\"ekonomi.html#sevkiyat\">Sevkiyat</a></p>\n");
            }

            body.Append("<h2>Kurallar</h2>\n<ul>").Append(string.Concat(Rules(building, recipes, isFactory).Select(rule => "<li>" + rule + "</li>"))).Append("</ul>\n");
            if (recipes.Count > 0)
            {
                body.Append("<h2>Seviyeler</h2>\n").Append(LevelTable(building));
            }

            DepositResourceData deposit = _data.Deposits.Resources.Find(item => item.Building == building.Key);
            if (deposit != null)
            {
                body.Append("<h2>Kurulabildiği şehirler</h2>\n").Append(DepositTable(deposit));
            }

            page.Body = body.ToString();
        }

        private IEnumerable<string> Rules(BuildingData building, List<RecipeData> recipes, bool isFactory)
        {
            BalanceData balance = _data.Balance;
            if (building.EveryCity)
            {
                yield return "Her şehre kurulur, şehir başına bir tane.";
            }
            else if (building.NeedsDeposit)
            {
                yield return (building.Key == "dam" ? "Yalnızca akarsuyu olan şehre" : "Yalnızca yatağı olan şehre") + " kurulur, şehir başına bir tane. Üretim yoğunlukla çarpılır: ×3 yoğunlukta üç kat.";
            }

            if (building.Coastal)
            {
                yield return "Yalnızca kıyısı olan şehre kurulur.";
            }

            if (recipes.Count > 1)
            {
                yield return "Ne üreteceğini sen seçersin; ürünü sonradan bedelsiz değiştirebilirsin, seviye ve deneyim kalır.";
            }

            if (isFactory)
            {
                yield return "1. seviyede " + Milli(balance.FactoryEnergyNeedMilli) + " MW enerji harcar, her seviyede " + Html.Percent(balance.LevelBonusPermille) + " fazlası. Günde " + Milli(balance.FactorySpareMilli) + " yedek parça harcar.";
                yield return "Bir makineyle çalışır; " + balance.MachineLifeDays + " çalışma gününde bir yenisini stoktan alır.";
                yield return "Girdisi, makinesi veya yedek parçası yoksa durur ve alarm verir.";
                yield return "Entegre bonusu: o an ürettiği ürünün girdisini üreten aynı şehirdeki her tesis için " + Html.Percent(balance.KombinaPermillePerLink) + " fazla ürün verir; en çok " + Html.Percent(balance.KombinaMaxPermille) + ".";
            }
            else if (recipes.Count > 0)
            {
                yield return "Çalışırken makine, yedek parça ve enerji harcamaz.";
            }
        }

        private string LevelTable(BuildingData building)
        {
            BalanceData balance = _data.Balance;
            var rows = new List<string[]>();
            for (int level = 1; level <= balance.MaxFacilityLevel; level++)
            {
                string speed = Html.Percent(EconomyDefinition.Permille + (level - 1) * balance.LevelBonusPermille);
                if (level == balance.MaxFacilityLevel)
                {
                    rows.Add(new[] { level.ToString(), speed, "En yüksek seviye", "", "", "" });
                    continue;
                }

                // Hesap oyunun kendi bedel kodundan gelir; dünya ve şehir şimdilik bedeli etkilemez.
                int index = _data.Definition.BuildingIndex(building.Key);
                var materials = new List<string>();
                for (int i = _data.Definition.BuildingMaterialStart[index]; i < _data.Definition.BuildingMaterialStart[index + 1]; i++)
                {
                    long amount = OrderCosts.UpgradeMaterialMilli(_data.Definition, null, 0, i, level);
                    materials.Add(Milli(amount) + " " + _data.ResourceName(_data.Definition.ResourceKeys[_data.Definition.BuildingMaterialResource[i]]).ToLowerInvariant());
                }

                rows.Add(new[]
                {
                    level.ToString(), speed,
                    Html.Number(FacilityCommands.ExperienceNeeded(_data.Definition, level) / (double)EconomyDefinition.Permille) + " gün",
                    Milli(OrderCosts.UpgradeMoneyMilli(_data.Definition, null, 0, index, level)),
                    string.Join(", ", materials),
                    OrderCosts.UpgradeDays(_data.Definition, null, 0, index, level) + " gün"
                });
            }

            return Html.Table(new[] { "Seviye", "Hız", "Deneyim (tam hızda)", "Sonraki seviye: nakit", "Malzeme", "AR-GE" }, rows, 3);
        }

        private string RecipeTable(IEnumerable<RecipeData> recipes)
        {
            return Html.Table(new[] { "Tesis", "Üretim (1. seviye)" }, recipes.Select(recipe => new[] { _site.BuildingLink(BuildingOf(recipe)), RecipeLine(recipe) }));
        }

        private string DepositTable(DepositResourceData deposit)
        {
            int building = _data.Definition.BuildingIndex(deposit.Building);
            return Html.Table(new[] { "Ülke", "Şehirler ve yoğunluk" }, deposit.Countries.OrderByDescending(country => country.SharePermille).Select(country => new[]
            {
                _site.CountryLink(country.Country),
                string.Join(", ", country.Provinces.Select(province => (Density: _data.DensityOf(Array.IndexOf(_data.Map.ProvinceIds, province.Id), building), province.Id))
                    .OrderByDescending(item => item.Density)
                    .Select(item => Html.Text(_data.Map.ProvinceNames[Array.IndexOf(_data.Map.ProvinceIds, item.Id)]) + " <b>×" + item.Density + "</b>"))
            }));
        }

        private string Material(BuildingData building, string key)
        {
            RecipeAmount amount = building.Materials.Find(item => item.Key == key);
            return amount == null ? "–" : Html.Number(amount.Amount);
        }

        private string Amounts(List<RecipeAmount> amounts)
        {
            return string.Join(" + ", amounts.Select(amount => Html.Number(amount.Amount) + " " + _site.ResourceLink(amount.Key)));
        }

        private static string Energy(int amount)
        {
            return Html.Power(amount) + " <a href=\"enerji.html\">enerji</a>";
        }

        private string BuildingOf(RecipeData recipe)
        {
            return _data.Economy.Buildings.Find(building => building.Recipes != null && building.Recipes.Contains(recipe.Key)).Key;
        }

        private ResourceData Resource(string key)
        {
            return _data.Economy.Resources.Find(resource => resource.Key == key);
        }

        private int SoldierFood()
        {
            return _data.Military.Parts.Max(part => part.FoodCivilians);
        }

        private static bool Uses(List<RecipeAmount> amounts, string key)
        {
            return amounts != null && amounts.Exists(amount => amount.Key == key);
        }

        private static string Milli(long value)
        {
            return Html.Number(value / (double)EconomyDefinition.MilliPerUnit);
        }
    }
}
