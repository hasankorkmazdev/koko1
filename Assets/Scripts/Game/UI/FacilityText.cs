using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;

namespace GeoWar.Game
{
    public struct FacilityStatus
    {
        public string Text;
        public Color TextColor;
        public Color BarColor;
        public Color Accent;
    }

    // Tesis bilgisinin ekrandaki yazıları ve renkleri.
    public sealed class FacilityText
    {
        private const int FullPercent = 100;

        private static readonly Color Muted = UiColors.Hex("#B5AE92");
        private static readonly Color Steel = UiColors.Hex("#9FBCC7");
        private static readonly Color WorkingBar = UiColors.Hex("#6FA8C7");
        private static readonly Color BuildingBar = UiColors.Hex("#5F5C44");

        private readonly GameSession _session;

        public FacilityText(GameSession session)
        {
            _session = session;
        }

        public const int NoResource = -1;

        // Tarifin ürettiği kaynak; enerji ve tarifsiz tesiste kaynak yoktur.
        public int ProductResource(int recipe)
        {
            EconomyDefinition definition = _session.Definition;
            if (recipe == WorldState.NoRecipe || definition.Kinds[recipe] == RecipeKind.Energy)
            {
                return NoResource;
            }

            return definition.OutputResource[definition.OutputStart[recipe]];
        }

        public string ProductName(int recipe)
        {
            int resource = ProductResource(recipe);
            return recipe == WorldState.NoRecipe ? "" : resource == NoResource ? "Enerji" : _session.ResourceViews[resource].Name;
        }

        // Ürün bir kaynaksa adı yazılmaz; ekranda simgesiyle yanına konur.
        public string RateAmount(int building, int recipe, int level)
        {
            EconomyDefinition definition = _session.Definition;
            if (recipe == WorldState.NoRecipe)
            {
                return _session.BuildingViews[building].Produces;
            }

            string amount = DailyAmount(recipe, level, EconomyDefinition.Permille);
            return definition.Kinds[recipe] == RecipeKind.Energy ? amount : "Günde " + amount;
        }

        // Bir günde çıkan miktar: 5 günde 1 tank "0,2" yazar. Çıkarma tesisinde yatağın yoğunluğuyla çarpılır, fabrikada entegre bonusu eklenir.
        public string DailyAmount(int recipe, int level, int depositPermille, int kombinaPermille = 0)
        {
            EconomyDefinition definition = _session.Definition;
            int speed = EconomySimulator.OutputSpeedPermille(definition.Kinds[recipe], EconomySimulator.LevelSpeedPermille(definition.Balance, level), kombinaPermille);
            bool isEnergy = definition.Kinds[recipe] == RecipeKind.Energy;
            long amountMilli = isEnergy
                ? definition.EnergyMilliPerDay[recipe]
                : definition.OutputMilliPerDay[definition.OutputStart[recipe]];
            long milli = amountMilli * speed / EconomyDefinition.Permille * depositPermille / EconomyDefinition.Permille;
            return isEnergy ? NumberFormat.Power(milli) : NumberFormat.Daily(milli);
        }

        // Girdinin bir günde harcanan miktarı; üretim gibi seviyeyle artar.
        public string InputAmount(int input, int level)
        {
            EconomyDefinition definition = _session.Definition;
            int speed = EconomySimulator.LevelSpeedPermille(definition.Balance, level);
            return NumberFormat.Daily(definition.InputMilliPerDay[input] * speed / EconomyDefinition.Permille);
        }

        // Bir günde harcanan girdiler, ör. "200 çelik + 40 titanyum".
        public string InputAmounts(int recipe, int level)
        {
            EconomyDefinition definition = _session.Definition;
            var parts = new List<string>();
            for (int input = definition.InputStart[recipe]; input < definition.InputStart[recipe + 1]; input++)
            {
                parts.Add(InputAmount(input, level) + " " + NumberFormat.Lower(_session.ResourceViews[definition.InputResource[input]].Name));
            }

            return string.Join(" + ", parts);
        }

        public string RateCaption(int recipe)
        {
            return _session.Definition.Kinds[recipe] == RecipeKind.Energy ? "Enerji üretimi" : "Günlük üretim";
        }

        public int ExperiencePercent(int slot)
        {
            WorldState world = _session.World;
            long need = FacilityCommands.ExperienceNeeded(_session.Definition, world.FacilityLevel[slot]);
            return need > 0 ? (int)(world.FacilityExperience[slot] * FullPercent / need) : FullPercent;
        }

        // AR-GE barı: yükseltme sürerken geçen süreyi, öncesinde yükseltmeye ne kadar kaldığını gösterir.
        public int ResearchPercent(int slot)
        {
            WorldState world = _session.World;
            int left = world.FacilityUpgradeDays[slot];
            if (left <= 0)
            {
                return ExperiencePercent(slot);
            }

            int total = OrderCosts.UpgradeDays(_session.Definition, world, world.FacilityCity[slot], world.FacilityBuilding[slot], world.FacilityLevel[slot]);
            return Mathf.Clamp((total - left) * FullPercent / total, 0, FullPercent);
        }

        // Alarm veya durdurma bu barın rengini değiştirmez; onları kutunun çerçevesi gösterir.
        public Color ResearchColor(int slot)
        {
            if (_session.World.FacilityUpgradeDays[slot] > 0)
            {
                return Steel;
            }

            return FacilityCommands.IsReadyToUpgrade(_session.Definition, _session.World, slot) ? UiColors.FrameBlue : WorkingBar;
        }

        // Enerji harcayan tesis yalnızca fabrikadır: maden enerji kullanmaz, santral üretir. AR-GE'deki fabrika da harcamaz.
        public bool UsesEnergy(int slot)
        {
            int recipe = _session.World.FacilityRecipe[slot];
            return recipe != WorldState.NoRecipe
                && _session.Definition.Kinds[recipe] == RecipeKind.Factory
                && !FacilityCommands.IsUpgrading(_session.World, slot);
        }

        // Enerji tesis başına dağıtılmaz: fabrikaların tümü, talebin karşılanan oranı kadar hızlı çalışır.
        public int EnergyPercent()
        {
            return _session.World.EnergyFactoryPermille[_session.Player] * FullPercent / EconomyDefinition.Permille;
        }

        public FacilityStatus Status(int slot)
        {
            WorldState world = _session.World;
            if (world.FacilityDemolishDays[slot] > 0)
            {
                return new FacilityStatus { Text = "Yıkım: " + world.FacilityDemolishDays[slot] + " gün", TextColor = UiColors.Warn, BarColor = BuildingBar, Accent = UiColors.DangerTop };
            }

            if (world.FacilityBuildDays[slot] > 0)
            {
                return new FacilityStatus { Text = "İnşaat: " + world.FacilityBuildDays[slot] + " gün", TextColor = Steel, BarColor = BuildingBar, Accent = Steel };
            }

            if (world.FacilityPaused[slot])
            {
                // Oyuncunun kararıdır; girdisizlikten duran tesisin alarmıyla karışmasın diye ayrı yazılır ve uyarı rengi almaz.
                string upgrade = world.FacilityUpgradeDays[slot] > 0 ? " · AR-GE: " + world.FacilityUpgradeDays[slot] + " gün" : "";
                return new FacilityStatus { Text = "Durduruldu" + upgrade, TextColor = UiColors.Gold, BarColor = Muted, Accent = BuildingBar };
            }

            if (world.FacilityUpgradeDays[slot] > 0)
            {
                return new FacilityStatus { Text = "AR-GE: " + world.FacilityUpgradeDays[slot] + " gün", TextColor = Steel, BarColor = Steel, Accent = BuildingBar };
            }

            if (world.FacilityAlarm[slot] == WorldState.AlarmStopped)
            {
                return new FacilityStatus { Text = "Üretim durdu", TextColor = UiColors.Warn, BarColor = UiColors.Warn, Accent = UiColors.Alarm };
            }

            if (world.FacilityAlarm[slot] == WorldState.AlarmActive)
            {
                string missing = _session.ResourceViews[world.FacilityMissing[slot]].Name;
                return new FacilityStatus { Text = "Alarm: " + NumberFormat.Lower(missing) + " yok", TextColor = UiColors.Warn, BarColor = UiColors.Warn, Accent = UiColors.Alarm };
            }

            if (FacilityCommands.IsReadyToUpgrade(_session.Definition, world, slot))
            {
                // Hazır kutunun mavi çerçevesi yanıp söner; onu şehir paneli çizer, altındaki çerçeve sade kalır.
                return new FacilityStatus { Text = "Hazır", TextColor = UiColors.FrameBlue, BarColor = UiColors.FrameBlue, Accent = BuildingBar };
            }

            return new FacilityStatus { Text = "Çalışıyor", TextColor = Muted, BarColor = WorkingBar, Accent = BuildingBar };
        }
    }
}
