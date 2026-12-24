using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeoWar.Game
{
    // İkon yollarını ve kaynak görsellerini açılışta bir kez okur.
    public sealed class IconLibrary
    {
        private const string BuildingImageClass = "gw-building-image";
        private const string UnitImageClass = "gw-unit-image";

        private static readonly Color DimmedImageTint = UiColors.Hex("#7F7F7F");

        private readonly Dictionary<string, List<PathCommand>> _icons = new Dictionary<string, List<PathCommand>>();
        private readonly Dictionary<string, Texture2D> _resourceImages = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Texture2D> _buildingImages = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Texture2D> _unitImages = new Dictionary<string, Texture2D>();
        private readonly string _defaultUnitColor;
        private readonly Texture2D _treasuryImage;
        private readonly Texture2D _moneyImage;
        private readonly Texture2D _populationImage;
        private readonly Texture2D _satisfactionHighImage;
        private readonly Texture2D _satisfactionLowImage;
        private readonly Texture2D _surveyImage;
        private readonly Texture2D _researchImage;
        private readonly Texture2D _constructionStatusImage;
        private readonly Texture2D _researchStatusImage;
        private readonly Texture2D _demolishStatusImage;
        private readonly Texture2D _selectAllImage;
        private readonly Texture2D _disbandImage;
        private readonly Texture2D _capitalImage;
        private readonly Texture2D _alarmImage;
        private readonly Texture2D _rebellionImage;
        private readonly Texture2D _demolishImage;
        private readonly Texture2D _scaleStandImage;
        private readonly Texture2D _scaleBeamImage;
        private readonly Texture2D _scalePanImage;

        public IconLibrary(UiData data)
        {
            _treasuryImage = Resources.Load<Texture2D>(data.TreasuryIcon);
            _moneyImage = Resources.Load<Texture2D>(data.MoneyIcon);
            _populationImage = Resources.Load<Texture2D>(data.PopulationIcon);
            _satisfactionHighImage = Resources.Load<Texture2D>(data.SatisfactionHighIcon);
            _satisfactionLowImage = Resources.Load<Texture2D>(data.SatisfactionLowIcon);
            _surveyImage = Resources.Load<Texture2D>(data.SurveyIcon);
            _researchImage = Resources.Load<Texture2D>(data.ResearchIcon);
            _constructionStatusImage = Resources.Load<Texture2D>(data.ConstructionStatusIcon);
            _researchStatusImage = Resources.Load<Texture2D>(data.ResearchStatusIcon);
            _demolishStatusImage = Resources.Load<Texture2D>(data.DemolishStatusIcon);
            _selectAllImage = Resources.Load<Texture2D>(data.SelectAllIcon);
            _disbandImage = Resources.Load<Texture2D>(data.DisbandIcon);
            _capitalImage = Resources.Load<Texture2D>(data.CapitalIcon);
            _alarmImage = Resources.Load<Texture2D>(data.AlarmIcon);
            _rebellionImage = Resources.Load<Texture2D>(data.RebellionIcon);
            _demolishImage = Resources.Load<Texture2D>(data.DemolishIcon);
            _scaleStandImage = Resources.Load<Texture2D>(data.ScaleStandIcon);
            _scaleBeamImage = Resources.Load<Texture2D>(data.ScaleBeamIcon);
            _scalePanImage = Resources.Load<Texture2D>(data.ScalePanIcon);

            foreach (IconData icon in data.Icons)
            {
                _icons.Add(icon.Key, SvgPathParser.Parse(icon.Path));
            }

            foreach (ResourceGroupData group in data.ResourceGroups)
            {
                foreach (string key in group.Keys)
                {
                    Texture2D image = Resources.Load<Texture2D>(group.IconFolder + "/" + key);
                    if (image != null)
                    {
                        _resourceImages.Add(key, image);
                    }
                }
            }

            foreach (BuildingViewData building in data.Buildings)
            {
                Texture2D image = Resources.Load<Texture2D>(data.BuildingIconFolder + "/" + building.Key);
                if (image != null)
                {
                    _buildingImages.Add(building.Key, image);
                }
            }

            _defaultUnitColor = data.UnitColors[0];
            foreach (string key in data.UnitIcons)
            {
                _unitImages.Add(key, Resources.Load<Texture2D>(data.UnitIconFolder + "/" + key));
            }
        }

        public List<PathCommand> Get(string key)
        {
            return _icons[key];
        }

        // Görseli henüz üretilmemiş kaynak, ui.json'daki vektör ikonuyla çizilir.
        public VisualElement CreateResourceIcon(ResourceViewData view, float strokeWidth)
        {
            Texture2D image;
            if (!_resourceImages.TryGetValue(view.Key, out image))
            {
                return new IconElement(Get(view.Icon), UiColors.Hex(view.Tint), strokeWidth);
            }

            return CreateImage(image);
        }

        // Görseli henüz üretilmemiş tesis, ui.json'daki vektör ikonuyla çizilir.
        // Görsel kendi renklerini korur; kurulamayan tesiste karartılır.
        public VisualElement CreateBuildingIcon(BuildingViewData view, Color vectorColor, float strokeWidth, bool isDimmed = false)
        {
            Texture2D image;
            if (!_buildingImages.TryGetValue(view.Key, out image))
            {
                return new IconElement(Get(view.Icon), vectorColor, strokeWidth);
            }

            VisualElement element = CreateImage(image);
            element.AddToClassList(BuildingImageClass);
            if (isDimmed)
            {
                element.style.unityBackgroundImageTintColor = DimmedImageTint;
            }

            return element;
        }

        // Şeması olmayan simge: ekran başlıkları ve düşman kutusu.
        public VisualElement CreateUnitIcon(string key)
        {
            return CreateUnitIcon(key, _defaultUnitColor);
        }

        public VisualElement CreateUnitIcon(string key, string color)
        {
            VisualElement element = CreateImage(_unitImages[key]);
            element.AddToClassList(UnitImageClass);
            SetUnitColor(element, color);
            return element;
        }

        // Görsel beyaz gelir (IconImportRules.cs), renk doğrudan üstüne işler.
        public static void SetUnitColor(VisualElement icon, string color)
        {
            icon.style.unityBackgroundImageTintColor = UiColors.Hex(color);
        }

        public VisualElement CreateTreasuryIcon()
        {
            return CreateImage(_treasuryImage);
        }

        public VisualElement CreateMoneyIcon()
        {
            return CreateImage(_moneyImage);
        }

        public VisualElement CreatePopulationIcon()
        {
            return CreateImage(_populationImage);
        }

        public VisualElement CreateSurveyIcon()
        {
            return CreateImage(_surveyImage);
        }

        public VisualElement CreateResearchIcon()
        {
            return CreateImage(_researchImage);
        }

        // Tesisin durum işaretleri: inşaatta vinç, AR-GE'de mikroskop, yıkımda gülle. Başka yerdeki simgelerle karışmasın diye ayrı görsellerdir.
        public VisualElement CreateConstructionStatusIcon()
        {
            return CreateTinted(_constructionStatusImage, UiColors.Gold);
        }

        public VisualElement CreateResearchStatusIcon()
        {
            return CreateTinted(_researchStatusImage, UiColors.FrameBlue);
        }

        public VisualElement CreateDemolishStatusIcon()
        {
            return CreateTinted(_demolishStatusImage, UiColors.Warn);
        }

        public VisualElement CreateSelectAllIcon()
        {
            return CreateTinted(_selectAllImage, UiColors.Text);
        }

        public VisualElement CreateDisbandIcon()
        {
            return CreateTinted(_disbandImage, UiColors.Text);
        }

        public VisualElement CreateCapitalIcon()
        {
            return CreateImage(_capitalImage);
        }

        public VisualElement CreateAlarmIcon()
        {
            return CreateImage(_alarmImage);
        }

        // İsyan çıkınca aynı işaret kırmızıya döner.
        public void ShowAlarm(VisualElement icon, bool isRebellion)
        {
            icon.style.backgroundImage = new StyleBackground(isRebellion ? _rebellionImage : _alarmImage);
        }

        private static VisualElement CreateTinted(Texture2D image, Color color)
        {
            VisualElement element = CreateImage(image);
            element.style.unityBackgroundImageTintColor = color;
            return element;
        }

        public VisualElement CreateDemolishIcon()
        {
            return CreateImage(_demolishImage);
        }

        public VisualElement CreateScaleStand()
        {
            return CreateImage(_scaleStandImage);
        }

        public VisualElement CreateScaleBeam()
        {
            return CreateImage(_scaleBeamImage);
        }

        public VisualElement CreateScalePan()
        {
            return CreateImage(_scalePanImage);
        }

        public VisualElement CreateSatisfactionIcon()
        {
            return CreateImage(_satisfactionHighImage);
        }

        // Memnuniyet eşiği geçince aynı öğenin görseli değişir.
        public void ShowSatisfaction(VisualElement icon, bool isLow)
        {
            icon.style.backgroundImage = new StyleBackground(isLow ? _satisfactionLowImage : _satisfactionHighImage);
        }

        private static VisualElement CreateImage(Texture2D image)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.style.backgroundImage = new StyleBackground(image);
            return element;
        }
    }

    // Tasarımdaki 24 birimlik ikonları çizer. Sadece görünümü değişince yeniden çizilir.
    public sealed class IconElement : VisualElement
    {
        private const float ViewSize = 24f;

        private List<PathCommand> _path;
        private readonly float _strokeWidth;
        private bool _filled;
        private Color _color;

        public IconElement(List<PathCommand> path, Color color, float strokeWidth, bool filled = false)
        {
            _path = path;
            _color = color;
            _strokeWidth = strokeWidth;
            _filled = filled;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void SetPath(List<PathCommand> path)
        {
            if (_path != path)
            {
                _path = path;
                MarkDirtyRepaint();
            }
        }

        public void SetColor(Color color)
        {
            if (_color != color)
            {
                _color = color;
                MarkDirtyRepaint();
            }
        }

        public void SetFilled(bool filled)
        {
            if (_filled != filled)
            {
                _filled = filled;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            float scale = layout.width / ViewSize;
            if (float.IsNaN(scale) || scale <= 0f)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            PathPainter.Trace(painter, _path, scale);
            if (_filled)
            {
                painter.fillColor = _color;
                painter.Fill(FillRule.OddEven);
            }

            if (_strokeWidth <= 0f)
            {
                return;
            }

            painter.strokeColor = _color;
            painter.lineWidth = _strokeWidth * scale;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            painter.Stroke();
        }
    }

    // Bayraklar renkli katmanlardan oluşur; çevresine tasarımdaki koyu çerçeve çizilir.
    public sealed class FlagElement : VisualElement
    {
        private const float FrameThickness = 2f;

        private readonly List<List<PathCommand>> _layers = new List<List<PathCommand>>();
        private readonly List<Color> _colors = new List<Color>();
        private FlagData _data;
        private float _viewWidth;

        public FlagElement(FlagData data)
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            SetFlag(data);
        }

        // Panel başka ülkeye geçince bayrak değişir. Bayrağı olmayan ülkede yalnızca çerçeve kalmaz, hiçbir şey çizilmez.
        public void SetFlag(FlagData data)
        {
            if (_data == data)
            {
                return;
            }

            _data = data;
            _layers.Clear();
            _colors.Clear();
            _viewWidth = data != null ? data.Width : 0f;
            if (data != null)
            {
                foreach (FlagLayerData layer in data.Layers)
                {
                    _layers.Add(SvgPathParser.Parse(layer.Path));
                    _colors.Add(UiColors.Hex(layer.Fill));
                }
            }

            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            if (_viewWidth <= 0f || float.IsNaN(width) || width <= 0f)
            {
                return;
            }

            float scale = width / _viewWidth;

            MetalPanel.AddQuad(
                context,
                -FrameThickness,
                -FrameThickness,
                width + FrameThickness * 2f,
                height + FrameThickness * 2f,
                MapPalette.CountryLine,
                MapPalette.CountryLine);

            Painter2D painter = context.painter2D;
            for (int i = 0; i < _layers.Count; i++)
            {
                PathPainter.Trace(painter, _layers[i], scale);
                painter.fillColor = _colors[i];
                painter.Fill();
            }
        }
    }

    public static class PathPainter
    {
        public static void Trace(Painter2D painter, List<PathCommand> path, float scale)
        {
            painter.BeginPath();
            for (int i = 0; i < path.Count; i++)
            {
                PathCommand command = path[i];
                switch (command.Op)
                {
                    case PathOp.Move:
                        painter.MoveTo(new Vector2(command.X * scale, command.Y * scale));
                        break;
                    case PathOp.Line:
                        painter.LineTo(new Vector2(command.X * scale, command.Y * scale));
                        break;
                    case PathOp.Cubic:
                        painter.BezierCurveTo(
                            new Vector2(command.X1 * scale, command.Y1 * scale),
                            new Vector2(command.X2 * scale, command.Y2 * scale),
                            new Vector2(command.X * scale, command.Y * scale));
                        break;
                    case PathOp.Close:
                        painter.ClosePath();
                        break;
                }
            }
        }
    }
}
