using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace NIM.CompositeMainWindow
{
    public enum MascotAlign
    {
        Left,
        Center,
        Right
    }

    public partial class WingmanMascot : Window
    {
        public static readonly DependencyProperty AlignProperty =
            DependencyProperty.Register("Align", typeof(MascotAlign), typeof(WingmanMascot),
                new PropertyMetadata(MascotAlign.Center, OnLayoutPropertyChanged));

        public MascotAlign Align
        {
            get { return (MascotAlign)GetValue(AlignProperty); }
            set { SetValue(AlignProperty, value); }
        }

        private static void OnLayoutPropertyChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            ((WingmanMascot)Sender).FollowHost();
        }

        private readonly Dictionary<string, string> _Expressions =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private Window _Host;
        private bool _IsClosed;

        public WingmanMascot()
        {
            InitializeComponent();
            Loaded += (s, e) => ApplySize();
        }

        public static WingmanMascot Attach(Window Host)
        {
            WingmanMascot Mascot = new WingmanMascot();
            Mascot.Follow(Host);
            return Mascot;
        }

        public void Follow(Window Host)
        {
            if (Host == null) throw new ArgumentNullException("Host");
            if (_Host != null) throw new InvalidOperationException("Already following a window.");

            _Host = Host;
            _Host.LocationChanged += OnHostChanged;
            _Host.SizeChanged += OnHostChanged;
            _Host.StateChanged += OnHostChanged;
            _Host.IsVisibleChanged += OnHostVisibleChanged;
            _Host.Closed += OnHostClosed;

            if (_Host.IsLoaded)
                Bind();
            else
                _Host.Loaded += OnHostLoaded;
        }

        private void OnHostLoaded(object Sender, RoutedEventArgs E)
        {
            _Host.Loaded -= OnHostLoaded;
            Bind();
        }

        private void Bind()
        {
            if (_IsClosed) return;

            Owner = _Host;
            if (!IsVisible) Show();
            ApplySize();
        }

        private void OnHostChanged(object Sender, EventArgs E)
        {
            if (_IsClosed) return;

            if (_Host.IsVisible && _Host.WindowState == WindowState.Normal)
            {
                if (!IsVisible) Show();
                ApplySize();
            }
            else if (IsVisible)
            {
                Hide();
            }
        }

        private void OnHostVisibleChanged(object Sender, DependencyPropertyChangedEventArgs E)
        {
            if (_IsClosed) return;
            OnHostChanged(Sender, EventArgs.Empty);
        }

        private void OnHostClosed(object Sender, EventArgs E)
        {
            if (!_IsClosed) Close();
        }

        public void Register(string Name, string FilePath)
        {
            if (string.IsNullOrEmpty(Name)) throw new ArgumentException("Name is required.", "Name");
            if (string.IsNullOrEmpty(FilePath)) throw new ArgumentNullException("FilePath");

            _Expressions[Name] = FilePath;
        }

        public void SetExpression(string Name)
        {
            string Path;
            if (Name == null || !_Expressions.TryGetValue(Name, out Path))
                throw new ArgumentException("Unregistered expression: " + Name, "Name");

            Uri Uri = new Uri(Path, UriKind.RelativeOrAbsolute);
            BitmapImage Bitmap = null;

            if (File.Exists(Path))
            {
                Bitmap = new BitmapImage(new Uri(Path, UriKind.Absolute));
            }
            else
            {
                try
                {
                    var StreamInfo = Application.GetResourceStream(Uri);

                    if (StreamInfo != null)
                    {
                        Bitmap = new BitmapImage();
                        Bitmap.BeginInit();
                        Bitmap.StreamSource = StreamInfo.Stream;
                        Bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        Bitmap.EndInit();
                        Bitmap.Freeze();

                        StreamInfo.Stream.Dispose();
                    }
                }
                catch { }
            }

            MascotImage.Source = Bitmap;
            ApplySize();
        }

        private void ApplySize()
        {
            if (_Host == null || _IsClosed || MascotImage.Source == null) return;

            double Width = _Host.ActualWidth / 4.0;

            MascotImage.Width = Width;
            SizeToContent = SizeToContent.WidthAndHeight;

            UpdateLayout();
            FollowHost();
        }

        private void FollowHost()
        {
            if (_Host == null || _IsClosed) return;

            double Margin = _Host.ActualWidth / 8.0;

            if (Align == MascotAlign.Left)
                Left = _Host.Left + Margin;
            else if (Align == MascotAlign.Right)
                Left = _Host.Left + _Host.ActualWidth - ActualWidth - Margin;
            else
                Left = _Host.Left + (_Host.ActualWidth - ActualWidth) / 2.0;

            Top = _Host.Top - ActualHeight;
        }

        private void Mascot_MouseLeftButtonDown(object Sender, MouseButtonEventArgs E)
        {
            if (E.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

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

        protected override void OnClosed(EventArgs E)
        {
            _IsClosed = true;

            if (_Host != null)
            {
                _Host.LocationChanged -= OnHostChanged;
                _Host.SizeChanged -= OnHostChanged;
                _Host.StateChanged -= OnHostChanged;
                _Host.IsVisibleChanged -= OnHostVisibleChanged;
                _Host.Closed -= OnHostClosed;
                _Host.Loaded -= OnHostLoaded;
            }

            base.OnClosed(E);
        }
    }
}