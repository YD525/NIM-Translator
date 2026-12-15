using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace NIM.CompositeMainWindow
{
    /// <summary>
    /// Click-through glow border that follows a target window, with orbiting comet animation.
    /// Single render layer (same structure as the ghost-free version); the only optimization is
    /// that pens and brushes are built once, frozen and reused instead of being rebuilt every frame.
    /// Usage: var Wingman = WingmanBorder.Attach(this);
    /// </summary>
    public partial class WingmanBorder : Window
    {
        #region Properties

        // No built-in colors: nothing is visible until ThemeColor / GlowColor are set by the caller
        public static readonly DependencyProperty ThemeColorProperty = Register<SolidColorBrush>("ThemeColor", null);
        public static readonly DependencyProperty GlowColorProperty = Register<SolidColorBrush>("GlowColor", null);
        public static readonly DependencyProperty GlowRadiusProperty = Register("GlowRadius", 16.0);
        public static readonly DependencyProperty GlowOpacityProperty = Register("GlowOpacity", 0.75);
        public static readonly DependencyProperty LineThicknessProperty = Register("LineThickness", 2.0);
        public static readonly DependencyProperty CornerRadiusProperty = Register("CornerRadius", 9.0);
        public static readonly DependencyProperty BaseOpacityProperty = Register("BaseOpacity", 0.35);
        public static readonly DependencyProperty IsAnimatedProperty = Register("IsAnimated", true);
        public static readonly DependencyProperty AnimationFpsProperty = Register("AnimationFps", 30);
        public static readonly DependencyProperty LapSecondsProperty = Register("LapSeconds", 4.0);
        public static readonly DependencyProperty TailLengthProperty = Register("TailLength", 0.25);
        public static readonly DependencyProperty CometCountProperty = Register("CometCount", 2);
        public static readonly DependencyProperty OverlapProperty = Register("Overlap", 2.0);
        public static readonly DependencyProperty ShowLineProperty = Register("ShowLine", false);

        /// <summary>
        /// Draw the static solid border line. False (default) leaves only the glow/shadow
        /// and the comet, so no blue rim appears on the target window.
        /// </summary>
        public bool ShowLine { get { return (bool)GetValue(ShowLineProperty); } set { SetValue(ShowLineProperty, value); } }

        /// <summary>
        /// How far (in DIPs) the border reaches inward over the target's edge to hide hairline gaps.
        /// Only applied while ShowLine is true; with ShowLine false nothing is drawn on the target.
        /// </summary>
        public double Overlap { get { return (double)GetValue(OverlapProperty); } set { SetValue(OverlapProperty, value); } }

        /// <summary>Border line and comet color. Null (default) draws nothing in this color.</summary>
        public SolidColorBrush ThemeColor { get { return (SolidColorBrush)GetValue(ThemeColorProperty); } set { SetValue(ThemeColorProperty, value); } }

        /// <summary>Shadow / glow color. Null (default) draws no glow.</summary>
        public SolidColorBrush GlowColor { get { return (SolidColorBrush)GetValue(GlowColorProperty); } set { SetValue(GlowColorProperty, value); } }

        // The brushes are read once per property change; assign a new brush to change the color at runtime
        private Color ThemeColorValue { get { return ThemeColor != null ? ThemeColor.Color : Colors.Transparent; } }
        private Color GlowColorValue { get { return GlowColor != null ? GlowColor.Color : Colors.Transparent; } }

        public double GlowRadius { get { return (double)GetValue(GlowRadiusProperty); } set { SetValue(GlowRadiusProperty, value); } }
        public double GlowOpacity { get { return (double)GetValue(GlowOpacityProperty); } set { SetValue(GlowOpacityProperty, value); } }
        public double LineThickness { get { return (double)GetValue(LineThicknessProperty); } set { SetValue(LineThicknessProperty, value); } }

        /// <summary>Should match the target window's corner radius.</summary>
        public double CornerRadius { get { return (double)GetValue(CornerRadiusProperty); } set { SetValue(CornerRadiusProperty, value); } }

        /// <summary>Opacity of the static line under the comets.</summary>
        public double BaseOpacity { get { return (double)GetValue(BaseOpacityProperty); } set { SetValue(BaseOpacityProperty, value); } }

        public bool IsAnimated { get { return (bool)GetValue(IsAnimatedProperty); } set { SetValue(IsAnimatedProperty, value); } }

        /// <summary>Animation frame rate. Lower values cost less; 30 looks smooth enough for a slow lap.</summary>
        public int AnimationFps { get { return (int)GetValue(AnimationFpsProperty); } set { SetValue(AnimationFpsProperty, value); } }

        /// <summary>Seconds per full lap.</summary>
        public double LapSeconds { get { return (double)GetValue(LapSecondsProperty); } set { SetValue(LapSecondsProperty, value); } }

        /// <summary>Tail length as a fraction of the perimeter (0 - 1).</summary>
        public double TailLength { get { return (double)GetValue(TailLengthProperty); } set { SetValue(TailLengthProperty, value); } }

        public int CometCount { get { return (int)GetValue(CometCountProperty); } set { SetValue(CometCountProperty, value); } }

        private static DependencyProperty Register<T>(string Name, T Default)
        {
            return DependencyProperty.Register(Name, typeof(T), typeof(WingmanBorder),
                new PropertyMetadata(Default, OnVisualPropertyChanged));
        }

        private static void OnVisualPropertyChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs Args)
        {
            WingmanBorder Self = (WingmanBorder)Sender;
            if (Self._Layer == null) return;

            // Tells the layer its cached pens are out of date
            Self._Version++;
            Self._Layer.InvalidateVisual();
            Self.UpdateAnimation();

            // Outset changed, so the window rectangle must be recalculated
            if (Args.Property == GlowRadiusProperty || Args.Property == LineThicknessProperty)
                Self.SyncPosition();
        }

        #endregion

        private readonly CometLayer _Layer;
        private Window _Target;
        private bool _IsBound;
        private bool _IsClosed;
        private bool _IsRendering;
        private TimeSpan _LastFrame;
        private int _Version;

        /// <summary>Distance between the target edge and this window's edge.</summary>
        private double Outset { get { return Math.Max(0, GlowRadius) + Math.Max(0, LineThickness); } }

        public WingmanBorder()
        {
            InitializeComponent();
            _Layer = new CometLayer(this);
            Root.Children.Add(_Layer);
            IsVisibleChanged += (Sender, Args) => UpdateAnimation();
        }

        public static WingmanBorder Attach(Window Target)
        {
            WingmanBorder Border = new WingmanBorder();
            Border.Follow(Target);
            return Border;
        }

        public void Follow(Window Target)
        {
            if (Target == null) throw new ArgumentNullException("Target");
            if (_Target != null) throw new InvalidOperationException("Already following a window.");

            _Target = Target;
            _Target.LocationChanged += OnTargetChanged;
            _Target.SizeChanged += OnTargetChanged;
            _Target.StateChanged += OnTargetChanged;
            _Target.IsVisibleChanged += OnTargetVisibleChanged;
            _Target.Closed += OnTargetClosed;

            // Owner can only be set once the target window actually exists
            if (_Target.IsLoaded)
                Bind();
            else
                _Target.Loaded += OnTargetLoaded;
        }

        private void OnTargetLoaded(object Sender, RoutedEventArgs Args)
        {
            _Target.Loaded -= OnTargetLoaded;
            Bind();
        }

        private void Bind()
        {
            if (_IsClosed || _IsBound) return;
            _IsBound = true;

            Owner = _Target;
            Refresh();
        }

        private void OnTargetChanged(object Sender, EventArgs Args)
        {
            if (!_IsBound || _IsClosed) return;

            if (ShouldShow() == IsVisible)
                SyncPosition();
            else
                Refresh();
        }

        private void OnTargetVisibleChanged(object Sender, DependencyPropertyChangedEventArgs Args)
        {
            if (_IsBound && !_IsClosed) Refresh();
        }

        // Maximized windows have no room for an outer border, so hide it there too
        private bool ShouldShow()
        {
            return _Target.IsVisible && _Target.WindowState == WindowState.Normal;
        }

        private void Refresh()
        {
            if (_IsClosed || !_IsBound) return;

            if (!ShouldShow())
            {
                if (IsVisible) Hide();
                return;
            }

            SyncPosition();
            if (!IsVisible)
            {
                Show();
                SyncPosition();
            }
        }

        private void SyncPosition()
        {
            if (_IsClosed || !_IsBound || _Target.WindowState != WindowState.Normal) return;

            double Gap = Outset;
            Left = _Target.Left - Gap;
            Top = _Target.Top - Gap;
            Width = _Target.ActualWidth + Gap * 2;
            Height = _Target.ActualHeight + Gap * 2;
        }

        private void OnTargetClosed(object Sender, EventArgs Args)
        {
            if (!_IsClosed) Close();
        }

        protected override void OnClosed(EventArgs Args)
        {
            _IsClosed = true;
            UpdateAnimation();

            if (_Target != null)
            {
                _Target.LocationChanged -= OnTargetChanged;
                _Target.SizeChanged -= OnTargetChanged;
                _Target.StateChanged -= OnTargetChanged;
                _Target.IsVisibleChanged -= OnTargetVisibleChanged;
                _Target.Closed -= OnTargetClosed;
                _Target.Loaded -= OnTargetLoaded;
            }

            base.OnClosed(Args);
        }

        // The only WinAPI use, and only once: make the whole window mouse-transparent
        protected override void OnSourceInitialized(EventArgs Args)
        {
            base.OnSourceInitialized(Args);

            IntPtr Handle = new WindowInteropHelper(this).Handle;
            SetWindowLong(Handle, GWL_EXSTYLE, GetWindowLong(Handle, GWL_EXSTYLE) | WS_EX_TRANSPARENT);
        }

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;

        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr Handle, int Index);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr Handle, int Index, int Value);

        protected override void OnRenderSizeChanged(SizeChangedInfo SizeInfo)
        {
            base.OnRenderSizeChanged(SizeInfo);
            _Layer.InvalidateVisual();
        }

        #region Animation

        // Only subscribe to Rendering while something is actually moving
        private void UpdateAnimation()
        {
            bool Needed = IsAnimated && IsVisible && !_IsClosed;
            if (Needed == _IsRendering) return;

            _IsRendering = Needed;
            if (Needed)
            {
                _LastFrame = TimeSpan.Zero;
                CompositionTarget.Rendering += OnRendering;
            }
            else
            {
                CompositionTarget.Rendering -= OnRendering;
            }
            _Layer.InvalidateVisual();
        }

        private void OnRendering(object Sender, EventArgs Args)
        {
            TimeSpan Now = ((RenderingEventArgs)Args).RenderingTime;
            if (_LastFrame == TimeSpan.Zero) { _LastFrame = Now; return; }

            double Elapsed = (Now - _LastFrame).TotalSeconds;
            // 1ms tolerance, otherwise 60 fps drops frames on a 60 Hz screen
            if (Elapsed < 1.0 / Math.Max(1, AnimationFps) - 0.001) return;

            _LastFrame = Now;
            _Layer.Progress = (_Layer.Progress + Elapsed / Math.Max(0.1, LapSeconds)) % 1.0;
            _Layer.InvalidateVisual();
        }

        #endregion

        #region Renderer

        private sealed class CometLayer : FrameworkElement
        {
            private const int StaticGlowLayers = 8;
            private const int TailGlowLayers = 2;
            private const int Segments = 32;

            private readonly WingmanBorder _Owner;
            private Rect _Path;
            private double _Radius;

            // Built once per property change, frozen, reused every frame
            private int _PenVersion = -1;
            private readonly Pen[] _BaseGlowPens = new Pen[StaticGlowLayers];
            private Pen _BasePen;
            private readonly Pen[,] _TailGlowPens = new Pen[Segments, TailGlowLayers];
            private readonly Pen[] _TailCorePens = new Pen[Segments];
            private Brush _HeadBrush;
            private double _HeadRadius;

            public double Progress;

            public CometLayer(WingmanBorder Owner)
            {
                _Owner = Owner;
                IsHitTestVisible = false;
            }

            private static Pen MakePen(Brush Source, double Width)
            {
                Pen Result = new Pen(Source, Width);
                Result.Freeze();
                return Result;
            }

            private void BuildPens()
            {
                double Thickness = Math.Max(0, _Owner.LineThickness);

                // Without animation the line is drawn at full strength
                double Strength = _Owner.IsAnimated ? _Owner.BaseOpacity : 1.0;

                for (int Layer = 1; Layer <= StaticGlowLayers; Layer++)
                {
                    double Width = Thickness + _Owner.GlowRadius * 2 * Layer / StaticGlowLayers;
                    double Alpha = _Owner.GlowOpacity * Strength * 0.09;
                    _BaseGlowPens[Layer - 1] = MakePen(MakeBrush(_Owner.GlowColorValue, Alpha), Width);
                }
                _BasePen = MakePen(MakeBrush(_Owner.ThemeColorValue, Strength), Thickness);

                for (int Index = 0; Index < Segments; Index++)
                {
                    double Factor = (Index + 1.0) / Segments; // 0 = tail end, 1 = head
                    double Fade = Factor * Factor;
                    double Width = Thickness * (0.3 + 0.9 * Factor);

                    for (int Layer = 1; Layer <= TailGlowLayers; Layer++)
                    {
                        double GlowWidth = Width + _Owner.GlowRadius * 1.6 * Factor * Layer / TailGlowLayers;
                        _TailGlowPens[Index, Layer - 1] = MakePen(MakeBrush(_Owner.GlowColorValue, Fade * _Owner.GlowOpacity * 0.3), GlowWidth);
                    }

                    Color Core = Blend(_Owner.ThemeColorValue, Colors.White, Fade * Fade * 0.8);
                    _TailCorePens[Index] = MakePen(MakeBrush(Core, Fade), Width);
                }

                RadialGradientBrush Head = new RadialGradientBrush();
                Head.GradientStops.Add(new GradientStop(Colors.White, 0));
                Head.GradientStops.Add(new GradientStop(WithAlpha(_Owner.ThemeColorValue, _Owner.GlowOpacity), 0.25));
                Head.GradientStops.Add(new GradientStop(WithAlpha(_Owner.GlowColorValue, 0), 1));
                Head.Freeze();
                _HeadBrush = Head;
                _HeadRadius = Thickness + _Owner.GlowRadius * 0.6;
            }

            protected override void OnRender(DrawingContext Context)
            {
                double Outset = _Owner.Outset;
                double Thickness = Math.Max(0, _Owner.LineThickness);
                double InnerWidth = ActualWidth - Outset * 2;
                double InnerHeight = ActualHeight - Outset * 2;
                if (InnerWidth <= 0 || InnerHeight <= 0) return;

                if (_PenVersion != _Owner._Version)
                {
                    BuildPens();
                    _PenVersion = _Owner._Version;
                }

                // Overlap pulls everything slightly inward so no seam shows against the target
                double Overlap = _Owner.ShowLine ? Math.Max(0, Math.Min(_Owner.Overlap, Math.Min(InnerWidth, InnerHeight) / 2)) : 0;
                Rect Inner = new Rect(Outset + Overlap, Outset + Overlap, InnerWidth - Overlap * 2, InnerHeight - Overlap * 2);
                double InnerRadius = Math.Max(0, _Owner.CornerRadius - Overlap);

                _Path = Rect.Inflate(Inner, Thickness / 2, Thickness / 2);
                _Radius = Math.Min(InnerRadius + Thickness / 2, Math.Min(_Path.Width, _Path.Height) / 2);

                // The cut-out is fully transparent, so mouse input there falls through to the target
                Context.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude,
                    new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight)),
                    new RectangleGeometry(Inner, InnerRadius, InnerRadius)));

                DrawBase(Context);

                if (_Owner.IsAnimated)
                {
                    int Count = Math.Max(1, _Owner.CometCount);
                    for (int Index = 0; Index < Count; Index++)
                        DrawComet(Context, (Progress + (double)Index / Count) % 1.0);
                }

                Context.Pop();
            }

            private void DrawBase(DrawingContext Context)
            {
                for (int Layer = StaticGlowLayers; Layer >= 1; Layer--)
                    Context.DrawRoundedRectangle(null, _BaseGlowPens[Layer - 1], _Path, _Radius, _Radius);

                if (_Owner.ShowLine)
                    Context.DrawRoundedRectangle(null, _BasePen, _Path, _Radius, _Radius);
            }

            private void DrawComet(DrawingContext Context, double Head)
            {
                double Perimeter = 2 * (_Path.Width + _Path.Height) - (8 - 2 * Math.PI) * _Radius;
                double Length = Perimeter * Math.Max(0.01, Math.Min(1.0, _Owner.TailLength));
                double HeadDistance = Head * Perimeter;

                Point Previous = PointAt(HeadDistance - Length, Perimeter);
                for (int Index = 0; Index < Segments; Index++)
                {
                    double Factor = (Index + 1.0) / Segments; // 0 = tail end, 1 = head
                    Point Current = PointAt(HeadDistance - Length * (1 - Factor), Perimeter);

                    for (int Layer = TailGlowLayers; Layer >= 1; Layer--)
                        Context.DrawLine(_TailGlowPens[Index, Layer - 1], Previous, Current);

                    Context.DrawLine(_TailCorePens[Index], Previous, Current);
                    Previous = Current;
                }

                // Comet head
                Context.DrawEllipse(_HeadBrush, null, Previous, _HeadRadius, _HeadRadius);
            }

            /// <summary>Point on the rounded rectangle, measured clockwise from the top-left.</summary>
            private Point PointAt(double Distance, double Perimeter)
            {
                Distance %= Perimeter;
                if (Distance < 0) Distance += Perimeter;

                double R = _Radius;
                double Horizontal = _Path.Width - R * 2;
                double Vertical = _Path.Height - R * 2;
                double Arc = Math.PI * R / 2;

                if (Distance <= Horizontal) return new Point(_Path.Left + R + Distance, _Path.Top);
                Distance -= Horizontal;
                if (Distance <= Arc) return OnArc(_Path.Right - R, _Path.Top + R, -Math.PI / 2 + (R > 0 ? Distance / R : 0));
                Distance -= Arc;
                if (Distance <= Vertical) return new Point(_Path.Right, _Path.Top + R + Distance);
                Distance -= Vertical;
                if (Distance <= Arc) return OnArc(_Path.Right - R, _Path.Bottom - R, R > 0 ? Distance / R : 0);
                Distance -= Arc;
                if (Distance <= Horizontal) return new Point(_Path.Right - R - Distance, _Path.Bottom);
                Distance -= Horizontal;
                if (Distance <= Arc) return OnArc(_Path.Left + R, _Path.Bottom - R, Math.PI / 2 + (R > 0 ? Distance / R : 0));
                Distance -= Arc;
                if (Distance <= Vertical) return new Point(_Path.Left, _Path.Bottom - R - Distance);
                Distance -= Vertical;
                return OnArc(_Path.Left + R, _Path.Top + R, Math.PI + (R > 0 ? Distance / R : 0));
            }

            private Point OnArc(double CenterX, double CenterY, double Angle)
            {
                return new Point(CenterX + _Radius * Math.Cos(Angle), CenterY + _Radius * Math.Sin(Angle));
            }

            private static Color WithAlpha(Color Source, double Alpha)
            {
                Source.A = (byte)(Math.Max(0, Math.Min(1, Alpha)) * 255);
                return Source;
            }

            private static SolidColorBrush MakeBrush(Color Source, double Alpha)
            {
                SolidColorBrush Result = new SolidColorBrush(WithAlpha(Source, Alpha));
                Result.Freeze();
                return Result;
            }

            private static Color Blend(Color From, Color To, double Amount)
            {
                return Color.FromRgb(
                    (byte)(From.R + (To.R - From.R) * Amount),
                    (byte)(From.G + (To.G - From.G) * Amount),
                    (byte)(From.B + (To.B - From.B) * Amount));
            }
        }

        #endregion
    }
}