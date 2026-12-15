using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NIM.Controls;

namespace NIM.CompositeMainWindow
{
    /// <summary>
    /// Interaction logic for CoreWindow.xaml
    /// </summary>
    public partial class CoreWindow : Window
    {
        public CoreWindow()
        {
            InitializeComponent();
        }

        #region WinControl
        private WingmanMascot _Wingman_Mascot;
        private WingmanBorder _Wingman_Border;

        private bool IsLeftMouseDown = false;
        private void WinHead_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                IsLeftMouseDown = true;
            }

            if (IsLeftMouseDown)
            {
                try
                {
                    this.Dispatcher.Invoke(new Action(() =>
                    {
                        this.DragMove();
                    }));

                    IsLeftMouseDown = false;
                }
                catch { }
            }
        }

        private void WindowButtons_Click(object sender, string Key)
        {
            if (Key == "Minimize")
            {
                WindowState = WindowState.Minimized;
            }
            else
            if (Key == "Maximize")
            {
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            }
            else
            if (Key == "Close")
            {
                NIMApp.CloseAll();
            }
        }
      
        #endregion

        #region Win Events


        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            InitNav();

            var GetColor = new SolidColorBrush(Colors.White);
            var GetIcoColor = new SolidColorBrush(Colors.Black);
            var GetPanelColor = new SolidColorBrush(Color.FromRgb(237, 237, 237)); //#FFEDEDED

            InitUI();
            SetWinControlColor(new SolidColorBrush(Color.FromRgb(128, 128, 128)),new SolidColorBrush(Color.FromArgb(34, 128, 128, 128)),null,new SolidColorBrush(Color.FromRgb(40, 40, 40)));
            SetWinBorderColor(GetColor);
            SetNavColor(GetColor, GetIcoColor);
            SetBackground(GetPanelColor);
        }


        #endregion

        #region LeftNav
        private void InitNav()
        {
            NavBar.PageLoaded += NavBar_PageLoaded;
            NavBar.ExpandChanged += NavBar_ExpandChanged;
            NavBar.NavWidthChanged += NavBar_NavWidthChanged;

            WindowButtons.Click += WindowButtons_Click;
        }

        private void NavBar_PageLoaded(object sender, NavPageEventArgs e)
        {
            switch (e.Key)
            {
                case "TransHub":
                    {

                    }
                    break;

                case "Settings":
                    {

                    }
                    break;

                case "InFo":
                    {

                    }
                    break;

                case "DashBoard":
                    {

                    }
                    break;
            }
        }
        private void NavBar_ExpandChanged(object sender, NavWidthEventArgs e)
        {
        }
        private void NavBar_NavWidthChanged(object sender, NavWidthEventArgs e)
        {
            NavColumn.Width = new GridLength(e.Width);
        }
        #endregion

        #region UI API

        public void InitUI()
        {
            _Wingman_Border = WingmanBorder.Attach(this);

            _Wingman_Border.CornerRadius = 9;
            _Wingman_Border.LineThickness = 2;

            _Wingman_Border.GlowRadius = 13;
            _Wingman_Border.GlowOpacity = 0.75;
            _Wingman_Border.BaseOpacity = 0.35;

            _Wingman_Border.IsAnimated = true;
            _Wingman_Border.AnimationFps = 60;
            _Wingman_Border.LapSeconds = 4;
            _Wingman_Border.TailLength = 0.25;
            _Wingman_Border.CometCount = 2;

            _Wingman_Mascot = WingmanMascot.Attach(this);
            _Wingman_Mascot.Align = MascotAlign.Left;

            // Put the mascot PNG images here, e.g. x:\xxx\Test.png
            _Wingman_Mascot.Register("Normal", "C:\\Users\\52508\\Desktop\\Another\\Test.png");

            //_Wingman_Mascot.Register("Smile", "Images/smile.png");
            //_Wingman_Mascot.Register("Angry", "Images/angry.png");
            //_Wingman_Mascot.Register("Think", "Images/think.png");

            _Wingman_Mascot.SetExpression("Normal");
        }

        public void SetWinControlColor(SolidColorBrush SetIconColor, SolidColorBrush SetHoverColor = null, SolidColorBrush SetBackgroundColor = null, SolidColorBrush SetHoverIconColor = null)
        {
            if (SetIconColor == null) return;

            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                var c = SetIconColor.Color;

                this.WindowButtons.IconBrush = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B));

                if (SetHoverIconColor != null)
                {
                    var h = SetHoverIconColor.Color;
                    this.WindowButtons.HoverIconBrush = new SolidColorBrush(Color.FromRgb(h.R, h.G, h.B));
                }
                else
                    this.WindowButtons.HoverIconBrush = null;

                this.WindowButtons.ButtonBackground = SetBackgroundColor ?? Brushes.Transparent;

                if (SetHoverColor == null)
                    SetHoverColor = new SolidColorBrush(Color.FromArgb(34, c.R, c.G, c.B));

                this.WindowButtons.SelectionBrush = SetHoverColor;
            }));
        }

        public void SetWinOpacity(double Opacity)
        {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                this.MainBackground.Opacity = Opacity;
            }));
        }

        public void SetWinBorderColor(SolidColorBrush Color)
        {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                _Wingman_Border.ThemeColor = Color;
                _Wingman_Border.GlowColor = _Wingman_Border.ThemeColor;
            }));
        }
        public void SetWinDarkness(double Darkness)
        {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                DimOverlay.Opacity = Darkness;
            }));
        }
        public void SetNavColor(SolidColorBrush SetColor, SolidColorBrush IcoColor)
        {
            if (IcoColor == null)
            {
                SetNavColor(SetColor, null, null, null);
                return;
            }

            Color MainColor = IcoColor.Color;

            var TextColor = new SolidColorBrush(Color.FromRgb(
                (byte)(MainColor.R + (255 - MainColor.R) * 0.30),
                (byte)(MainColor.G + (255 - MainColor.G) * 0.30),
                (byte)(MainColor.B + (255 - MainColor.B) * 0.30)));

            var ToggleColor = new SolidColorBrush(Color.FromRgb(
                (byte)(MainColor.R + (255 - MainColor.R) * 0.50),
                (byte)(MainColor.G + (255 - MainColor.G) * 0.50),
                (byte)(MainColor.B + (255 - MainColor.B) * 0.50)));

            SetNavColor(SetColor, IcoColor, TextColor, ToggleColor);
        }
        public void SetNavColor(SolidColorBrush Color, SolidColorBrush IcoColor,SolidColorBrush TextColor, SolidColorBrush ToggleColor)
        {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                NavBar.NavBackground = Color;

                if (IcoColor != null)
                {
                    NavBar.IconBrush = IcoColor;
                }
                if (TextColor != null)
                {
                    NavBar.IconTextBrush = TextColor;
                }
                if (ToggleColor != null)
                {
                    NavBar.ToggleBrush = ToggleColor;
                }
            }));
        }
        public void SetBackground(SolidColorBrush Color)
        {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                MainBackground.Background = Color;
            }));
        }
        public void SetBackground(Uri ImagePath, Stretch Stretch = Stretch.UniformToFill)
        {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                MainBackground.Background = new ImageBrush
                {
                    ImageSource = new BitmapImage(ImagePath),
                    Stretch = Stretch
                };
            }));
        }
        public void SetBackground(string Any, Stretch Stretch = Stretch.UniformToFill)
        {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                var Uri = new Uri(Any, UriKind.RelativeOrAbsolute);
                var StreamInfo = Application.GetResourceStream(Uri);
                if (StreamInfo != null)
                {
                    var Bitmap = new BitmapImage();
                    Bitmap.BeginInit();
                    Bitmap.StreamSource = StreamInfo.Stream;
                    Bitmap.EndInit();
                    MainBackground.Background = new ImageBrush
                    {
                        ImageSource = Bitmap,
                        Stretch = Stretch
                    };
                }
                else
                if (File.Exists(Any))
                {
                    SetBackground(new Uri(Any, UriKind.RelativeOrAbsolute));
                }
            }));
        }

        #endregion
    }
}
