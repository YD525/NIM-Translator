using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace NIM.Controls
{
    // Claude wrote this UI for me. I mostly just sat back and watched the show.
    // When it comes to UI, YD525 has zero artistic bone in his body~
    public enum GlassTheme { Aurora, Neon, Sunset, Emerald, Sakura, Gold, Frost }

    public enum RibbonStyle { Wave, Silk, Twist, Voice, None }

    public partial class GlassPanel : UserControl
    {
        private Canvas _HaloHost;
        private Path _Halo;
        private Canvas _Body;
        private Rectangle _Backdrop;
        private Rectangle _Tint;
        private Ellipse _Bloom;
        private Path _InnerGlow;
        private Canvas _Ribbons;
        private Rectangle _Noise;
        private Path _Border;
        private Ellipse _TopFlare;
        private Ellipse _BottomFlare;
        private StackPanel _Header;
        private Path _Icon;
        private TextBlock _TitleText;
        private TextBlock _SubTitleText;

        private Color _Accent;
        private Color _Secondary;
        private Color _Tertiary;
        private Color _Glow;
        private Color _Base;
        private Color[] _CustomRibbon = new Color[0];

        // Effects declared in a template are frozen (read-only), so the ones we modify are created here
        private readonly DropShadowEffect _IconGlow = new DropShadowEffect { ShadowDepth = 0 };
        private readonly BlurEffect _HaloBlur = new BlurEffect();
        private readonly BlurEffect _BackdropBlur = new BlurEffect { RenderingBias = RenderingBias.Performance };

        private VisualBrush _BackdropBrush;
        private Rect _LastViewbox = Rect.Empty;
        private double _Time;
        // Timer instead of CompositionTarget.Rendering: subscribing to that keeps WPF rendering at full frame rate
        private readonly DispatcherTimer _Timer = new DispatcherTimer(DispatcherPriority.Render);
        private int _LastTick;

        private static ImageBrush _NoiseBrush;

        #region DependencyProperties

        private static DependencyProperty Register<T>(string Name, T Default)
        {
            return DependencyProperty.Register(Name, typeof(T), typeof(GlassPanel),
                new PropertyMetadata(Default, (Sender, E) => ((GlassPanel)Sender).Refresh()));
        }

        public static readonly DependencyProperty ThemeProperty = Register("Theme", GlassTheme.Aurora);
        public static readonly DependencyProperty RibbonProperty = Register("Ribbon", RibbonStyle.Wave);
        public static readonly DependencyProperty AccentColorProperty = Register<Color?>("AccentColor", null);
        public static readonly DependencyProperty SecondaryColorProperty = Register<Color?>("SecondaryColor", null);
        public static readonly DependencyProperty TertiaryColorProperty = Register<Color?>("TertiaryColor", null);
        public static readonly DependencyProperty TintColorProperty = Register<Color?>("TintColor", null);
        public static readonly DependencyProperty GlowColorProperty = Register<Color?>("GlowColor", null);
        public static readonly DependencyProperty GlowRadiusProperty = Register("GlowRadius", 18d);
        public static readonly DependencyProperty GlowOpacityProperty = Register("GlowOpacity", 0.55d);
        public static readonly DependencyProperty InnerGlowOpacityProperty = Register("InnerGlowOpacity", 0.35d);
        public static readonly DependencyProperty IsGlowPulsingProperty = Register("IsGlowPulsing", false);
        public static readonly DependencyProperty ShowFlareProperty = Register("ShowFlare", true);
        public static readonly DependencyProperty CornerRadiusProperty = Register("CornerRadius", 24d);
        public static readonly DependencyProperty GlassOpacityProperty = Register("GlassOpacity", 0.55d);
        public static readonly DependencyProperty NoiseOpacityProperty = Register("NoiseOpacity", 0.6d);
        public static readonly DependencyProperty BlurRadiusProperty = Register("BlurRadius", 30d);
        public static readonly DependencyProperty BlurSourceProperty = Register<FrameworkElement>("BlurSource", null);
        public static readonly DependencyProperty IsAnimatedProperty = Register("IsAnimated", true);
        public static readonly DependencyProperty AnimationSpeedProperty = Register("AnimationSpeed", 1d);

        public static readonly DependencyProperty ThemeColorProperty = Register<Color?>("ThemeColor", null);
        public static readonly DependencyProperty RibbonColorsProperty = Register<string>("RibbonColors", null);
        public static readonly DependencyProperty IconProperty = Register<Geometry>("Icon", null);
        public static readonly DependencyProperty IconColorProperty = Register<Color?>("IconColor", null);
        public static readonly DependencyProperty IconSizeProperty = Register("IconSize", 40d);
        public static readonly DependencyProperty IconThicknessProperty = Register("IconThickness", 2.5d);
        public static readonly DependencyProperty IsIconFilledProperty = Register("IsIconFilled", false);
        public static readonly DependencyProperty TitleProperty = Register<string>("Title", null);
        public static readonly DependencyProperty SubTitleProperty = Register<string>("SubTitle", null);

        /// <summary>A single color; the whole palette is derived from it</summary>
        public Color? ThemeColor { get { return (Color?)GetValue(ThemeColorProperty); } set { SetValue(ThemeColorProperty, value); } }
        /// <summary>Ribbon colors, comma separated, any count</summary>
        public string RibbonColors { get { return (string)GetValue(RibbonColorsProperty); } set { SetValue(RibbonColorsProperty, value); } }
        public Geometry Icon { get { return (Geometry)GetValue(IconProperty); } set { SetValue(IconProperty, value); } }
        public Color? IconColor { get { return (Color?)GetValue(IconColorProperty); } set { SetValue(IconColorProperty, value); } }
        public double IconSize { get { return (double)GetValue(IconSizeProperty); } set { SetValue(IconSizeProperty, value); } }
        public double IconThickness { get { return (double)GetValue(IconThicknessProperty); } set { SetValue(IconThicknessProperty, value); } }
        public bool IsIconFilled { get { return (bool)GetValue(IsIconFilledProperty); } set { SetValue(IsIconFilledProperty, value); } }
        public string Title { get { return (string)GetValue(TitleProperty); } set { SetValue(TitleProperty, value); } }
        public string SubTitle { get { return (string)GetValue(SubTitleProperty); } set { SetValue(SubTitleProperty, value); } }

        public static readonly DependencyProperty TitleColorProperty = Register<Color?>("TitleColor", null);
        public static readonly DependencyProperty SubTitleColorProperty = Register<Color?>("SubTitleColor", null);
        public static readonly DependencyProperty RibbonLengthProperty = Register("RibbonLength", 1d);

        public Color? TitleColor { get { return (Color?)GetValue(TitleColorProperty); } set { SetValue(TitleColorProperty, value); } }
        public Color? SubTitleColor { get { return (Color?)GetValue(SubTitleColorProperty); } set { SetValue(SubTitleColorProperty, value); } }
        /// <summary>Ribbon length factor, default 1, smaller is shorter (no effect on Voice, which spans the full width)</summary>
        public double RibbonLength { get { return (double)GetValue(RibbonLengthProperty); } set { SetValue(RibbonLengthProperty, value); } }

        public static readonly DependencyProperty AnimationFpsProperty = Register("AnimationFps", 30);

        /// <summary>Animation frame rate, lower uses less GPU</summary>
        public int AnimationFps { get { return (int)GetValue(AnimationFpsProperty); } set { SetValue(AnimationFpsProperty, value); } }

        public GlassTheme Theme { get { return (GlassTheme)GetValue(ThemeProperty); } set { SetValue(ThemeProperty, value); } }
        public RibbonStyle Ribbon { get { return (RibbonStyle)GetValue(RibbonProperty); } set { SetValue(RibbonProperty, value); } }
        public Color? AccentColor { get { return (Color?)GetValue(AccentColorProperty); } set { SetValue(AccentColorProperty, value); } }
        public Color? SecondaryColor { get { return (Color?)GetValue(SecondaryColorProperty); } set { SetValue(SecondaryColorProperty, value); } }
        public Color? TertiaryColor { get { return (Color?)GetValue(TertiaryColorProperty); } set { SetValue(TertiaryColorProperty, value); } }
        public Color? TintColor { get { return (Color?)GetValue(TintColorProperty); } set { SetValue(TintColorProperty, value); } }
        public Color? GlowColor { get { return (Color?)GetValue(GlowColorProperty); } set { SetValue(GlowColorProperty, value); } }
        public double GlowRadius { get { return (double)GetValue(GlowRadiusProperty); } set { SetValue(GlowRadiusProperty, value); } }
        public double GlowOpacity { get { return (double)GetValue(GlowOpacityProperty); } set { SetValue(GlowOpacityProperty, value); } }
        public double InnerGlowOpacity { get { return (double)GetValue(InnerGlowOpacityProperty); } set { SetValue(InnerGlowOpacityProperty, value); } }
        public bool IsGlowPulsing { get { return (bool)GetValue(IsGlowPulsingProperty); } set { SetValue(IsGlowPulsingProperty, value); } }
        public bool ShowFlare { get { return (bool)GetValue(ShowFlareProperty); } set { SetValue(ShowFlareProperty, value); } }
        public double CornerRadius { get { return (double)GetValue(CornerRadiusProperty); } set { SetValue(CornerRadiusProperty, value); } }
        public double GlassOpacity { get { return (double)GetValue(GlassOpacityProperty); } set { SetValue(GlassOpacityProperty, value); } }
        public double NoiseOpacity { get { return (double)GetValue(NoiseOpacityProperty); } set { SetValue(NoiseOpacityProperty, value); } }
        public double BlurRadius { get { return (double)GetValue(BlurRadiusProperty); } set { SetValue(BlurRadiusProperty, value); } }
        /// <summary>Background element to blur; it must not contain this control</summary>
        public FrameworkElement BlurSource { get { return (FrameworkElement)GetValue(BlurSourceProperty); } set { SetValue(BlurSourceProperty, value); } }
        /// <summary>Master animation switch (ribbon flow and glow pulse); no timer runs when False</summary>
        public bool IsAnimated { get { return (bool)GetValue(IsAnimatedProperty); } set { SetValue(IsAnimatedProperty, value); } }
        public double AnimationSpeed { get { return (double)GetValue(AnimationSpeedProperty); } set { SetValue(AnimationSpeedProperty, value); } }

        #endregion

        public GlassPanel()
        {
            InitializeComponent();

            _Timer.Tick += OnTick;

            SizeChanged += (Sender, E) => Refresh();
            IsVisibleChanged += (Sender, E) => UpdateRenderingHook();
            Loaded += (Sender, E) =>
            {
                LayoutUpdated -= OnLayoutUpdated;
                LayoutUpdated += OnLayoutUpdated;
                Refresh();
            };
            Unloaded += (Sender, E) =>
            {
                LayoutUpdated -= OnLayoutUpdated;
                _Timer.Stop();
            };
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _HaloHost = (Canvas)GetTemplateChild("PART_HaloHost");
            _Halo = (Path)GetTemplateChild("PART_Halo");
            _Body = (Canvas)GetTemplateChild("PART_Body");
            _Backdrop = (Rectangle)GetTemplateChild("PART_Backdrop");
            _Tint = (Rectangle)GetTemplateChild("PART_Tint");
            _Bloom = (Ellipse)GetTemplateChild("PART_Bloom");
            _InnerGlow = (Path)GetTemplateChild("PART_InnerGlow");
            _Ribbons = (Canvas)GetTemplateChild("PART_Ribbons");
            _Noise = (Rectangle)GetTemplateChild("PART_Noise");
            _Border = (Path)GetTemplateChild("PART_Border");
            _TopFlare = (Ellipse)GetTemplateChild("PART_TopFlare");
            _BottomFlare = (Ellipse)GetTemplateChild("PART_BottomFlare");

            _Header = (StackPanel)GetTemplateChild("PART_Header");
            _Icon = (Path)GetTemplateChild("PART_Icon");
            _TitleText = (TextBlock)GetTemplateChild("PART_Title");
            _SubTitleText = (TextBlock)GetTemplateChild("PART_SubTitle");

            _Icon.Effect = _IconGlow;
            _Halo.Effect = _HaloBlur;
            _Backdrop.Effect = _BackdropBlur;

            Refresh();
        }

        #region Build

        private void LoadPalette()
        {
            string[] P;
            switch (Theme)
            {
                case GlassTheme.Neon: P = new[] { "#00F0FF", "#FF2BD6", "#8A5CFF", "#141030" }; break;
                case GlassTheme.Sunset: P = new[] { "#FFB25B", "#FF5E7E", "#B968FF", "#2E1830" }; break;
                case GlassTheme.Emerald: P = new[] { "#5CFFC0", "#23B5A8", "#B6FF6B", "#0E2A2C" }; break;
                case GlassTheme.Sakura: P = new[] { "#FFB7D5", "#C79BFF", "#FFE1EC", "#33203A" }; break;
                case GlassTheme.Gold: P = new[] { "#FFD36B", "#FF9A3C", "#FFF1C2", "#2A2014" }; break;
                case GlassTheme.Frost: P = new[] { "#E8F6FF", "#9CC8FF", "#C9E4FF", "#2A3A55" }; break;
                default: P = new[] { "#5CC8FF", "#8B5CFF", "#5CF2D0", "#22305C" }; break;
            }

            if (ThemeColor != null)
            {
                Color Main = ThemeColor.Value;
                _Accent = AccentColor ?? Main;
                _Secondary = SecondaryColor ?? ShiftHue(Main, 50);
                _Tertiary = TertiaryColor ?? ShiftHue(Main, -40);
                _Base = TintColor ?? Mix(Color.FromRgb(16, 18, 30), Main, 0.22);
            }
            else
            {
                _Accent = AccentColor ?? Parse(P[0]);
                _Secondary = SecondaryColor ?? Parse(P[1]);
                _Tertiary = TertiaryColor ?? Parse(P[2]);
                _Base = TintColor ?? Parse(P[3]);
            }

            _Glow = GlowColor ?? _Accent;
            _CustomRibbon = ParseList(RibbonColors);
        }

        private void Refresh()
        {
            if (_Body == null) return;

            LoadPalette();
            UpdateHeader();

            double W = ActualWidth, H = ActualHeight;
            if (W < 2 || H < 2) return;

            double R = Math.Max(0, Math.Min(CornerRadius, Math.Min(W, H) / 2));
            var Outline = new RectangleGeometry(new Rect(0, 0, W, H), R, R);
            var Edge = new RectangleGeometry(new Rect(0.7, 0.7, W - 1.4, H - 1.4), R, R);

            _Body.Clip = Outline;

            // Outer glow: clip out the panel interior to keep the glass clean. Clip on the parent so it applies after the blur
            double Pad = GlowRadius * 3 + 20;
            _HaloHost.Clip = new CombinedGeometry(GeometryCombineMode.Exclude,
                new RectangleGeometry(new Rect(-Pad, -Pad, W + Pad * 2, H + Pad * 2)), Outline);
            _Halo.Data = Edge;
            _Halo.Stroke = Diagonal(255, 200, 200, 255);
            _Halo.Opacity = GlowOpacity;
            _HaloBlur.Radius = GlowRadius;

            _InnerGlow.Data = Edge;
            _InnerGlow.Stroke = new SolidColorBrush(_Glow);
            _InnerGlow.Opacity = InnerGlowOpacity;

            _Border.Data = Edge;
            _Border.Stroke = Diagonal(255, 80, 90, 230);

            byte A = (byte)(255 * Clamp(GlassOpacity));
            _Tint.Width = W;
            _Tint.Height = H;
            _Tint.Fill = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(With(Mix(_Base, _Accent, 0.30), A), 0),
                new GradientStop(With(_Base, (byte)(A * 0.85)), 0.45),
                new GradientStop(With(Mix(_Base, _Secondary, 0.30), A), 1)
            }, new Point(0, 0), new Point(1, 1));

            double BloomSize = H * 1.3;
            _Bloom.Width = BloomSize;
            _Bloom.Height = BloomSize;
            Canvas.SetLeft(_Bloom, H * 0.22 - BloomSize / 2);
            Canvas.SetTop(_Bloom, H * 0.20 - BloomSize / 2);
            _Bloom.Fill = new RadialGradientBrush(With(_Accent, 70), With(_Accent, 0));

            _Noise.Width = W;
            _Noise.Height = H;
            _Noise.Fill = GetNoiseBrush();
            _Noise.Opacity = NoiseOpacity;

            PlaceFlare(_TopFlare, W * 0.41, 0.7, W * 0.20);
            PlaceFlare(_BottomFlare, W * 0.41, H - 0.7, W * 0.16);

            SetupBackdrop(W, H);
            DrawRibbons();
            UpdateRenderingHook();
        }

        private void UpdateHeader()
        {
            _Icon.Data = Icon;
            _Icon.Visibility = Icon != null ? Visibility.Visible : Visibility.Collapsed;
            _Icon.Width = IconSize;
            _Icon.Height = IconSize;

            Color C = IconColor ?? Mix(_Accent, Colors.White, 0.3);
            var Brush = new SolidColorBrush(C);
            _Icon.Stroke = IsIconFilled ? null : Brush;
            _Icon.Fill = IsIconFilled ? Brush : null;
            _Icon.StrokeThickness = IconThickness;
            _IconGlow.Color = IconColor ?? _Accent;
            _IconGlow.BlurRadius = 16;

            SetText(_TitleText, Title);
            SetText(_SubTitleText, SubTitle);

            SetColor(_TitleText, TitleColor);
            SetColor(_SubTitleText, SubTitleColor);
            _SubTitleText.Opacity = SubTitleColor == null ? 0.65 : 1;

            bool HasHeader = Icon != null || !string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(SubTitle);
            _Header.Visibility = HasHeader ? Visibility.Visible : Visibility.Collapsed;
        }

        private static void SetText(TextBlock Block, string Text)
        {
            Block.Text = Text;
            Block.Visibility = string.IsNullOrEmpty(Text) ? Visibility.Collapsed : Visibility.Visible;
        }

        private static void SetColor(TextBlock Block, Color? Value)
        {
            if (Value == null) Block.ClearValue(TextBlock.ForegroundProperty);
            else Block.Foreground = new SolidColorBrush(Value.Value);
        }

        private void PlaceFlare(Ellipse Flare, double X, double Y, double Width)
        {
            Flare.Visibility = ShowFlare ? Visibility.Visible : Visibility.Collapsed;
            Flare.Width = Width;
            Canvas.SetLeft(Flare, X - Width / 2);
            Canvas.SetTop(Flare, Y - Flare.Height / 2);
            Flare.Fill = new RadialGradientBrush(new GradientStopCollection
            {
                new GradientStop(Colors.White, 0),
                new GradientStop(With(_Glow, 170), 0.35),
                new GradientStop(With(_Glow, 0), 1)
            });
        }

        private Brush Diagonal(byte A0, byte A1, byte A2, byte A3)
        {
            Color First = GlowColor ?? _Accent;
            return new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(With(Mix(First, Colors.White, 0.35), A0), 0),
                new GradientStop(With(First, A1), 0.28),
                new GradientStop(With(GlowColor ?? _Secondary, A2), 0.68),
                new GradientStop(With(Mix(GlowColor ?? _Tertiary, Colors.White, 0.25), A3), 1)
            }, new Point(0, 0), new Point(1, 1));
        }

        private void SetupBackdrop(double W, double H)
        {
            if (BlurSource == null)
            {
                _Backdrop.Visibility = Visibility.Collapsed;
                _Backdrop.Fill = null;
                _BackdropBrush = null;
                return;
            }

            if (_BackdropBrush == null || _BackdropBrush.Visual != BlurSource)
            {
                _BackdropBrush = new VisualBrush(BlurSource)
                {
                    ViewboxUnits = BrushMappingMode.Absolute,
                    Stretch = Stretch.Fill
                };
            }

            // Larger than the panel to avoid dark edges after blurring
            double M = BlurRadius;
            _Backdrop.Visibility = Visibility.Visible;
            _Backdrop.Fill = _BackdropBrush;
            _Backdrop.Width = W + M * 2;
            _Backdrop.Height = H + M * 2;
            Canvas.SetLeft(_Backdrop, -M);
            Canvas.SetTop(_Backdrop, -M);
            _BackdropBlur.Radius = BlurRadius;

            _LastViewbox = Rect.Empty;
            UpdateViewbox();
        }

        private void OnLayoutUpdated(object Sender, EventArgs E)
        {
            UpdateViewbox();
        }

        private void UpdateViewbox()
        {
            if (_BackdropBrush == null || !IsVisible || !BlurSource.IsVisible) return;
            if (PresentationSource.FromVisual(this) == null || PresentationSource.FromVisual(BlurSource) == null) return;

            double M = BlurRadius;
            Point Origin = TransformToVisual(BlurSource).Transform(new Point(0, 0));
            var Box = new Rect(Origin.X - M, Origin.Y - M, ActualWidth + M * 2, ActualHeight + M * 2);

            if (Box == _LastViewbox) return;
            _LastViewbox = Box;
            _BackdropBrush.Viewbox = Box;
        }

        #endregion

        #region Ribbons

        private void DrawRibbons()
        {
            _Ribbons.Children.Clear();
            double W = ActualWidth, H = ActualHeight;

            switch (Ribbon)
            {
                case RibbonStyle.Wave: DrawWave(W, H); break;
                case RibbonStyle.Silk: DrawSilk(W, H); break;
                case RibbonStyle.Twist: DrawTwist(W, H); break;
                case RibbonStyle.Voice: DrawVoice(W, H); break;
            }
        }

        // X: 0..1 of panel width; Y: height ratio measured up from the bottom edge
        private static readonly double[][] _WaveLayers =
        {
            new[] { .60,-.02, .70,.11, .79,.25, .86,.36, .92,.39, .97,.35, 1.02,.32 },
            new[] { .57,-.02, .66,.07, .73,.15, .80,.19, .88,.21, .95,.25, 1.02,.30 },
            new[] { .79,-.02, .85,.05, .91,.12, .96,.16, 1.02,.13 }
        };

        private void DrawWave(double W, double H)
        {
            Color[] Palette = RibbonPalette(_Accent, _Secondary, _Tertiary);

            for (int Layer = 0; Layer < _WaveLayers.Length; Layer++)
            {
                double[] Data = _WaveLayers[Layer];
                var Points = new Point[Data.Length / 2];

                for (int I = 0; I < Points.Length; I++)
                {
                    double X = Data[I * 2], Y = Data[I * 2 + 1];
                    double Sway = I == 0 ? 0 : 0.035 * Math.Sin(_Time * 1.1 + I * 0.9 + (Layer + 1) * 1.7);
                    Points[I] = new Point(RibbonX(X) * W, H - (Y + Sway) * H);
                }

                Color C = Palette[Layer % Palette.Length];

                var Fill = new StreamGeometry();
                using (StreamGeometryContext Context = Fill.Open())
                {
                    Context.BeginFigure(Points[0], true, true);
                    Spline(Context, Points, false);
                    Context.LineTo(new Point(W + 10, H + 10), false, false);
                    Context.LineTo(new Point(Points[0].X, H + 10), false, false);
                }
                Fill.Freeze();
                Add(Fill, new LinearGradientBrush(With(C, 120), With(C, 10), 90), null, 0);

                Geometry Crest = Curve(Points);
                Add(Crest, null, FadeIn(C, 55), 6);
                Add(Crest, null, FadeIn(Mix(C, Colors.White, 0.35), 230), 1.3);
            }
        }

        private void DrawSilk(double W, double H)
        {
            const int Lines = 22, Samples = 40;
            Color[] Palette = RibbonPalette(_Secondary, _Accent, _Tertiary);

            for (int L = 0; L < Lines; L++)
            {
                double K = L / (double)(Lines - 1);
                var Points = new Point[Samples];

                for (int I = 0; I < Samples; I++)
                {
                    double T = I / (double)(Samples - 1);
                    double X = 0.30 + 0.72 * T;
                    double Upper = 0.22 * Math.Sin(T * 5.2 + _Time * 0.8);
                    double Lower = 0.14 * Math.Sin(T * 7.6 - _Time * 0.6 + 2.0);
                    double Y = Smooth(T) * (0.22 + Upper * (1 - K) + Lower * K + 0.06 * K);
                    Points[I] = new Point(RibbonX(X) * W, H - Y * H);
                }

                Color C = Sample(Palette, K);
                Add(Curve(Points), null, FadeIn(C, (byte)(70 + 110 * Math.Abs(K - 0.5) * 2)), 0.9);
            }
        }

        private void DrawTwist(double W, double H)
        {
            const int Samples = 48;
            Color[] Palette = RibbonPalette(_Secondary, _Accent, _Tertiary);

            for (int Band = 0; Band < 3; Band++)
            {
                var Top = new Point[Samples];
                var Bottom = new Point[Samples];

                for (int I = 0; I < Samples; I++)
                {
                    double T = I / (double)(Samples - 1);
                    double X = (0.18 + Band * 0.08) + (0.84 - Band * 0.08) * T;
                    double Phase = T * (6.0 + Band) + _Time * (0.7 + Band * 0.2) + Band * 2.1;
                    double Base = 0.08 + 0.16 * T;
                    Top[I] = new Point(RibbonX(X) * W, H - Smooth(T) * (Base + 0.14 * Math.Sin(Phase)) * H);
                    Bottom[I] = new Point(RibbonX(X) * W, H - Smooth(T) * (Base + 0.14 * Math.Sin(Phase + 1.1)) * H);
                }

                Color C = Palette[Band % Palette.Length];
                var Reverse = (Point[])Bottom.Clone();
                Array.Reverse(Reverse);

                var Shape = new StreamGeometry { FillRule = FillRule.Nonzero };
                using (StreamGeometryContext Context = Shape.Open())
                {
                    Context.BeginFigure(Top[0], true, true);
                    Spline(Context, Top, false);
                    Context.LineTo(Reverse[0], false, false);
                    Spline(Context, Reverse, false);
                }
                Shape.Freeze();

                Add(Shape, FadeIn(C, 80), null, 0);
                Add(Curve(Top), null, FadeIn(Mix(C, Colors.White, 0.4), 220), 1.2);
                Add(Curve(Bottom), null, FadeIn(C, 150), 0.8);
            }
        }

        private void DrawVoice(double W, double H)
        {
            const int Samples = 72;
            Color[] Palette = RibbonPalette(_Accent, _Secondary, _Tertiary, Mix(_Accent, _Secondary, 0.5));

            for (int L = 0; L < 4; L++)
            {
                var Points = new Point[Samples];

                for (int I = 0; I < Samples; I++)
                {
                    double T = I / (double)(Samples - 1);
                    double Envelope = Math.Pow(Math.Sin(Math.PI * T), 3);
                    double Wave = Math.Sin(T * (14 + L * 3) - _Time * (2.0 + L * 0.5) + L);
                    Points[I] = new Point(T * W, H * 0.82 - Wave * Envelope * H * (0.13 - L * 0.022));
                }

                Geometry Line = Curve(Points);
                Add(Line, null, Edges(Palette[L % Palette.Length], 50), 6);
                Add(Line, null, Edges(Palette[L % Palette.Length], 230), 1.2);
            }
        }

        private void Add(Geometry Data, Brush Fill, Brush Stroke, double Thickness)
        {
            _Ribbons.Children.Add(new Path
            {
                Data = Data,
                Fill = Fill,
                Stroke = Stroke,
                StrokeThickness = Thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
        }

        private static Geometry Curve(Point[] Points)
        {
            var Geometry = new StreamGeometry();
            using (StreamGeometryContext Context = Geometry.Open())
            {
                Context.BeginFigure(Points[0], false, false);
                Spline(Context, Points, true);
            }
            Geometry.Freeze();
            return Geometry;
        }

        // Catmull-Rom to cubic Bezier; the curve passes through every point
        private static void Spline(StreamGeometryContext Context, Point[] P, bool Stroked)
        {
            for (int I = 0; I < P.Length - 1; I++)
            {
                Point P0 = P[Math.Max(I - 1, 0)];
                Point P1 = P[I];
                Point P2 = P[I + 1];
                Point P3 = P[Math.Min(I + 2, P.Length - 1)];

                Point C1 = P1 + (P2 - P0) / 6;
                Point C2 = P2 - (P3 - P1) / 6;
                Context.BezierTo(C1, C2, P2, Stroked, true);
            }
        }

        #endregion

        #region Animation

        private void UpdateRenderingHook()
        {
            bool Enable = IsAnimated && IsLoaded && IsVisible && (Ribbon != RibbonStyle.None || IsGlowPulsing);
            if (!Enable)
            {
                _Timer.Stop();
                return;
            }

            TimeSpan Interval = TimeSpan.FromMilliseconds(1000d / Math.Max(1, Math.Min(60, AnimationFps)));
            if (_Timer.Interval != Interval) _Timer.Interval = Interval;

            if (!_Timer.IsEnabled)
            {
                _LastTick = Environment.TickCount;
                _Timer.Start();
            }
        }

        private void OnTick(object Sender, EventArgs E)
        {
            int Now = Environment.TickCount;
            double Delta = unchecked(Now - _LastTick) / 1000d;
            _LastTick = Now;

            _Time += Math.Max(0, Math.Min(Delta, 0.1)) * AnimationSpeed;

            if (IsGlowPulsing)
                _Halo.Opacity = GlowOpacity * (0.7 + 0.3 * Math.Sin(_Time * 2.4));

            if (Ribbon != RibbonStyle.None)
                DrawRibbons();
        }

        #endregion

        #region Helpers

        private static ImageBrush GetNoiseBrush()
        {
            if (_NoiseBrush != null) return _NoiseBrush;

            const int Size = 128;
            var Pixels = new byte[Size * Size * 4];
            var Random = new Random(7);

            for (int I = 0; I < Pixels.Length; I += 4)
            {
                byte Gray = Random.Next(2) == 0 ? (byte)0 : (byte)255;
                Pixels[I] = Gray;
                Pixels[I + 1] = Gray;
                Pixels[I + 2] = Gray;
                Pixels[I + 3] = (byte)Random.Next(22);
            }

            BitmapSource Bitmap = BitmapSource.Create(Size, Size, 96, 96, PixelFormats.Bgra32, null, Pixels, Size * 4);
            Bitmap.Freeze();

            _NoiseBrush = new ImageBrush(Bitmap)
            {
                TileMode = TileMode.Tile,
                ViewportUnits = BrushMappingMode.Absolute,
                Viewport = new Rect(0, 0, Size, Size)
            };
            _NoiseBrush.Freeze();
            return _NoiseBrush;
        }

        private static Brush FadeIn(Color C, byte Alpha)
        {
            return new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(With(C, 0), 0),
                new GradientStop(With(C, Alpha), 0.55),
                new GradientStop(With(C, Alpha), 1)
            }, new Point(0, 0), new Point(1, 0));
        }

        private static Brush Edges(Color C, byte Alpha)
        {
            return new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(With(C, 0), 0),
                new GradientStop(With(C, Alpha), 0.5),
                new GradientStop(With(C, 0), 1)
            }, new Point(0, 0), new Point(1, 0));
        }

        // Scale anchored at the right edge
        private double RibbonX(double X)
        {
            return 1 - (1 - X) * Math.Max(0, RibbonLength);
        }

        private Color[] RibbonPalette(params Color[] Defaults)
        {
            return _CustomRibbon.Length > 0 ? _CustomRibbon : Defaults;
        }

        private static Color[] ParseList(string Text)
        {
            var List = new System.Collections.Generic.List<Color>();
            if (Text == null) return List.ToArray();

            foreach (string Item in Text.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                try { List.Add(Parse(Item)); }
                catch (FormatException) { }
            }
            return List.ToArray();
        }

        // Sample the color list as a gradient, K in 0..1
        private static Color Sample(Color[] Stops, double K)
        {
            if (Stops.Length == 1) return Stops[0];

            double Position = Clamp(K) * (Stops.Length - 1);
            int Index = Math.Min((int)Position, Stops.Length - 2);
            return Mix(Stops[Index], Stops[Index + 1], Position - Index);
        }

        private static Color ShiftHue(Color C, double Degrees)
        {
            double R = C.R / 255d, G = C.G / 255d, B = C.B / 255d;
            double Max = Math.Max(R, Math.Max(G, B)), Min = Math.Min(R, Math.Min(G, B));
            double Delta = Max - Min;
            if (Delta <= 0) return C;

            double Hue = Max == R ? (G - B) / Delta : Max == G ? (B - R) / Delta + 2 : (R - G) / Delta + 4;
            Hue = ((Hue * 60 + Degrees) % 360 + 360) % 360;

            Func<double, byte> Channel = N =>
            {
                double K = (N + Hue / 60) % 6;
                return (byte)((Max - Delta * Math.Max(0, Math.Min(1, Math.Min(K, 4 - K)))) * 255);
            };
            return Color.FromRgb(Channel(5), Channel(3), Channel(1));
        }

        private static double Smooth(double T)
        {
            double V = Clamp(T / 0.6);
            return V * V * (3 - 2 * V);
        }

        private static double Clamp(double V) => Math.Max(0, Math.Min(1, V));

        private static Color Parse(string Hex) => (Color)ColorConverter.ConvertFromString(Hex);

        private static Color With(Color C, byte A) => Color.FromArgb(A, C.R, C.G, C.B);

        private static Color Mix(Color A, Color B, double T)
        {
            return Color.FromArgb(255,
                (byte)(A.R + (B.R - A.R) * T),
                (byte)(A.G + (B.G - A.G) * T),
                (byte)(A.B + (B.B - A.B) * T));
        }

        #endregion
    }
}