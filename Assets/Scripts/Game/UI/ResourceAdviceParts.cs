using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Kaynağın iki bölümü: "Nereye gidiyor" ve "Ne yapabilirsin". docs/TECH_PLAN.md 5.3.6.
    // Kaynak penceresi ve bilgi penceresi kullanır; her kaynakta görünür.
    public sealed class ResourceAdviceParts
    {
        // Listede ayrı satırla gösterilen kullanım sayısı; kalanı "Diğer" olur.
        private const int ShownUses = 3;
        private const int MaxRows = ResourceAdvice.MaxFixes + 1;
        private const int PercentDivisor = 10;
        private const float StrokeIcon = 2f;
        private const string NoteSeparator = " · ";

        private static readonly Color Muted = UiColors.Hex("#B5AE92");
        private static readonly Color[] UseColors =
        {
            UiColors.Hex("#CFAB52"),
            UiColors.Hex("#5C8FB0"),
            UiColors.Hex("#7FA05A"),
            UiColors.Hex("#8A8470")
        };

        private sealed class UseRow
        {
            public VisualElement Root;
            public VisualElement Swatch;
            public Label Name;
            public Label Amount;
        }

        private sealed class AdviceRow
        {
            public VisualElement Root;
            public IconElement Icon;
            public Label Title;
            public Label Note;
            public Label Gain;
            public Label Button;
        }

        private readonly GameSession _session;
        private readonly Action<int, Advice> _act;
        private readonly VisualElement _root;
        private readonly VisualElement _bar;
        private readonly VisualElement[] _segments = new VisualElement[ShownUses + 1];
        private readonly UseRow[] _useRows = new UseRow[ShownUses + 1];
        private readonly Label _noUse;
        private readonly Label _shortage;
        private readonly Label _nothing;
        private readonly AdviceRow[] _adviceRows = new AdviceRow[MaxRows];
        private readonly List<ResourceUse> _uses = new List<ResourceUse>();
        private readonly List<Advice> _advice = new List<Advice>();

        private int _resource = ResourceAdvice.NoResource;

        // act: satırın düğmesine basılınca kaynak ve öneriyle çağrılır; nereye gidileceğine pencereyi açan karar verir.
        public ResourceAdviceParts(VisualElement parent, GameSession session, Action<int, Advice> act)
        {
            _session = session;
            _act = act;
            _root = UiBuilder.Passive(parent, "gw-advice");

            UiBuilder.Text(_root, "Nereye gidiyor? · günlük", "gw-resource-group", "gw-f-oswald-600");
            _bar = UiBuilder.Passive(_root, "gw-advice-bar");
            for (int i = 0; i < _segments.Length; i++)
            {
                _segments[i] = UiBuilder.Passive(_bar, "gw-advice-segment");
                _segments[i].style.backgroundColor = UseColors[i];
                _useRows[i] = MakeUseRow(UseColors[i]);
            }

            _noUse = UiBuilder.Text(_root, "Şu an tüketilmiyor.", "gw-info-text", "gw-muted");
            _shortage = UiBuilder.Text(_root, "", "gw-info-text", "gw-advice-shortage");

            UiBuilder.Text(_root, "Ne yapabilirsin? · günlük artış", "gw-resource-group", "gw-f-oswald-600");
            for (int i = 0; i < _adviceRows.Length; i++)
            {
                int index = i;
                _adviceRows[i] = MakeAdviceRow(() => OnAct(index));
            }

            _nothing = UiBuilder.Text(_root, "Şu an yapılabilecek bir şey yok.", "gw-info-text", "gw-muted");
        }

        // Gün bitince çağrılır; her karede değil.
        public void Refresh(int resource)
        {
            _resource = resource;
            RefreshUses(_session.World);
            RefreshAdvice();
        }

        private UseRow MakeUseRow(Color color)
        {
            VisualElement root = UiBuilder.Passive(_root, "gw-advice-use");
            var row = new UseRow
            {
                Root = root,
                Swatch = UiBuilder.Passive(root, "gw-advice-swatch"),
                Name = UiBuilder.Text(root, "", "gw-advice-use-name"),
                Amount = UiBuilder.Text(root, "", "gw-advice-use-amount", "gw-f-700")
            };
            row.Swatch.style.backgroundColor = color;
            return row;
        }

        private AdviceRow MakeAdviceRow(Action click)
        {
            VisualElement root = UiBuilder.Passive(_root, "gw-info-row", "gw-advice-row");
            var icon = new IconElement(_session.Icons.Get("warning"), UiColors.Gold, StrokeIcon);
            icon.AddToClassList("gw-advice-icon");
            root.Add(icon);

            VisualElement text = UiBuilder.Passive(root, "gw-info-row-text");
            var row = new AdviceRow
            {
                Root = root,
                Icon = icon,
                Title = UiBuilder.Text(text, "", "gw-info-city", "gw-f-600"),
                Note = UiBuilder.Text(text, "", "gw-info-note"),
                Gain = UiBuilder.Text(root, "", "gw-info-amount", "gw-f-700")
            };
            row.Note.style.color = Muted;

            MetalPanel button = UiBuilder.MetalButton().WithHitOutset(0f, UiBuilder.SmallButtonHitOutset).WithClick(click);
            button.AddToClassList("gw-text-button");
            button.AddToClassList("gw-advice-button");
            root.Add(button);
            row.Button = UiBuilder.Text(button, "", "gw-f-700");
            return row;
        }

        private void RefreshUses(WorldState world)
        {
            ResourceUses.Collect(world, _session.Player, _resource, _uses);
            long total = 0;
            foreach (ResourceUse use in _uses)
            {
                total += use.AmountMilli;
            }

            _bar.style.display = total > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            for (int i = 0; i < _useRows.Length; i++)
            {
                bool isOther = i == ShownUses;
                long amount = isOther ? OtherMilli() : i < _uses.Count ? _uses[i].AmountMilli : 0;
                bool used = amount > 0;
                _segments[i].style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                _segments[i].style.flexGrow = used ? amount : 0;
                _useRows[i].Root.style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (used)
                {
                    _useRows[i].Name.text = isOther ? "Diğer" : UseName(_uses[i].Use);
                    _useRows[i].Amount.text = NumberFormat.Amount(amount);
                }
            }

            long shortage = world.DailyShortage[_session.Player * world.ResourceCount + _resource];
            _noUse.style.display = total == 0 && shortage == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _shortage.style.display = shortage > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _shortage.text = "Stok yetmediği için günde " + NumberFormat.Amount(shortage) + " ihtiyaç karşılanamıyor.";
        }

        private long OtherMilli()
        {
            long other = 0;
            for (int i = ShownUses; i < _uses.Count; i++)
            {
                other += _uses[i].AmountMilli;
            }

            return other;
        }

        private string UseName(int use)
        {
            WorldState world = _session.World;
            if (ResourceUses.IsProduction(world, use))
            {
                return _session.ResourceViews[use].Name + " üretimi";
            }

            switch (use - world.ResourceCount)
            {
                case ResourceUses.EnergyPlants:
                    return "Enerji santralleri";
                case ResourceUses.People:
                    return "Halk tüketimi";
                case ResourceUses.Army:
                    return "Ordu";
                default:
                    return "Fabrika bakımı";
            }
        }

        private void RefreshAdvice()
        {
            ResourceAdvice.Collect(_session.Definition, _session.World, _session.Player, _resource, _advice);
            for (int i = 0; i < _adviceRows.Length; i++)
            {
                bool used = i < _advice.Count;
                _adviceRows[i].Root.style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (used)
                {
                    FillAdvice(_adviceRows[i], _advice[i]);
                }
            }

            _nothing.style.display = _advice.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void FillAdvice(AdviceRow row, Advice advice)
        {
            bool isMarket = advice.Kind == AdviceKind.Market;
            row.Gain.text = isMarket ? "" : NumberFormat.SignedAmount(advice.GainMilli);
            row.Gain.style.color = UiColors.Good;
            row.Icon.SetPath(_session.Icons.Get(IconKey(advice.Kind)));

            switch (advice.Kind)
            {
                case AdviceKind.Energy:
                    row.Title.text = "Enerji yetmiyor";
                    row.Note.text = advice.Count + " fabrika %" + _session.World.EnergyFactoryPermille[_session.Player] / PercentDivisor + " hızla çalışıyor";
                    row.Button.text = "Enerji";
                    break;
                case AdviceKind.Stopped:
                    string missing = _session.ResourceViews[advice.Missing].Name;
                    row.Title.text = advice.Count + " tesis durdu";
                    row.Note.text = NumberFormat.Lower(missing) + " eksik";
                    row.Button.text = missing;
                    break;
                case AdviceKind.Upgrade:
                    int level = _session.World.FacilityLevel[advice.Slot];
                    row.Title.text = advice.Count > 1 ? advice.Count + " tesis geliştirmeye hazır" : "Geliştirmeye hazır";
                    row.Note.text = _session.Map.ProvinceNames[advice.City] + NoteSeparator + "Sv " + NumberFormat.Roman(level) + "→" + NumberFormat.Roman(level + 1)
                        + NoteSeparator + NumberFormat.Amount(advice.CostMilli) + " nakit";
                    row.Button.text = "Git";
                    break;
                case AdviceKind.Build:
                    row.Title.text = "Yeni " + NumberFormat.Lower(_session.BuildingViews[advice.Building].Name);
                    row.Note.text = _session.Map.ProvinceNames[advice.City] + NoteSeparator + NumberFormat.Amount(advice.CostMilli) + " nakit"
                        + NoteSeparator + OrderCosts.BuildDays(_session.Definition, _session.World, advice.City, advice.Building) + " gün";
                    row.Button.text = "Kur";
                    break;
                default:
                    row.Title.text = "Pazardan al";
                    row.Note.text = _session.CountryTitle(advice.Seller) + NoteSeparator + "birimi " + NumberFormat.Amount(advice.CostMilli)
                        + NoteSeparator + advice.Days + " günde gelir" + NoteSeparator + NumberFormat.Amount(advice.GainMilli) + " satışta";
                    row.Button.text = "Pazar";
                    break;
            }
        }

        private static string IconKey(AdviceKind kind)
        {
            switch (kind)
            {
                case AdviceKind.Energy:
                    return "bolt";
                case AdviceKind.Stopped:
                    return "warning";
                case AdviceKind.Upgrade:
                    return "upgrade";
                case AdviceKind.Build:
                    return "plus";
                default:
                    return "chart";
            }
        }

        private void OnAct(int index)
        {
            if (index < _advice.Count)
            {
                Debug.Log("GeoWarUi advice=" + _advice[index].Kind + " resource=" + _session.Definition.ResourceKeys[_resource]);
                _act(_resource, _advice[index]);
            }
        }
    }
}
