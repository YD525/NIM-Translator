using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using NIMEngine;
using NIM.ApplicationLayer;
using NIM.FileManagement;

namespace NIM
{
    /// <summary>
    /// Hosts startup progress and recoverable initialization failures before the main shell opens.
    /// </summary>
    public partial class SplashWindow : Window
    {
        private readonly PreviewDiagnosticService _diagnostics = new PreviewDiagnosticService();
        private bool _isInitializing;
        private bool _startupSucceeded;
        private bool _isLeftMouseDown;

        /// <summary>Creates the startup and recovery surface.</summary>
        public SplashWindow()
        {
            InitializeComponent();
            WindowButtons.Click += WindowButtons_Click;
        }

        private void WindowButtons_Click(object sender, string Key)
        {
            if (Key == "Close")
            {
                NIMApp.CloseAll();
            }
        }

        /// <summary>Gets the main shell after successful initialization.</summary>
        public static Window Main { get; private set; }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_startupSucceeded)
            {
                NIMApp.CloseAll();
            }
        }

        private void Close_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void WinHead_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                _isLeftMouseDown = true;
            }

            if (!_isLeftMouseDown)
            {
                return;
            }

            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                _isLeftMouseDown = false;
            }
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Version.Content = NIMApp.CurrentVersion;
            await InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            if (_isInitializing)
            {
                return;
            }

            _isInitializing = true;
            LoadingPanel.Visibility = Visibility.Visible;
            //FailurePanel.Visibility = Visibility.Collapsed;
            SetLogMessage("Startup_Initializing");
            _diagnostics.Record(PreviewDiagnosticSeverity.Information, "startup.initialization.started");
            try
            {
                //var Get = SHA256_Validator.ComputeFileSHA256(@"C:\Users\52508\source\repos\NIM-Plugin\NIM-NodePack\bin\x64\Release\NIM-NodePack.dll");
                //var Get = SHA256_Validator.ComputeFileSHA256(@"C:\Users\52508\source\repos\NIM-Plugin\ScriptVariantMap\bin\x64\Release\ScriptVariantMap.dll");

                string applicationPath = NIMApp.GetFullPath(@"\");
                await Task.Run(() =>
                {
                    NIMApp.PrepareFileDirectory();
                    NIM_Engine.Init(applicationPath, step => SetLogMessage(step.ToString()));
                });
                SetLogMessage("Startup_Launching");
                _diagnostics.Record(PreviewDiagnosticSeverity.Information, "startup.initialization.succeeded");
                Main = new ChooseLayout(_diagnostics);
                (Main as ChooseLayout).AutoShow();
                _startupSucceeded = true;

                Close();
            }
            catch (Exception exception)
            {
                _diagnostics.Record(
                    PreviewDiagnosticSeverity.Error,
                    "startup.initialization.failed",
                    exception.GetType().Name);

                //FailureDetail.Text = PreviewMessageCatalog.Format("Startup_Failed_Detail",exception.GetType().Name);
                LoadingPanel.Visibility = Visibility.Collapsed;
                //FailurePanel.Visibility = Visibility.Visible;

                MessageBoxExtend.Show(this,"Error", "Startup.initialization.failed\n" + PreviewMessageCatalog.Format("Startup_Failed_Detail", exception.GetType().Name),PreviewDialogSeverity.Error);
            }
            finally
            {
                _isInitializing = false;
            }
        }

      

        private void SetLogMessage(string message)
        {
            Dispatcher.Invoke(new Action(() => Log.Content = message));
        }

        private async void Retry_Click(object sender, RoutedEventArgs e)
        {
            await InitializeAsync();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
