using System;
using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Birliği terhis etmenin onayı: geri dönecek asker ve ekipman burada yazar. Kural docs/MILITARY.md 6'dadır.
    public sealed class DisbandView : WindowBase
    {
        private const int PercentDivisor = 10;

        private readonly GameSession _session;
        private readonly Action _disbanded;
        private readonly Label _question;
        private readonly VisualElement _returns;
        private readonly GameButton _confirm;
        private readonly List<MilitaryUnit> _asked = new List<MilitaryUnit>();

        // İstenenlerden şu an terhis edilebilenler.
        private readonly List<MilitaryUnit> _ready = new List<MilitaryUnit>();

        public DisbandView(VisualElement frame, GameSession session, Action disbanded)
            : base(frame, session, WindowKind.Popup, "TERHİS ET", "gw-tax")
        {
            _session = session;
            _disbanded = disbanded;
            SetIcon(session.Icons.CreateDisbandIcon());

            VisualElement body = UiBuilder.Passive(Root, "gw-tax-body");
            _question = UiBuilder.Text(body, "", "gw-survey-question");
            _returns = UiBuilder.Passive(body);

            VisualElement buttons = UiBuilder.Passive(body, "gw-survey-buttons");
            UiBuilder.AddPopupButton(buttons, ButtonTone.Metal, "VAZGEÇ", Close);

            _confirm = UiBuilder.AddPopupButton(buttons, ButtonTone.Danger, "TERHİS ET", OnConfirm);
        }

        public void Open(List<MilitaryUnit> units)
        {
            if (units.Count == 0)
            {
                return;
            }

            _asked.Clear();
            _asked.AddRange(units);
            Show();
            Refresh();
            Debug.Log("GeoWarUi disband open units=" + _asked.Count + " ready=" + _ready.Count);
        }

        // Gün bitince çağrılır: birlik bu arada savaşa girebilir veya yok olabilir.
        protected override void RefreshContent()
        {
            _asked.RemoveAll(unit => _session.CheckDisband(unit) == DisbandBlock.NoUnit);
            if (_asked.Count == 0)
            {
                Close();
                return;
            }

            _ready.Clear();
            _ready.AddRange(_asked.FindAll(unit => _session.CheckDisband(unit) == DisbandBlock.None));
            bool canDisband = _ready.Count > 0;
            _confirm.style.display = canDisband ? DisplayStyle.Flex : DisplayStyle.None;
            _returns.Clear();
            SetSubtitle(_asked.Count == 1 ? _session.UnitTitle(_asked[0]) : _asked.Count + " birlik");
            if (!canDisband)
            {
                _question.text = BlockText(_session.CheckDisband(_asked[0]));
                return;
            }

            string who = _ready.Count == 1 ? _session.UnitTitle(_ready[0]) : _ready.Count + " birlik";
            string left = _ready.Count < _asked.Count ? " Savaşan veya yoldaki " + (_asked.Count - _ready.Count) + " birlik kalır." : "";
            _question.text = who + " dağıtılacak. Askerlerin tamamı bulunduğu şehrin nüfusuna, ekipmanın %"
                + _session.Military.DisbandEquipmentPermille / PercentDivisor + " kadarı stoğa döner." + left + " Emin misin?";
            ShowReturns();
        }

        private void ShowReturns()
        {
            long people = 0;
            foreach (MilitaryUnit unit in _ready)
            {
                people += unit.People;
            }

            AddRow("Nüfusa dönen asker", NumberFormat.Compact(people));
            var returned = new long[_session.Military.EquipmentResources.Length];
            for (int i = 0; i < returned.Length; i++)
            {
                foreach (MilitaryUnit unit in _ready)
                {
                    returned[i] += UnitCommands.DisbandReturnMilli(_session.Military, unit, i);
                }
            }

            UnitUiParts.AddReturnedEquipment(_session, _returns, returned);
        }

        private void AddRow(string caption, string value)
        {
            VisualElement row = UiBuilder.Passive(_returns, "gw-tax-row");
            UiBuilder.Text(row, caption, "gw-tax-row-caption", "gw-muted");
            UiBuilder.Text(row, value, "gw-f-700");
        }

        private static string BlockText(DisbandBlock block)
        {
            switch (block)
            {
                case DisbandBlock.Fighting: return "Savaşan birlik terhis edilemez. Önce savaşın bitmesi veya geri çekilmen gerekir.";
                case DisbandBlock.Marching: return "Yoldaki birlik terhis edilemez. Kendi şehirlerinden birine varınca edebilirsin.";
                default: return "Birlik kendi şehirlerinden birinde değil. Terhis etmek için kendi topraklarına getir.";
            }
        }

        private void OnConfirm()
        {
            int count = 0;
            foreach (MilitaryUnit unit in _ready)
            {
                count += _session.Disband(unit) ? 1 : 0;
            }

            if (count > 0)
            {
                Debug.Log("GeoWarUi disband done count=" + count + " units=" + _session.Units.Count);
                Close();
                _disbanded();
            }
        }
    }
}
