using System;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Şehir panelindeki Ara düğmesinden açılan küçük onay penceresi: harcanacak para ve süre.
    // Arama yalnızca buradaki düğmeyle başlar.
    public sealed class SurveyView
    {
        private const int NoCity = -1;
        private const string ChangeArrow = " → ";

        private static readonly Color Muted = UiColors.Hex("#B5AE92");

        private readonly GameSession _session;
        private readonly Action _changed;
        private readonly VisualElement _scrim;
        private readonly MetalPanel _window;
        private readonly Label _name;
        private readonly Label _question;
        private readonly Label _treasury;
        private readonly Label _days;
        private readonly MetalPanel _confirm;
        private readonly Label _confirmLabel;

        private int _city = NoCity;

        public SurveyView(VisualElement frame, GameSession session, Action changed)
        {
            _session = session;
            _changed = changed;

            _scrim = new MetalPanel().WithGradient(UiColors.Clear, UiColors.Clear).WithClick(Close);
            _scrim.AddToClassList("gw-scrim");
            _scrim.style.display = DisplayStyle.None;
            frame.Add(_scrim);

            _window = new MetalPanel().WithGradient(UiBuilder.PanelTop, UiBuilder.PanelBottom).WithRivets();
            _window.AddToClassList("gw-tax");
            _window.style.display = DisplayStyle.None;
            frame.Add(_window);

            VisualElement header = UiBuilder.Passive(_window, "gw-info-header");
            VisualElement title = UiBuilder.Passive(header, "gw-panel-title");
            UiBuilder.Text(title, "KAYNAK ARA", "gw-tag", "gw-tag-small");
            _name = UiBuilder.Text(title, "", "gw-panel-sub");
            UiBuilder.CloseButton(header, session, Close);

            VisualElement body = UiBuilder.Passive(_window, "gw-tax-body");
            _question = UiBuilder.Text(body, "", "gw-survey-question");
            _treasury = AddRow(body, "Hazine");
            _days = AddRow(body, "Süre");

            VisualElement buttons = UiBuilder.Passive(body, "gw-survey-buttons");
            MetalPanel cancel = UiBuilder.MetalButton().WithClick(Close);
            cancel.AddToClassList("gw-tax-all");
            cancel.AddToClassList("gw-survey-button");
            buttons.Add(cancel);
            UiBuilder.Text(cancel, "VAZGEÇ", "gw-f-oswald-700");

            _confirm = UiBuilder.GoldButton().WithClick(OnConfirm);
            _confirm.AddToClassList("gw-tax-all");
            _confirm.AddToClassList("gw-survey-button");
            buttons.Add(_confirm);
            _confirmLabel = UiBuilder.Text(_confirm, "", "gw-f-oswald-700");
        }

        public bool IsOpen
        {
            get { return _city != NoCity; }
        }

        // Arama sürerken pencere açılmaz; kalan gün düğmenin üstünde yazar.
        public void Open(int city)
        {
            SurveyBlock block = _session.CheckSurvey(city);
            if (block == SurveyBlock.NotOwnCity || block == SurveyBlock.InProgress)
            {
                return;
            }

            _city = city;
            _name.text = _session.Map.ProvinceNames[city];
            _scrim.BringToFront();
            _window.BringToFront();
            _scrim.style.display = DisplayStyle.Flex;
            _window.style.display = DisplayStyle.Flex;
            Refresh();
            Debug.Log("GeoWarUi survey open city=" + city);
        }

        public void Close()
        {
            if (_city == NoCity)
            {
                return;
            }

            _city = NoCity;
            _scrim.style.display = DisplayStyle.None;
            _window.style.display = DisplayStyle.None;
        }

        // Gün bitince çağrılır; hazine her gün değişir, şehir elden çıkabilir.
        public void Refresh()
        {
            if (_city == NoCity)
            {
                return;
            }

            SurveyBlock block = _session.CheckSurvey(_city);
            if (block == SurveyBlock.NotOwnCity || block == SurveyBlock.InProgress)
            {
                Close();
                return;
            }

            long cost = OrderCosts.SurveyMoneyMilli(_session.Definition, _session.World, _city);
            long money = _session.World.Money[_session.Player];
            bool canStart = block == SurveyBlock.None;

            _question.text = block == SurveyBlock.CityFull
                ? "Bu şehirdeki bütün kaynaklar zaten bulundu."
                : NumberFormat.Amount(cost) + " para harcanacak, kaynak çıkmayabilir. Aramak istediğine emin misin?";
            _treasury.text = NumberFormat.Amount(money) + (canStart ? ChangeArrow + NumberFormat.Amount(money - cost) : "");
            _treasury.style.color = block == SurveyBlock.NoMoney ? UiColors.Warn : UiColors.Text;
            _days.text = OrderCosts.SurveyDays(_session.Definition, _session.World, _city) + " gün";

            UiBuilder.ApplyGold(_confirm, canStart);
            _confirmLabel.style.color = canStart ? UiColors.DarkText : Muted;
            _confirmLabel.text = block == SurveyBlock.NoMoney ? "PARA YETMİYOR" : "ARA";
        }

        private static Label AddRow(VisualElement parent, string caption)
        {
            VisualElement row = UiBuilder.Passive(parent, "gw-tax-row");
            UiBuilder.Text(row, caption, "gw-tax-row-caption", "gw-muted");
            return UiBuilder.Text(row, "", "gw-f-700");
        }

        private void OnConfirm()
        {
            int city = _city;
            if (city != NoCity && _session.StartSurvey(city))
            {
                Debug.Log("GeoWarUi survey start city=" + city);
                Close();
                _changed();
            }
        }
    }
}
