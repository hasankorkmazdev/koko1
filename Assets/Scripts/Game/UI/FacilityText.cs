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

        // Ürün bir kaynaksa adı yazılmaz; ekranda simgesiyle yanına konur.
        public string RateAmount(int building, int recipe, int level)
        {
            EconomyDefinition definition = _session.Definition;
            if (recipe == WorldState.NoRecipe)
            {
                return _session.BuildingViews[building].Produces;
            }

            string text = "Günde " + DailyAmount(recipe, level, EconomyDefinition.Permille);
            return definition.Kinds[recipe] == RecipeKind.Energy ? text + " enerji" : text;
        }

        // Bir günde çıkan miktar: 5 günde 1 tank "0,2" yazar. Çıkarma tesisinde yatağın yoğunluğuyla çarpılır.
        public string DailyAmount(int recipe, int level, int depositPermille)
        {
            EconomyDefinition definition = _session.Definition;
            int speed = EconomySimulator.LevelSpeedPermille(definition.Balance, level);
            long amountMilli = definition.Kinds[recipe] == RecipeKind.Energy
                ? definition.EnergyMilliPerDay[recipe]
                : definition.OutputMilliPerDay[definition.OutputStart[recipe]];
            return NumberFormat.Daily(amountMilli * speed / EconomyDefinition.Permille * depositPermille / EconomyDefinition.Permille);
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
            return _session.Definition.Kinds[recipe] == RecipeKind.Energy ? "Günlük enerji" : "Günlük üretim";
        }

        public string Owner(int slot)
        {
            WorldState world = _session.World;
            if (!world.FacilityPrivate[slot])
            {
                return "Devlet";
            }

            return "Şirket · devlet payı %" + world.FacilityStateSharePermille[slot] / 10;
        }

        public int ExperiencePercent(int slot)
        {
            WorldState world = _session.World;
            long need = FacilityCommands.ExperienceNeeded(_session.Definition, world.FacilityLevel[slot]);
            return need > 0 ? (int)(world.FacilityExperience[slot] * FullPercent / need) : FullPercent;
        }

        public FacilityStatus Status(int slot)
        {
            WorldState world = _session.World;
            if (world.FacilityBuildDays[slot] > 0)
            {
                return new FacilityStatus { Text = "İnşaat: " + world.FacilityBuildDays[slot] + " gün", TextColor = Steel, BarColor = BuildingBar, Accent = Steel };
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
                return new FacilityStatus { Text = "Alarm: " + MissingInput(slot) + " yok", TextColor = UiColors.Warn, BarColor = UiColors.Warn, Accent = UiColors.Alarm };
            }

            if (FacilityCommands.IsReadyToUpgrade(_session.Definition, world, slot))
            {
                return new FacilityStatus { Text = "Hazır", TextColor = UiColors.Gold, BarColor = UiColors.Gold, Accent = UiColors.Gold };
            }

            return new FacilityStatus { Text = "Çalışıyor", TextColor = Muted, BarColor = WorkingBar, Accent = BuildingBar };
        }

        // Alarmdaki tesisin eksik girdisini bulur.
        private string MissingInput(int slot)
        {
            EconomyDefinition definition = _session.Definition;
            WorldState world = _session.World;
            int recipe = world.FacilityRecipe[slot];
            int stockBase = _session.Player * world.ResourceCount;
            for (int input = definition.InputStart[recipe]; input < definition.InputStart[recipe + 1]; input++)
            {
                int resource = definition.InputResource[input];
                if (world.Stock[stockBase + resource] < definition.InputMilliPerDay[input])
                {
                    return NumberFormat.Lower(_session.ResourceViews[resource].Name);
                }
            }

            int upkeep = world.FacilityMachineDays[slot] <= 0 ? definition.Machine : definition.Spare;
            return NumberFormat.Lower(_session.ResourceViews[upkeep].Name);
        }
    }
}
