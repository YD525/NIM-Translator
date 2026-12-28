using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace NIM.UI.Controls.Translation
{
    public partial class PrimaryProcessBar : UserControl
    {
        private bool _IsRunning;
        private AnimationClock _Clock;
        private Window _Window;

        public event MouseButtonEventHandler StateClick;

        public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
            nameof(Progress), typeof(double), typeof(PrimaryProcessBar),
            new PropertyMetadata(0.0, (d, e) => ((PrimaryProcessBar)d).UpdateProgress()));   // Default: 0 (range 0-1)

        public static readonly DependencyProperty SweepSecondsProperty = DependencyProperty.Register(
            nameof(SweepSeconds), typeof(double), typeof(PrimaryProcessBar),
            new PropertyMetadata(1.5, (d, e) => ((PrimaryProcessBar)d).RestartAnimation()));   // Default: 1.5 seconds

        public static readonly DependencyProperty RestSecondsProperty = DependencyProperty.Register(
            nameof(RestSeconds), typeof(double), typeof(PrimaryProcessBar),
            new PropertyMetadata(0.5, (d, e) => ((PrimaryProcessBar)d).RestartAnimation()));   // Default: 0.5 seconds

        public static readonly DependencyProperty FpsProperty = DependencyProperty.Register(
            nameof(Fps), typeof(int), typeof(PrimaryProcessBar),
            new PropertyMetadata(30, (d, e) => ((PrimaryProcessBar)d).RestartAnimation()));   // Default: 30

        private static readonly DependencyProperty ScanPhaseProperty = DependencyProperty.Register(
            "ScanPhase", typeof(double), typeof(PrimaryProcessBar),
            new PropertyMetadata(0.0, (d, e) => ((PrimaryProcessBar)d).MoveScan()));

        public static readonly DependencyProperty MainColorProperty = DependencyProperty.Register(
            nameof(MainColor), typeof(Color), typeof(PrimaryProcessBar),
            new PropertyMetadata(Color.FromRgb(0x4F, 0xC3, 0xF7), (d, e) => ((PrimaryProcessBar)d).UpdateColors()));   // Default: #4FC3F7

        public static readonly DependencyProperty TrackColorProperty = DependencyProperty.Register(
            nameof(TrackColor), typeof(Color), typeof(PrimaryProcessBar),
            new PropertyMetadata(Color.FromRgb(0x52, 0x52, 0x52), (d, e) => ((PrimaryProcessBar)d).UpdateColors()));   // Default: #525252

        public static readonly DependencyProperty FontColorProperty = DependencyProperty.Register(
            nameof(FontColor), typeof(Color), typeof(PrimaryProcessBar),
            new PropertyMetadata(Colors.White, (d, e) => ((PrimaryProcessBar)d).UpdateFontColor()));   // Default: White

        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            nameof(Title), typeof(string), typeof(PrimaryProcessBar),
            new PropertyMetadata("STRINGS(0/0)", (d, e) => ((PrimaryProcessBar)d).TransProcess.Content = e.NewValue));   // Default: STRINGS(0/0)

        public string Title
        {
            get => (string)GetValue(TitleProperty) ?? string.Empty;
            set => SetValue(TitleProperty, value);
        }

        public double Progress
        {
            get => (double)GetValue(ProgressProperty);
            set => SetValue(ProgressProperty, value);
        }

        public double SweepSeconds
        {
            get => (double)GetValue(SweepSecondsProperty);
            set => SetValue(SweepSecondsProperty, value);
        }

        public double RestSeconds
        {
            get => (double)GetValue(RestSecondsProperty);
            set => SetValue(RestSecondsProperty, value);
        }

        public int Fps
        {
            get => (int)GetValue(FpsProperty);
            set => SetValue(FpsProperty, value);
        }

        public Color MainColor
        {
            get => (Color)GetValue(MainColorProperty);
            set => SetValue(MainColorProperty, value);
        }

        public Color TrackColor
        {
            get => (Color)GetValue(TrackColorProperty);
            set => SetValue(TrackColorProperty, value);
        }

        public Color FontColor
        {
            get => (Color)GetValue(FontColorProperty);
            set => SetValue(FontColorProperty, value);
        }

        public PrimaryProcessBar()
        {
            InitializeComponent();
            UpdateColors();
            UpdateFontColor();

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            IsVisibleChanged += (s, e) => UpdateAnimation();
        }

        public void SetProgress(double value) => Progress = value;

        public void SetProgress(int current, int total) => Progress = total > 0 ? (double)current / total : 0;

        public void SetColor(Color main, Color track, Color font)
        {
            TrackColor = track;
            MainColor = main;
            FontColor = font;
        }

        public void Start()
        {
            if (_IsRunning) return;

            _IsRunning = true;
            SetValue(ScanPhaseProperty, 0.0);
            MoveScan();
            BarEffect.Visibility = Visibility.Visible;
            UpdateAnimation();
        }

        public void Stop()
        {
            _IsRunning = false;
            BarEffect.Visibility = Visibility.Collapsed;
            UpdateAnimation();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_Window != null) _Window.StateChanged -= OnWindowStateChanged;

            _Window = Window.GetWindow(this);
            if (_Window != null) _Window.StateChanged += OnWindowStateChanged;

            UpdateAnimation();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (_Window != null) _Window.StateChanged -= OnWindowStateChanged;
            _Window = null;

            UpdateAnimation();
        }

        private void OnWindowStateChanged(object sender, EventArgs e) => UpdateAnimation();

        private void UpdateAnimation()
        {
            bool Need = _IsRunning && IsLoaded && IsVisible && Progress > 0 &&
                        (_Window == null || _Window.WindowState != WindowState.Minimized);

            if (!Need)
            {
                RemoveClock();
                return;
            }

            if (_Clock != null) return;

            double Seconds = Math.Max(0.1, SweepSeconds);
            double Rest = Math.Max(0, RestSeconds);
            var Animation = new DoubleAnimation(0, 1 + Rest / Seconds, TimeSpan.FromSeconds(Seconds + Rest))
            {
                RepeatBehavior = RepeatBehavior.Forever,
                BeginTime = TimeSpan.FromSeconds(-(double)GetValue(ScanPhaseProperty) * Seconds)
            };
            Timeline.SetDesiredFrameRate(Animation, Math.Max(1, Fps));

            _Clock = (AnimationClock)Animation.CreateClock(true);
            ApplyAnimationClock(ScanPhaseProperty, _Clock);
        }

        private void RemoveClock()
        {
            if (_Clock == null) return;

            double Phase = (double)GetValue(ScanPhaseProperty);
            _Clock.Controller.Remove();
            _Clock = null;
            ApplyAnimationClock(ScanPhaseProperty, null);
            SetValue(ScanPhaseProperty, Phase);
        }

        private void RestartAnimation()
        {
            if (_Clock == null) return;

            RemoveClock();
            UpdateAnimation();
        }

        private void MoveScan()
        {
            double Width = BarEffect.Width;
            double Phase = Math.Min(1, (double)GetValue(ScanPhaseProperty));

            ScanTransform.X = Math.Round(-Width + (ProcessBar.Width + Width) * Phase);
        }

        private void UpdateProgress()
        {
            double Rate = Progress;
            if (double.IsNaN(Rate) || double.IsInfinity(Rate)) Rate = 0;
            Rate = Math.Max(0, Math.Min(1, Rate));

            ProcessBar.Width = TrackHost.ActualWidth * Rate;
            ProcessBar.Visibility = Rate > 0 ? Visibility.Visible : Visibility.Collapsed;

            UpdateAnimation();
        }

        private void UpdateColors()
        {
            Color Main = MainColor;
            Color Back = TrackColor;

            Color Fill = Mix(Back, Main, 0.65);
            Color Line = Mix(Main, Colors.White, 0.55);

            Track.Background = Frozen(Back);
            var FillBrush = new LinearGradientBrush(Mix(Fill, Colors.White, 0.12), Fill, 90);
            FillBrush.Freeze();
            ProcessBar.Background = FillBrush;
            ProcessBar.BorderBrush = Frozen(WithAlpha(Line, 0xB0));

            var Gradient = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0)
            };
            Gradient.GradientStops.Add(new GradientStop(WithAlpha(Line, 0x00), 0));
            Gradient.GradientStops.Add(new GradientStop(WithAlpha(Line, 0x30), 0.25));
            Gradient.GradientStops.Add(new GradientStop(WithAlpha(Line, 0xA0), 0.5));
            Gradient.GradientStops.Add(new GradientStop(WithAlpha(Line, 0x30), 0.75));
            Gradient.GradientStops.Add(new GradientStop(WithAlpha(Line, 0x00), 1));
            Gradient.Freeze();

            BarEffect.Fill = Gradient;
        }

        private static Color WithAlpha(Color c, byte alpha) => Color.FromArgb(alpha, c.R, c.G, c.B);

        private void UpdateFontColor()
        {
            var Brush = Frozen(FontColor);

            TransProcess.Foreground = Brush;
            PlayIcon.Stroke = Brush;
            PlayIcon.Fill = Brush;
            PauseIcon.Stroke = Brush;
            CancelIcon.Stroke = Brush;
        }

        private static Color Mix(Color a, Color b, double t)
        {
            return Color.FromRgb(
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t));
        }

        private static SolidColorBrush Frozen(Color color)
        {
            var Brush = new SolidColorBrush(color);
            Brush.Freeze();
            return Brush;
        }

        private void TrackHost_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateProgress();

        private void State_PreviewMouseDown(object sender, MouseButtonEventArgs e) => StateClick?.Invoke(sender, e);
    }
}