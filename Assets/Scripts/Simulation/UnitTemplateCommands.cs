using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Birlik şeması ekleme ve değiştirme: docs/MILITARY.md 3 ve 8.
    public static class UnitTemplateCommands
    {
        // Ülkenin oyuna başladığı şemalar; garnizon şeması yalnızca buradan gelir.
        public static void AddStarting(MilitaryDefinition definition, WorldState world, int country, List<UnitTemplateData> templates)
        {
            foreach (UnitTemplateData data in templates)
            {
                UnitTemplate template = definition.TemplateOf(data);
                if (!IsValid(definition, template))
                {
                    throw new InvalidOperationException("Başlangıç şeması geçersiz: " + data.Name);
                }

                world.CountryTemplates[country].Add(template);
            }
        }

        // Bir adım yukarı veya aşağı; sınırları aşmaz.
        public static int Stepped(MilitaryDefinition definition, int part, int count, bool isUp)
        {
            UnitPartData data = definition.Parts[part];
            return Math.Max(0, Math.Min(data.Max, isUp ? count + data.Step : count - data.Step));
        }

        public static bool HasName(UnitTemplate template)
        {
            return !string.IsNullOrWhiteSpace(template.Name);
        }

        public static bool HasParts(UnitTemplate template)
        {
            foreach (int count in template.Counts)
            {
                if (count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsValid(MilitaryDefinition definition, UnitTemplate template)
        {
            if (!HasName(template)
                || template.Name.Trim().Length > definition.MaxNameLength
                || string.IsNullOrEmpty(template.Icon)
                || string.IsNullOrEmpty(template.Color)
                || template.Type < 0
                || template.Type >= definition.UnitTypes.Length
                || template.Counts.Length != definition.Parts.Length
                || !HasParts(template))
            {
                return false;
            }

            for (int i = 0; i < template.Counts.Length; i++)
            {
                if (template.Counts[i] < 0 || template.Counts[i] > definition.Parts[i].Max)
                {
                    return false;
                }
            }

            return true;
        }

        // Oyuncu yalnızca birlik şeması ekler; garnizon şeması tektir ve oyun başında gelir.
        public static bool TryAdd(MilitaryDefinition definition, WorldState world, int country, UnitTemplate template)
        {
            if (template.IsGarrison || !IsValid(definition, template))
            {
                return false;
            }

            world.CountryTemplates[country].Add(Saved(template, 0));
            return true;
        }

        public static bool TryReplace(MilitaryDefinition definition, WorldState world, int country, int index, UnitTemplate template)
        {
            List<UnitTemplate> templates = world.CountryTemplates[country];
            if (index < 0 || index >= templates.Count || !IsValid(definition, template))
            {
                return false;
            }

            UnitTemplate current = templates[index];
            if (current.IsGarrison != template.IsGarrison
                || (current.IsGarrison && (current.Name != template.Name || current.Type != template.Type)))
            {
                return false;
            }

            templates[index] = Saved(template, current.LastNumber);
            ShowOnUnits(world, country, index, template);
            return true;
        }

        // Kurulmuş birlik eski şemasıyla kalır; yalnızca görünüşü, yani simgesi ve rengi yenilenir.
        private static void ShowOnUnits(WorldState world, int country, int index, UnitTemplate template)
        {
            foreach (MilitaryUnit unit in world.CountryUnits[country])
            {
                if (unit.TemplateIndex == index)
                {
                    unit.Template.Icon = template.Icon;
                    unit.Template.Color = template.Color;
                }
            }
        }

        // Ekrandaki taslak sonradan değişse de kayıtlı şema değişmesin diye kopya saklanır. Birlik numarası taslaktan alınmaz.
        private static UnitTemplate Saved(UnitTemplate template, int lastNumber)
        {
            UnitTemplate copy = template.Copy();
            copy.Name = copy.Name.Trim();
            copy.LastNumber = lastNumber;
            return copy;
        }
    }
}
