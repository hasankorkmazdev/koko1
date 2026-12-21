using System;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Şehir panelindeki BİNAYI YIK düğmesinin onayı. Yıkım yalnızca buradaki düğmeyle başlar.
    public sealed class CloseFacilityView : WindowBase
    {
        private const int NoSlot = -1;

        private readonly GameSession _session;
        private readonly Action<int> _closed;
        private readonly Label _question;

        private int _slot = NoSlot;
        private int _building = WorldState.NoBuilding;

        public CloseFacilityView(VisualElement frame, GameSession session, Action<int> closed)
            : base(frame, session, WindowKind.Popup, "BİNAYI YIK", "gw-tax")
        {
            _session = session;
            _closed = closed;

            VisualElement body = UiBuilder.Passive(Root, "gw-tax-body");
            _question = UiBuilder.Text(body, "", "gw-survey-question");

            VisualElement buttons = UiBuilder.Passive(body, "gw-survey-buttons");
            MetalPanel cancel = UiBuilder.AddPopupButton(buttons, UiBuilder.MetalButton(), Close);
            UiBuilder.Text(cancel, "VAZGEÇ", "gw-f-oswald-700");

            MetalPanel confirm = UiBuilder.AddPopupButton(buttons, UiBuilder.DangerButton(), OnConfirm);
            UiBuilder.SetBorder(confirm, UiColors.DangerBorder);
            UiBuilder.Text(confirm, "YIK", "gw-f-oswald-700").style.color = Color.white;
        }

        public void Open(int slot)
        {
            if (!_session.CanClose(slot))
            {
                return;
            }

            _slot = slot;
            _building = _session.World.FacilityBuilding[slot];
            SetBuildingIcon(_building);
            Show();
            Refresh();
        }

        protected override void OnClosing()
        {
            _slot = NoSlot;
        }

        // Pencere açıkken şehir elden çıkabilir veya tesisin seviyesi artabilir.
        protected override void RefreshContent()
        {
            WorldState world = _session.World;
            if (!_session.CanClose(_slot) || world.FacilityBuilding[_slot] != _building)
            {
                Close();
                return;
            }

            _question.text = _session.BuildingViews[_building].Name + " (seviye " + NumberFormat.Roman(world.FacilityLevel[_slot])
                + ") yıkılacak. Yıkım " + OrderCosts.DemolishDays(_session.Definition, world, world.FacilityCity[_slot], _building)
                + " gün sürer; bu sürede tesis çalışmaz, slotu yıkım bitince boşalır. Seviyesi silinir, harcadığın nakit ve malzeme geri gelmez. Emin misin?";
        }

        private void OnConfirm()
        {
            int slot = _slot;
            if (slot != NoSlot && _session.CloseFacility(slot))
            {
                Debug.Log("GeoWarUi close facility slot=" + slot);
                Close();
                _closed(slot);
            }
        }
    }
}
