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
        }

    
    }
}