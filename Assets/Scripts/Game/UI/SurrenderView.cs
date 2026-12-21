using System;
using GeoWar.Map;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Koşulsuz teslimiyet: alınacak şehirler haritadan tek tek seçilir, bu panel seçimin sonucunu yazar. Açıkken oyun durur.
    public sealed class SurrenderView : WindowBase
    {
        private const int NoCountry = -1;
        private const float StatGap = 4f;
        private const float ActionGap = 6f;

        private static readonly Color DisabledText = UiColors.Hex("#7D7862");

        private readonly GameSession _session;
        private readonly Action _selectionChanged;
        private readonly Action _closed;
        private readonly Action<int> _returned;
        private readonly Action<int, int> _signed;
        private readonly Label _cities;
        private readonly Label _people;
        private readonly Label _risk;
        private readonly Label _result;
        private readonly MetalPanel _sign;
        private readonly Label _signText;

        private int _country = NoCountry;

        public SurrenderView(VisualElement frame, GameSession session, Action selectionChanged, Action closed, Action<int> returned, Action<int, int> signed)
            : base(frame, session, WindowKind.Panel, "KOŞULSUZ TESLİMİYET", "gw-surrender-panel", hasBack: true)
        {
            _session = session;
            _selectionChanged = selectionChanged;
            _closed = closed;
            _returned = returned;
            _signed = signed;
            Lead.AddToClassList("gw-window-lead-flag");

            VisualElement stats = UiBuilder.Passive(Root, "gw-stats");
            _cities = CountryPanelView.AddStat(stats, "Seçilen şehir", 0f);
            _people = CountryPanelView.AddStat(stats, "Nüfus", StatGap);
            _risk = CountryPanelView.AddStat(stats, "İsyan edebilir", StatGap);
            _result = UiBuilder.Text(Root, "", "gw-surrender-result");

            VisualElement choices = UiBuilder.Passive(Root, "gw-foreign-actions");
            CountryPanelView.AddAction(choices, "Hepsini seç", UiBuilder.MetalButton(), MapPalette.CountryLine, UiColors.Text, 0f, () => SelectAll(true));
            CountryPanelView.AddAction(choices, "Yalnız aldıklarım", UiBuilder.MetalButton(), MapPalette.CountryLine, UiColors.Text, ActionGap, () => SelectAll(false));

            _sign = UiBuilder.GoldButton().WithClick(OnSign);
            _sign.AddToClassList("gw-tax-all");
            Root.Add(_sign);
            _signText = UiBuilder.Text(_sign, "BARIŞI İMZALA", "gw-f-oswald-700");
        }

        // Masadaki şehirler ve oyuncunun seçtikleri; şehir sayısı uzunluğundadır.
        public bool[] Offered { get; private set; }

        public bool[] Selected { get; private set; }

        // Savaşta alınmış şehirler seçili gelir.
        public void Open(int country)
        {
            if (!_session.CanDemandSurrender(country))
            {
                return;
            }

            _country = country;
            Offered = _session.SurrenderCities(country, true);
            Selected = _session.SurrenderCities(country, false);
            SetIcon(new FlagElement(_session.CountryFlag(country)));
            SetSubtitle(_session.CountryTitle(country) + " · almak istediğin şehirlere dokun");
            Show();
            OnSelectionChanged("");
            Debug.Log("GeoWarUi surrender open country=" + _session.CountryKey(country) + " offered=" + Count(Offered) + " held=" + Count(Selected));
        }

        // Haritada dokunulan şehri seçer veya bırakır. Toprakla bağı kopan şehirler de seçimden düşer.
        public void Toggle(int city)
        {
            if (city == MapHitTest.NotFound || city >= Offered.Length || !Offered[city])
            {
                return;
            }

            string notice = "";
            string name = _session.Map.ProvinceNames[city];
            if (Selected[city])
            {
                int before = Count(Selected);
                Selected[city] = false;
                SurrenderCommands.DropUnreachable(_session.World, _session.Player, _country, Selected);
                int dropped = before - Count(Selected) - 1;
                notice = dropped > 0 ? name + " ile bağı kopan " + dropped + " şehir de bırakıldı. " : "";
            }
            else if (SurrenderCommands.Reachable(_session.World, _session.Player, _country, Selected)[city])
            {
                Selected[city] = true;
            }
            else
            {
                notice = name + " toprağına komşu değil; önce aradaki şehri seç. ";
            }

            OnSelectionChanged(notice);
            Debug.Log("GeoWarUi surrender tap city=" + city + " selected=" + Selected[city] + " count=" + Count(Selected));
        }

        // Ok ve geri hareketi ülke paneline döner, kapatma düğmesi haritaya.
        public override void GoBack()
        {
            int country = _country;
            base.GoBack();
            _returned(country);
        }

        protected override void OnClosing()
        {
            _country = NoCountry;
            _closed();
        }

        // Oyun bu sırada durur; oyuncu hızı yine de açabilir ve savaşın durumu değişebilir.
        protected override void RefreshContent()
        {
            if (!_session.CanDemandSurrender(_country))
            {
                Close();
                return;
            }

            Offered = _session.SurrenderCities(_country, true);
            SurrenderCommands.DropUnreachable(_session.World, _session.Player, _country, Selected);
            OnSelectionChanged("");
        }

        private void SelectAll(bool all)
        {
            Selected = _session.SurrenderCities(_country, all);
            OnSelectionChanged("");
            Debug.Log("GeoWarUi surrender select all=" + all + " count=" + Count(Selected));
        }

        private void OnSelectionChanged(string notice)
        {
            WorldState world = _session.World;
            int offered = 0;
            int selected = 0;
            int returned = 0;
            int restless = 0;
            long people = 0;
            for (int city = 0; city < Offered.Length; city++)
            {
                if (!Offered[city])
                {
                    continue;
                }

                offered++;
                if (Selected[city])
                {
                    selected++;
                    people += world.Population[city];
                    restless += SurrenderCommands.IsRestless(_session.Definition.Balance, world, city) ? 1 : 0;
                }
                else if (SurrenderCommands.IsHeld(world, _session.Player, _country, city))
                {
                    returned++;
                }
            }

            _cities.text = selected + " / " + offered;
            _people.text = NumberFormat.Compact(people);
            _risk.text = restless > 0 ? restless + " şehir" : "Yok";
            _risk.style.color = restless > 0 ? UiColors.Warn : UiColors.Text;
            _result.text = notice + ResultText(offered - selected, returned, selected > 0);
            _result.style.color = notice.Length > 0 ? UiColors.Warn : UiColors.Text;
            UiBuilder.ApplyGold(_sign, selected > 0);
            _signText.style.color = selected > 0 ? UiColors.DarkText : DisabledText;
            _selectionChanged();
        }

        private static string ResultText(int left, int returned, bool any)
        {
            if (!any)
            {
                return "En az bir şehir seçmelisin.";
            }

            if (left == 0)
            {
                return "Ülke sona erer; hazinesi ve bütün stoğu sana geçer.";
            }

            return "Kalan " + left + " şehir bağımsız ülke olarak sürer, hazinesi onda kalır, ordusu dağılır."
                + (returned > 0 ? " Aldığın " + returned + " şehir geri verilir." : "");
        }

        private static int Count(bool[] cities)
        {
            int count = 0;
            foreach (bool isIn in cities)
            {
                count += isIn ? 1 : 0;
            }

            return count;
        }

        private void OnSign()
        {
            int country = _country;
            int cities = Count(Selected);
            if (cities == 0 || !_session.SignSurrender(country, Selected))
            {
                return;
            }

            Debug.Log("GeoWarUi surrender signed country=" + _session.CountryKey(country) + " cities=" + cities);
            Close();
            _signed(country, cities);
        }
    }
}
