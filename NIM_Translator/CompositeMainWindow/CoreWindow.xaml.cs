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

        public bool IsLeftMouseDown = false;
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

        #endregion

        #region Win Events
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            InitNav();
            SetBackground(@"\Pic\Dreamy Stained-Glass Rose Cathedral.jpg");
        }

        #endregion

        #region LeftNav
        private void NavBar_PageLoaded(object sender, NavPageEventArgs e)
        {
            switch (e.Key)
            {
                case "TransHub":
                    break;

                case "Settings":
                    if (e.IsFirstLoad)
                    {
                        // Load settings here
                    }
                    break;

                case "InFo":
                    if (e.IsFirstLoad)
                    {
                        // Init the About page here
                    }
                    break;

                case "DashBoard":
                    // Refresh charts here
                    break;
            }
        }
        private void NavBar_ExpandChanged(object sender, NavWidthEventArgs e)
        {
        }
        private void NavBar_NavWidthChanged(object sender, NavWidthEventArgs e)
        {
            NavColumn.Width = new GridLength(e.Width);
            WinHead.Margin = new Thickness(e.Width, 0, 0, 0);
        }
        private void InitNav()
        {
            NavBar.PageLoaded += NavBar_PageLoaded;
            NavBar.ExpandChanged += NavBar_ExpandChanged;
            NavBar.NavWidthChanged += NavBar_NavWidthChanged;
        }

        #endregion

        #region UI API

        public void SetDarkness(double Darkness)
        {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                DimOverlay.Opacity = Darkness;
            }));
        }
        public void ChangeThemeColor(SolidColorBrush Color)
        {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                NavBar.NavBackground = Color;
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
