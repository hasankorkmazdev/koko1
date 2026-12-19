using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Birlik şeması ekleme ve değiştirme: docs/MILITARY.md 3 ve 10.
    public static class UnitTemplateCommands
    {
        public static void AddStarting(MilitaryDefinition definition, WorldState world, int country)
        {
            for (int i = 0; i < definition.StartingTemplateCount; i++)
            {
                world.CountryTemplates[country].Add(definition.StartingTemplate(i));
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

            world.CountryTemplates[country].Add(Saved(template));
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

            templates[index] = Saved(template);
            return true;
        }

        // Ekrandaki taslak sonradan değişse de kayıtlı şema değişmesin diye kopya saklanır.
        private static UnitTemplate Saved(UnitTemplate template)
        {
            UnitTemplate copy = template.Copy();
            copy.Name = copy.Name.Trim();
            return copy;
        }
    }
}
