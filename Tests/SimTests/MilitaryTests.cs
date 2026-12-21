using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GeoWar.Game;
using GeoWar.Simulation;

namespace GeoWar.Tests
{
    // Birlik şeması: docs/MILITARY.md 3, 5 ve 8, docs/WAR.md 6.
    public static class MilitaryTests
    {
        private const int Player = 0;
        private const int Other = 1;
        private const int Infantry = 0;
        private const int Vehicle = 1;
        private const string ArtResourcesRoot = "Assets/Art/Resources";

        private static EconomyDefinition _economy;
        private static MilitaryDefinition _data;
        private static MilitaryDefinition _small;
        private static Action<string, bool> _check;

        public static void Run(Action<string, bool> check, EconomyDefinition economy, MilitaryDefinition definition)
        {
            _check = check;
            _economy = economy;
            _data = definition;
            _small = SmallDefinition(economy);

            StatsAddUpAndSlowestPartSetsTheSpeed();
            EmptyTemplateHasNoStats();
            EquipmentFollowsTheParts();
            StepsStayInsideLimits();
            NewTemplateIsSavedAsACopy();
            BadTemplatesAreRejected();
            TemplateIsReplacedInPlace();
            GarrisonStaysTheOnlyOne();
            ChecksumSeesTheTemplate();
            DataIsComplete(UiTests.Load());
        }

        private static void StatsAddUpAndSlowestPartSetsTheSpeed()
        {
            UnitStats stats = _small.StatsOf(new[] { 100, 10 });
            _check("şema: saldırı toplanır", stats.AttackMilli == 100 * 20 + 10 * 1000);
            _check("şema: savunma toplanır", stats.DefenseMilli == 100 * 40 + 10 * 500);
            _check("şema: dayanıklılık toplanır", stats.EnduranceMilli == 100 * 50 + 10 * 600);
            _check("şema: asker 10 sivil kadar yer", stats.FoodMilli == 100 * 10 * _economy.Balance.FoodMilliPerMillion / EconomyDefinition.Million && stats.FoodMilli > 0);
            _check("şema: mühimmat toplanır", stats.AmmoMilli == 100 * 5 + 10 * 300);
            _check("şema: hareket yakıtı", stats.FuelMovingMilli == 10 * 400);
            _check("şema: duran birlik yakıtın %25'ini harcar", stats.FuelIdleMilli == 1000);
            _check("şema: hızı en yavaş parça belirler", stats.SpeedKmPerDay == 30);
            _check("şema: olmayan parça yavaşlatmaz", _small.StatsOf(new[] { 0, 10 }).SpeedKmPerDay == 60);
        }

        private static void EmptyTemplateHasNoStats()
        {
            UnitStats stats = _small.StatsOf(new[] { 0, 0 });
            _check("şema: boş şemanın skoru ve hızı sıfırdır", stats.AttackMilli == 0 && stats.DefenseMilli == 0 && stats.SpeedKmPerDay == 0);
        }

        private static void EquipmentFollowsTheParts()
        {
            int[] counts = { 100, 10 };
            _check("ekipman: her ürün bir kez yazılır", _small.EquipmentKeys.SequenceEqual(new[] { "rifle", "infantryKit", "tank" }));
            _check("ekipman: asker başına tüfek", _small.EquipmentOf(counts, 0) == 110);
            _check("ekipman: asker başına teçhizat", _small.EquipmentOf(counts, 1) == 100);
            _check("ekipman: araç kendi ürününü ister", _small.EquipmentOf(counts, 2) == 10);
            _check("ekipman: boş şema ekipman istemez", _small.EquipmentOf(new[] { 0, 0 }, 0) == 0);
        }

        private static void StepsStayInsideLimits()
        {
            _check("şema: adım artar", UnitTemplateCommands.Stepped(_small, Infantry, 100, true) == 200);
            _check("şema: adım azalır", UnitTemplateCommands.Stepped(_small, Infantry, 100, false) == 0);
            _check("şema: sıfırın altına inmez", UnitTemplateCommands.Stepped(_small, Infantry, 0, false) == 0);
            _check("şema: sınırı aşmaz", UnitTemplateCommands.Stepped(_small, Vehicle, 18, true) == 20);
        }

        private static void NewTemplateIsSavedAsACopy()
        {
            WorldState world = NewWorld();
            UnitTemplate draft = Template("  Dağ ", 300, 0);
            _check("şema: eklenir", UnitTemplateCommands.TryAdd(_small, world, Player, draft) && world.CountryTemplates[Player].Count == 1);
            _check("şema: adın boşlukları atılır", world.CountryTemplates[Player][0].Name == "Dağ");
            _check("şema: başka ülkeye eklenmez", world.CountryTemplates[Other].Count == 0);

            draft.Counts[Infantry] = 900;
            _check("şema: taslak değişince kayıt değişmez", world.CountryTemplates[Player][0].Counts[Infantry] == 300);
        }

        private static void BadTemplatesAreRejected()
        {
            WorldState world = NewWorld();
            _check("şema: adsız olmaz", !UnitTemplateCommands.TryAdd(_small, world, Player, Template("  ", 100, 0)));
            _check("şema: uzun ad olmaz", !UnitTemplateCommands.TryAdd(_small, world, Player, Template("Çok uzun bir ad", 100, 0)));
            _check("şema: parçasız olmaz", !UnitTemplateCommands.TryAdd(_small, world, Player, Template("Dağ", 0, 0)));
            _check("şema: sınırdan fazla olmaz", !UnitTemplateCommands.TryAdd(_small, world, Player, Template("Dağ", 0, 21)));
            _check("şema: eksi sayı olmaz", !UnitTemplateCommands.TryAdd(_small, world, Player, Template("Dağ", 100, -1)));

            UnitTemplate badType = Template("Dağ", 100, 0);
            badType.Type = 2;
            _check("şema: bilinmeyen tür olmaz", !UnitTemplateCommands.TryAdd(_small, world, Player, badType));

            UnitTemplate noIcon = Template("Dağ", 100, 0);
            noIcon.Icon = "";
            _check("şema: simgesiz olmaz", !UnitTemplateCommands.TryAdd(_small, world, Player, noIcon));

            UnitTemplate noColor = Template("Dağ", 100, 0);
            noColor.Color = null;
            _check("şema: renksiz olmaz", !UnitTemplateCommands.TryAdd(_small, world, Player, noColor));
            _check("şema: reddedilen kaydedilmez", world.CountryTemplates[Player].Count == 0);
        }

        private static void TemplateIsReplacedInPlace()
        {
            WorldState world = NewWorld();
            UnitTemplateCommands.AddStarting(_small, world, Player, StartingTemplates());
            UnitTemplate draft = world.CountryTemplates[Player][1].Copy();
            draft.Name = "Komando";
            draft.Type = 1;
            draft.Counts[Vehicle] = 5;
            _check("şema: değiştirilir", UnitTemplateCommands.TryReplace(_small, world, Player, 1, draft));

            UnitTemplate saved = world.CountryTemplates[Player][1];
            _check("şema: yeni değerler aynı yerde durur",
                world.CountryTemplates[Player].Count == 2 && saved.Name == "Komando" && saved.Type == 1 && saved.Counts[Vehicle] == 5);
            _check("şema: olmayan sıra değiştirilmez",
                !UnitTemplateCommands.TryReplace(_small, world, Player, 2, draft) && !UnitTemplateCommands.TryReplace(_small, world, Player, -1, draft));
        }

        private static void GarrisonStaysTheOnlyOne()
        {
            WorldState world = NewWorld();
            UnitTemplateCommands.AddStarting(_small, world, Player, StartingTemplates());
            UnitTemplate garrison = world.CountryTemplates[Player][0].Copy();
            _check("garnizon: ikincisi eklenmez", !UnitTemplateCommands.TryAdd(_small, world, Player, garrison));

            garrison.Counts[Infantry] = 500;
            _check("garnizon: sayıları değişir",
                UnitTemplateCommands.TryReplace(_small, world, Player, 0, garrison) && world.CountryTemplates[Player][0].Counts[Infantry] == 500);

            UnitTemplate renamed = garrison.Copy();
            renamed.Name = "Kale";
            _check("garnizon: adı değişmez", !UnitTemplateCommands.TryReplace(_small, world, Player, 0, renamed));

            UnitTemplate ordinary = garrison.Copy();
            ordinary.IsGarrison = false;
            _check("garnizon: normal şemaya dönmez", !UnitTemplateCommands.TryReplace(_small, world, Player, 0, ordinary));
        }

        private static void ChecksumSeesTheTemplate()
        {
            WorldState world = NewWorld();
            ulong before = world.Checksum();
            UnitTemplateCommands.TryAdd(_small, world, Player, Template("Dağ", 100, 0));
            _check("şema: durum özetine girer", world.Checksum() != before);
        }

        private static void DataIsComplete(UiData ui)
        {
            _check("askeri veri: her parçanın değerleri geçerli", _data.Parts.All(part =>
                part.SpeedKmPerDay > 0 && part.Step > 0 && part.Max >= part.Step && part.AttackMilli >= 0 && part.DefenseMilli >= 0 && part.EnduranceMilli > 0));
            _check("askeri veri: parça anahtarları farklı", _data.Parts.Select(part => part.Key).Distinct().Count() == _data.Parts.Length);

            UnitTemplate fresh = _data.NewTemplate();
            _check("askeri veri: yeni şema adsız başlar", !UnitTemplateCommands.HasName(fresh) && UnitTemplateCommands.HasParts(fresh));
            fresh.Name = "Dağ";
            _check("askeri veri: ad verilince kaydedilebilir", UnitTemplateCommands.IsValid(_data, fresh));

            // Mühimmat kurulurken değil savaşta harcanır; kalan bütün askeri ürünler şema ekranında yazar.
            List<string> products = ui.ResourceGroups.Single(group => group.Keys.Contains("rifle")).Keys;
            _check("askeri veri: her parçanın ekipmanı var", _data.Parts.All(part => part.Equipment.Count > 0 && part.Equipment.All(item => item.Amount > 0)));
            _check("askeri veri: mühimmat dışındaki her askeri ürün istenir",
                _data.EquipmentKeys.OrderBy(key => key).SequenceEqual(products.Where(key => key != "ammunition").OrderBy(key => key)));

            _check("askeri arayüz: her türün adı var", _data.UnitTypes.SequenceEqual(ui.UnitTypes.Select(type => type.Key))
                && ui.UnitTypes.All(type => !string.IsNullOrEmpty(type.Name) && !string.IsNullOrEmpty(type.Possessive)));
            _check("askeri arayüz: birlik sekmelerinin adı ve notu var", ui.UnitBranches.Count > 0 && ui.UnitBranches[0].IsReady
                && ui.UnitBranches.All(branch => !string.IsNullOrEmpty(branch.Name) && !string.IsNullOrEmpty(branch.Note)));
            _check("askeri arayüz: her parçanın adı var", _data.Parts.Select(part => part.Key).SequenceEqual(ui.UnitParts.Select(part => part.Key))
                && ui.UnitParts.All(part => !string.IsNullOrEmpty(part.Name)));
            _check("askeri arayüz: parça simgeleri var", ui.UnitParts.All(part => part.Resource == "" || ui.Resources.Any(resource => resource.Key == part.Resource)));
            _check("askeri arayüz: birlik simgelerinin görseli var", ui.UnitIcons.All(icon =>
                File.Exists(Path.Combine(ArtResourcesRoot, ui.UnitIconFolder, icon + ".png"))));
            _check("askeri arayüz: yeni şemanın simgesi seçilebilir", ui.UnitIcons.Contains(fresh.Icon));
            _check("askeri arayüz: yeni şemanın rengi varsayılandır", ui.UnitColors[0] == fresh.Color);
            _check("askeri arayüz: renkler farklı ve #RRGGBB yazılı", ui.UnitColors.Distinct().Count() == ui.UnitColors.Count
                && ui.UnitColors.All(color => System.Text.RegularExpressions.Regex.IsMatch(color, "^#[0-9A-F]{6}$")));
        }

        private static UnitTemplate Template(string name, int infantry, int vehicles)
        {
            return new UnitTemplate { Name = name, Type = 0, Icon = "infantry", Color = "#6F7A45", Counts = new[] { infantry, vehicles } };
        }

        private static WorldState NewWorld()
        {
            return new WorldState(2, 2, 2, 1);
        }

        private static List<UnitPartAmount> Items(params string[] keys)
        {
            return keys.Select(key => new UnitPartAmount { Key = key, Amount = 1 }).ToList();
        }

        private static MilitaryDefinition SmallDefinition(EconomyDefinition economy)
        {
            return new MilitaryDefinition(new MilitaryData
            {
                UnitTypes = new List<string> { "brigade", "regiment" },
                MaxNameLength = 10,
                IdleFuelPermille = 250,
                Battle = UnitTests.SmallBattle(),
                Parts = new List<UnitPartData>
                {
                    new UnitPartData { Key = "soldier", AttackMilli = 20, DefenseMilli = 40, EnduranceMilli = 50, SpeedKmPerDay = 30, FoodCivilians = 10, AmmoMilli = 5, Step = 100, Max = 1000, Equipment = Items("rifle", "infantryKit") },
                    new UnitPartData { Key = "tank", AttackMilli = 1000, DefenseMilli = 500, EnduranceMilli = 600, SpeedKmPerDay = 60, FuelMilli = 400, AmmoMilli = 300, Step = 5, Max = 20, Equipment = Items("tank", "rifle") }
                }
            }, economy);
        }

        private static List<UnitTemplateData> StartingTemplates()
        {
            return new List<UnitTemplateData>
            {
                new UnitTemplateData { Name = "Garnizon", Type = "brigade", Icon = "garrison", Color = "#6F7A45", IsGarrison = true, Parts = new List<UnitPartAmount> { new UnitPartAmount { Key = "soldier", Amount = 300 } } },
                new UnitTemplateData { Name = "Piyade", Type = "brigade", Icon = "infantry", Color = "#6F7A45", Parts = new List<UnitPartAmount> { new UnitPartAmount { Key = "soldier", Amount = 800 } } }
            };
        }
    }
}
