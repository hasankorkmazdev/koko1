using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Vergi penceresindeki terazi: sol kefede gelir, sağ kefede memnuniyet; artan yükselir, azalan iner.
    // Kefeler kolun çocuğudur ve kol kadar ters döner, böylece hep dik asılı kalırlar. Yerleri GeoWar.uss dosyasındadır.
    public sealed class TaxScale
    {
        private const float MaxTiltDegrees = 12f;
        private const float Permille = 1000f;

        private readonly VisualElement _beam;
        private readonly VisualElement _incomePan;
        private readonly VisualElement _satisfactionPan;

        public TaxScale(VisualElement parent, IconLibrary icons)
        {
            VisualElement scale = UiBuilder.Passive(parent, "gw-scale");
            _beam = icons.CreateScaleBeam();
            _beam.AddToClassList("gw-scale-beam");
            scale.Add(_beam);
            _incomePan = AddPan(icons, icons.CreateMoneyIcon(), "gw-scale-pan-left");
            _satisfactionPan = AddPan(icons, icons.CreateSatisfactionIcon(), "gw-scale-pan-right");

            // Sütun en üsttedir: göbeği kolun ortasını örter.
            VisualElement stand = icons.CreateScaleStand();
            stand.AddToClassList("gw-scale-stand");
            scale.Add(stand);
        }

        // Binde birle eğim: artıda gelir, ekside memnuniyet yukarıdadır.
        public void Show(int tiltPermille)
        {
            // Arayüzde artı açı saat yönüdür: soldaki gelir kefesi yükselir.
            float angle = MaxTiltDegrees * tiltPermille / Permille;
            _beam.style.rotate = new Rotate(angle);
            _incomePan.style.rotate = new Rotate(-angle);
            _satisfactionPan.style.rotate = new Rotate(-angle);
        }

        private VisualElement AddPan(IconLibrary icons, VisualElement load, string sideClass)
        {
            VisualElement pan = icons.CreateScalePan();
            pan.AddToClassList("gw-scale-pan");
            pan.AddToClassList(sideClass);
            _beam.Add(pan);
            load.AddToClassList("gw-scale-load");
            pan.Add(load);
            return pan;
        }
    }
}
