using NIM.Controls;
using System;
using System.Windows;
using System.Windows.Input;

namespace NIM
{
    /// <summary>
    /// Interaction logic for TestWin.xaml
    /// </summary>
    public partial class TestWin : Window
    {
        private bool _useAltIcon;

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

        public TestWin()
        {
            InitializeComponent();
            InitNav();
        }

        private void InitNav()
        {
            NavBar.PageLoaded += NavBar_PageLoaded;
            NavBar.ExpandChanged += NavBar_ExpandChanged;
            NavBar.NavWidthChanged += NavBar_NavWidthChanged;

            NavBar.AddNav("TransHub", "TransHub", "M12.87,15.07L10.33,12.56L10.36,12.53C12.1,10.59 13.34,8.36 14.07,6H17V4H10V2H8V4H1V6H12.17C11.5,7.92 10.44,9.75 9,11.35C8.07,10.32 7.3,9.19 6.69,8H4.69C5.42,9.63 6.42,11.17 7.67,12.56L2.58,17.58L4,19L9,14L12.11,17.11L12.87,15.07M18.5,10H16.5L12,22H14L15.12,19H19.87L21,22H23L18.5,10M15.88,17L17.5,12.67L19.12,17H15.88Z", MainPage);

            NavBar.AddNav("Settings", "Settings", "M12,15.5A3.5,3.5 0 0,1 8.5,12A3.5,3.5 0 0,1 12,8.5A3.5,3.5 0 0,1 15.5,12A3.5,3.5 0 0,1 12,15.5M19.43,12.97C19.47,12.65 19.5,12.33 19.5,12C19.5,11.67 19.47,11.34 19.43,11L21.54,9.37C21.73,9.22 21.78,8.95 21.66,8.73L19.66,5.27C19.54,5.05 19.27,4.96 19.05,5.05L16.56,6.05C16.04,5.66 15.5,5.32 14.87,5.07L14.5,2.42C14.46,2.18 14.25,2 14,2H10C9.75,2 9.54,2.18 9.5,2.42L9.13,5.07C8.5,5.32 7.96,5.66 7.44,6.05L4.95,5.05C4.73,4.96 4.46,5.05 4.34,5.27L2.34,8.73C2.21,8.95 2.27,9.22 2.46,9.37L4.57,11C4.53,11.34 4.5,11.67 4.5,12C4.5,12.33 4.53,12.65 4.57,12.97L2.46,14.63C2.27,14.78 2.21,15.05 2.34,15.27L4.34,18.73C4.46,18.95 4.73,19.03 4.95,18.95L7.44,17.94C7.96,18.34 8.5,18.68 9.13,18.93L9.5,21.58C9.54,21.82 9.75,22 10,22H14C14.25,22 14.46,21.82 14.5,21.58L14.87,18.93C15.5,18.67 16.04,18.34 16.56,17.94L19.05,18.95C19.27,19.03 19.54,18.95 19.66,18.73L21.66,15.27C21.78,15.05 21.73,14.78 21.54,14.63L19.43,12.97Z", SettingPage, 16);

            NavBar.AddNav("InFo", "About", "M11,9H13V7H11M12,20C7.59,20 4,16.41 4,12C4,7.59 7.59,4 12,4C16.41,4 20,7.59 20,12C20,16.41 16.41,20 12,20M12,2A10,10 0 0,0 2,12A10,10 0 0,0 12,22A10,10 0 0,0 22,12A10,10 0 0,0 12,2M11,17H13V11H11V17Z", InFoPage);

            NavBar.AddNav("DashBoard", "DashBoard", "M13,3V9H21V3M13,21H21V11H13M3,21H11V15H3M3,13H11V3H3V13Z", ChartPage);

            NavBar.Navigate("TransHub");
        }

        // Raised after the page transition has finished.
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

        // Raised once when the expand button is clicked. e.Width is the target width.
        private void NavBar_ExpandChanged(object sender, NavWidthEventArgs e)
        {
        }

        // Raised on every animation frame: keep the outer container in step with the nav.
        private void NavBar_NavWidthChanged(object sender, NavWidthEventArgs e)
        {
            NavColumn.Width = new GridLength(e.Width);
            WinHead.Margin = new Thickness(e.Width, 0, 0, 0);
        }
    }
}