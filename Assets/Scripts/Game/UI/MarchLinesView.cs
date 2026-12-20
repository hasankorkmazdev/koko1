using System.Collections.Generic;
using GeoWar.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // Haritadaki yürüyüş okları: yoldaki birliklerin kalan yolu, oyuncunun süren saldırıları ve henüz onaylanmamış emrin yolu.
    // Yazıların altında durur. Yalnızca kamera oynayınca veya birlik gözle görülür yol alınca yeniden çizilir.
    public sealed class MarchLinesView
    {
        // Birlik bu kadar ekran birimi ilerlemeden çizim yenilenmez.
        private const float RedrawStep = 0.5f;

        // Ok ucu il adının üstüne binmesin diye merkezden biraz önce biter. Kısa yolda boşluk ve uç yolla birlikte küçülür.
        private const float TargetGap = 9f;
        private const float MaxGapShare = 0.25f;
        private const float MaxHeadShare = 0.7f;
        private const float MinLength = 4f;

        // Ok ucunun genişliği, gövdenin ucun içine girdiği yer ve arkadaki girinti, uç uzunluğuna oranla.
        private const float HeadHalfWidth = 0.62f;
        private const float BodyReach = 0.82f;
        private const float HeadNotch = 0.22f;

        // Kat büyürken sivri uç, kenarlardan daha çok uzar; yoksa şerit uçta incelir.
        private const float GrowTip = 1.9f;
        private const float GrowSide = 1.5f;

        // Ok üst üste çizilen katlardan oluşur: koyu dış çizgi, açık kenar şeridi, koyu oluk ve kuyruktan uca açılan gövde.
        private sealed class Layer
        {
            public readonly float Width;
            public readonly float Grow;
            public readonly Color Color;
            public readonly Gradient Gradient;

            public Layer(float width, float grow, string tail, string tip)
            {
                Width = width;
                Grow = grow;
                Color = UiColors.Hex(tip);
                Gradient = new Gradient();
                Gradient.SetKeys(
                    new[] { new GradientColorKey(UiColors.Hex(tail), 0f), new GradientColorKey(Color, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            }
        }

        private const float PlanHead = 13f;
        private const float MarchHead = 10.5f;

        private static readonly Layer[] PlanLayers =
        {
            new Layer(8.6f, 1.3f, "#15120A", "#15120A"),
            new Layer(7f, 0.3f, "#A98F4C", "#F3E0A6"),
            new Layer(5.2f, -1.1f, "#3B2E0E", "#3B2E0E"),
            new Layer(3.8f, -1.9f, "#8F6F25", "#E0B84E")
        };

        private static readonly Layer[] MarchLayers =
        {
            new Layer(7f, 1.2f, "#12150B", "#12150B"),
            new Layer(5.6f, 0.2f, "#8C9A5E", "#D5E2A6"),
            new Layer(4.2f, -1f, "#2A3314", "#2A3314"),
            new Layer(3f, -1.7f, "#5F7132", "#9DB45A")
        };

        private sealed class Line
        {
            // Süren saldırının okunda null; o ok yerinde durur.
            public UnitMarch March;
            public Vector2 Position;
            public readonly List<Vector2> Curve = new List<Vector2>();
        }

        private readonly GameSession _session;
        private readonly VisualElement _canvas;
        private readonly List<Line> _lines = new List<Line>();
        private readonly List<Vector2> _planCurve = new List<Vector2>();
        private readonly List<Vector2> _points = new List<Vector2>();
        private readonly List<Vector2> _body = new List<Vector2>();
        private readonly List<CityBattle> _battles = new List<CityBattle>();
        private readonly List<int> _origins = new List<int>();
        private Vector2 _center;
        private float _zoom = 1f;

        public MarchLinesView(VisualElement parent, GameSession session)
        {
            _session = session;
            _canvas = UiBuilder.Passive(parent, "gw-layer");
            _canvas.generateVisualContent += Draw;
        }

        // Yola çıkan, yön değiştiren veya varan birlik olunca ve savaş başlayıp bitince çağrılır.
        public void Refresh()
        {
            _lines.Clear();
            foreach (UnitMarch march in _session.Marches)
            {
                var line = new Line { March = march };
                MarchPath.Fill(_session, march, _points);
                SetCurve(line);
                _lines.Add(line);
            }

            _session.CollectBattles(_battles);
            foreach (CityBattle battle in _battles)
            {
                if (battle.Attacker == _session.Player)
                {
                    AddAttack(battle);
                }
            }

            _canvas.MarkDirtyRepaint();
        }

        private void AddAttack(CityBattle battle)
        {
            MarchPath.FillOrigins(battle, _origins);
            foreach (int origin in _origins)
            {
                var line = new Line();
                _points.Clear();
                _points.Add(MarchPath.Center(_session, origin));
                _points.Add(MarchPath.Center(_session, battle.City));
                SetCurve(line);
                _lines.Add(line);
            }
        }

        public void ShowPlan(MarchPlan plan)
        {
            MarchPath.Fill(_session, plan.Route, 0, plan.LegKm, _points);
            MarchPath.Smooth(_points, _planCurve);
            _canvas.MarkDirtyRepaint();
        }

        public void HidePlan()
        {
            if (_planCurve.Count > 0)
            {
                _planCurve.Clear();
                _canvas.MarkDirtyRepaint();
            }
        }

        // Her karede çağrılır; birliklerden biri ekranda yer değiştirdiyse true döner.
        public bool Advance(float zoom)
        {
            bool moved = false;
            foreach (Line line in _lines)
            {
                if (line.March == null)
                {
                    continue;
                }

                MarchPath.Fill(_session, line.March, _points);
                if ((_points[0] - line.Position).magnitude * zoom >= RedrawStep)
                {
                    SetCurve(line);
                    moved = true;
                }
            }

            if (moved)
            {
                _canvas.MarkDirtyRepaint();
            }

            return moved;
        }

        public void UpdateView(Vector2 center, float zoom)
        {
            _center = center;
            _zoom = zoom;
            if (_lines.Count > 0 || _planCurve.Count > 0)
            {
                _canvas.MarkDirtyRepaint();
            }
        }

        private void SetCurve(Line line)
        {
            line.Position = _points[0];
            MarchPath.Smooth(_points, line.Curve);
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            painter.lineJoin = LineJoin.Round;
            painter.lineCap = LineCap.Round;
            foreach (Line line in _lines)
            {
                DrawArrow(painter, line.Curve, MarchLayers, MarchHead);
            }

            DrawArrow(painter, _planCurve, PlanLayers, PlanHead);
        }

        private void DrawArrow(Painter2D painter, List<Vector2> curve, Layer[] layers, float head)
        {
            float length = 0f;
            for (int i = 1; i < curve.Count; i++)
            {
                length += (curve[i] - curve[i - 1]).magnitude * _zoom;
            }

            if (length < MinLength)
            {
                return;
            }

            float gap = Mathf.Min(TargetGap, length * MaxGapShare);
            head = Mathf.Min(head, (length - gap) * MaxHeadShare);
            Vector2 tip = FillBody(curve, length - gap - head * BodyReach, length - gap);
            Vector2 direction = (tip - _body[_body.Count - 1]).normalized;
            foreach (Layer layer in layers)
            {
                DrawHead(painter, tip, direction, head, layer);
                StrokeBody(painter, layer);
            }

            // Gövdenin yuvarlak ucu, en üst kattaki ok ucunun üstünde kalmasın.
            DrawHead(painter, tip, direction, head, layers[layers.Length - 1]);
        }

        // Hattın bodyLength kadarını ekran biriminde _body listesine yazar, tipLength uzaklığındaki noktayı döndürür.
        private Vector2 FillBody(List<Vector2> curve, float bodyLength, float tipLength)
        {
            _body.Clear();
            Vector2 previous = ToScreen(curve[0]);
            _body.Add(previous);
            bool bodyEnded = false;
            float passed = 0f;
            for (int i = 1; i < curve.Count; i++)
            {
                Vector2 next = ToScreen(curve[i]);
                float step = (next - previous).magnitude;
                if (!bodyEnded && passed + step >= bodyLength)
                {
                    _body.Add(Vector2.Lerp(previous, next, (bodyLength - passed) / step));
                    bodyEnded = true;
                }

                if (passed + step >= tipLength)
                {
                    return Vector2.Lerp(previous, next, (tipLength - passed) / step);
                }

                if (!bodyEnded)
                {
                    _body.Add(next);
                }

                passed += step;
                previous = next;
            }

            return previous;
        }

        private Vector2 ToScreen(Vector2 world)
        {
            return new Vector2(
                MapLayout.ViewWidth * 0.5f + (world.x - _center.x) * _zoom,
                MapLayout.ViewHeight * 0.5f - (world.y - _center.y) * _zoom);
        }

        private void StrokeBody(Painter2D painter, Layer layer)
        {
            painter.strokeGradient = layer.Gradient;
            painter.lineWidth = layer.Width;
            painter.BeginPath();
            painter.MoveTo(_body[0]);
            for (int i = 1; i < _body.Count; i++)
            {
                painter.LineTo(_body[i]);
            }

            painter.Stroke();
        }

        private static void DrawHead(Painter2D painter, Vector2 tip, Vector2 direction, float size, Layer layer)
        {
            Vector2 side = new Vector2(-direction.y, direction.x) * (size * HeadHalfWidth + layer.Grow * GrowSide);
            Vector2 front = tip + direction * (layer.Grow * GrowTip);
            Vector2 back = tip - direction * (size + layer.Grow);
            painter.fillColor = layer.Color;
            painter.BeginPath();
            painter.MoveTo(front);
            painter.LineTo(back + side);
            painter.LineTo(back + direction * (size * HeadNotch));
            painter.LineTo(back - side);
            painter.ClosePath();
            painter.Fill();
        }
    }
}
