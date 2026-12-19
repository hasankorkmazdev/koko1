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
        private const int OneDay = 1;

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

        // Çıkarma tesisinde üretim yatağın yoğunluğuyla çarpılır.
        // Ürün bir kaynaksa adı yazılmaz; ekranda simgesiyle yanına konur.
        public string RateAmount(int building, int recipe, int level, int depositPermille = EconomyDefinition.Permille)
        {
            EconomyDefinition definition = _session.Definition;
            if (recipe == WorldState.NoRecipe)
            {
                return _session.BuildingViews[building].Produces;
            }

            int days = definition.RecipeDays[recipe];
            string amount = CycleAmount(recipe, level, depositPermille);
            string text = days == OneDay ? "Günde " + amount : days + " günde " + amount;
            return definition.Kinds[recipe] == RecipeKind.Energy ? text + " enerji" : text;
        }

        // Bir üretim turunda çıkan miktar; tur uzunluğunu RateCaption yazar.
        public string CycleAmount(int recipe, int level, int depositPermille)
        {
            EconomyDefinition definition = _session.Definition;
            int speed = EconomySimulator.LevelSpeedPermille(definition.Balance, level);
            long amountMilli = definition.Kinds[recipe] == RecipeKind.Energy
                ? definition.EnergyMilliPerCycle[recipe]
                : definition.OutputMilliPerCycle[definition.OutputStart[recipe]];
            return NumberFormat.Milli(amountMilli * speed / EconomyDefinition.Permille * depositPermille / EconomyDefinition.Permille);
        }

        // Bir üretim turunda harcanan girdiler, ör. "6 çelik + 4 yedek parça".
        public string InputAmounts(int recipe, int level)
        {
            EconomyDefinition definition = _session.Definition;
            int speed = EconomySimulator.LevelSpeedPermille(definition.Balance, level);
            var parts = new List<string>();
            for (int input = definition.InputStart[recipe]; input < definition.InputStart[recipe + 1]; input++)
            {
                string amount = NumberFormat.Milli(definition.InputMilliPerCycle[input] * speed / EconomyDefinition.Permille);
                parts.Add(amount + " " + NumberFormat.Lower(_session.ResourceViews[definition.InputResource[input]].Name));
            }

            return string.Join(" + ", parts);
        }

        public string RateCaption(int recipe)
        {
            EconomyDefinition definition = _session.Definition;
            int days = definition.RecipeDays[recipe];
            string period = days == OneDay ? "Günlük " : days + " günlük ";
            return period + (definition.Kinds[recipe] == RecipeKind.Energy ? "enerji" : "üretim");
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
