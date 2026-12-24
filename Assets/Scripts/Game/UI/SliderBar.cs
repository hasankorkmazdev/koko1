using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Parmakla sürüklenen çubuk. Dokunulan yere atlar ve parmağı izler; değer aralığın adımlarına oturur.
    // Dokunma alanı görünen çubuktan yüksek, gerçek bir kutudur.
    public sealed class SliderBar : VisualElement
    {
        private const float FullPercent = 100f;

        private readonly StepRange _range;
        private readonly Action<int> _changed;
        private readonly VisualElement _rail;
        private readonly VisualElement _fill;
        private readonly VisualElement _knob;

        public SliderBar(StepRange range, Action<int> changed)
        {
            _range = range;
            _changed = changed;
            AddToClassList("gw-slider");

            _rail = UiBuilder.Passive(this, "gw-slider-rail");
            _fill = UiBuilder.Passive(_rail, "gw-slider-fill");
            _knob = UiBuilder.Passive(_rail, "gw-slider-knob");

            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerCancelEvent>(evt => this.ReleasePointer(evt.pointerId));
        }

        public int Value { get; private set; }

        // Koddan verilen değer; geri bildirim çağrılmaz.
        public void SetValue(int value)
        {
            Value = value;
            Length place = Length.Percent(_range.FractionOf(value) * FullPercent);
            _fill.style.width = place;
            _knob.style.left = place;
        }

        // Bir değerin yerini çubuğun altında yazıyla gösterir.
        public void AddMark(int value, string text)
        {
            VisualElement mark = UiBuilder.Passive(_rail, "gw-slider-mark");
            mark.style.left = Length.Percent(_range.FractionOf(value) * FullPercent);
            UiBuilder.Passive(mark, "gw-slider-tick");
            UiBuilder.Text(mark, text, "gw-slider-text", "gw-muted");
            _knob.BringToFront();
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            this.CapturePointer(evt.pointerId);
            Follow(evt.position);
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (this.HasPointerCapture(evt.pointerId))
            {
                Follow(evt.position);
                evt.StopPropagation();
            }
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            this.ReleasePointer(evt.pointerId);
            evt.StopPropagation();
        }

        private void Follow(Vector2 position)
        {
            float width = _rail.layout.width;
            if (float.IsNaN(width) || width <= 0f)
            {
                return;
            }

            int value = _range.ValueAt(_rail.WorldToLocal(position).x / width);
            if (value != Value)
            {
                SetValue(value);
                _changed(value);
            }
        }
    }
}
