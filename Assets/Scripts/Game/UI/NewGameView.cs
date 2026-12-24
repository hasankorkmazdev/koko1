using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Ana menüdeki "Yeni oyun" düğmesinin onayı. Oyun yalnızca buradaki düğmeyle sıfırlanır.
    public sealed class NewGameView : WindowBase
    {
        private readonly Action _start;

        public NewGameView(VisualElement frame, GameSession session, Action start)
            : base(frame, session, WindowKind.Popup, "YENİ OYUN", "gw-tax")
        {
            _start = start;
            SetIcon("warning", true);

            VisualElement body = UiBuilder.Passive(Root, "gw-tax-body");
            UiBuilder.Text(body, "Oyun en baştan başlayacak. Bu oyundaki ilerlemen silinecek ve geri getirilemez. Emin misin?", "gw-survey-question");

            VisualElement buttons = UiBuilder.Passive(body, "gw-survey-buttons");
            UiBuilder.AddPopupButton(buttons, ButtonTone.Metal, "VAZGEÇ", Close);

            UiBuilder.AddPopupButton(buttons, ButtonTone.Danger, "BAŞTAN BAŞLA", OnConfirm);
        }

        public void Open()
        {
            Show();
        }

        protected override void RefreshContent()
        {
        }

        private void OnConfirm()
        {
            Debug.Log("GeoWarUi new game");
            _start();
        }
    }
}
