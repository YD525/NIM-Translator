using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace NIM.UI.Controls.Translation
{
    public partial class ProcessBarDemo : Window
    {
        public ProcessBarDemo()
        {
            InitializeComponent();
            ProgressSlider.Value = 40;
            SpeedSlider.Value = 1.5;
        }

        private void SpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            Bar.SweepSeconds = e.NewValue;
            SpeedText.Text = $"扫一次用时: {e.NewValue:F1} 秒";
        }

        private void Start_Click(object sender, RoutedEventArgs e) => Bar.Start();

        private void Stop_Click(object sender, RoutedEventArgs e) => Bar.Stop();

        private void ProgressSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            int Current = (int)e.NewValue;
            Bar.SetProgress(Current, 100);
            Bar.TransProcess.Content = $"STRINGS({Current}/100)";
        }

        private void Gray_Click(object sender, RoutedEventArgs e) => Bar.SetColor(Color.FromRgb(0x55, 0x51, 0x51), Colors.White);

        private void Blue_Click(object sender, RoutedEventArgs e) => Bar.SetColor(Color.FromRgb(0x00, 0x90, 0xFF), Colors.White);

        private void Green_Click(object sender, RoutedEventArgs e) => Bar.SetColor(Color.FromRgb(0x22, 0xC5, 0x5E), Colors.White);

        private void Yellow_Click(object sender, RoutedEventArgs e) => Bar.SetColor(Color.FromRgb(0xFA, 0xE3, 0x06), Colors.Black, Color.FromRgb(0xFF, 0xF4, 0xB0));

        private void Track_Click(object sender, RoutedEventArgs e) => Bar.TrackColor = Color.FromRgb(0x55, 0x55, 0x55);

        // 控件右侧的 播放/暂停/取消 按钮
        private void Bar_StateClick(object sender, MouseButtonEventArgs e)
        {
            string Name = ((Border)sender).Name;

            if (Name == "TRun")
            {
                Bar.TRun.Visibility = Visibility.Collapsed;
                Bar.TStop.Visibility = Visibility.Visible;
                Bar.TCancel.Visibility = Visibility.Visible;
                Bar.Start();
                return;
            }

            // TStop / TCancel
            Bar.TRun.Visibility = Visibility.Visible;
            Bar.TStop.Visibility = Visibility.Collapsed;
            Bar.TCancel.Visibility = Visibility.Collapsed;
            Bar.Stop();

            if (Name == "TCancel")
            {
                ProgressSlider.Value = 0;
            }
        }
    }
}