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