using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using NIM.ApplicationLayer;
using NIM.Common;
using NIM.Controls;
using NIM.UI.Preview;
using NIMEngine;
using NIMEngine.Common;

namespace NIM.CompositeMainWindow
{
    /// <summary>
    /// Interaction logic for CoreWindow.xaml
    /// </summary>
    public partial class CoreWindow : Window
    {
        public CoreWindow()
        {
            this.Opacity = 0.01;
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
                NIMApp.SaveAndExit();
            }
        }

        #endregion

        #region Win Events
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            InitNav();

            var GetColor = new SolidColorBrush(Colors.White);
            var GetIcoColor = new SolidColorBrush(Colors.White);
            var GetPanelColor = new SolidColorBrush(Colors.White);

            InitUI();
            SetGlobalThemeColor(Colors.Blue, Colors.Green);//Test

            SetWinControlColor(new SolidColorBrush(Color.FromRgb(128, 128, 128)), new SolidColorBrush(Color.FromArgb(34, 128, 128, 128)), null, new SolidColorBrush(Color.FromRgb(40, 40, 40)));
            SetWinBorderColor(new SolidColorBrush(Color.FromRgb(20, 117, 191)));
            SetNavColor(new SolidColorBrush(Color.FromRgb(20, 117, 191)), GetIcoColor);
            SetBackground(GetPanelColor);
            SetNodeColor(Color.FromRgb(237, 237, 237), Color.FromRgb(79, 195, 247));
          
            InfoPage = new PageSwitcher(this, InFoPages);
            InfoPage.SwitchPageByHorizontal(0);

            this.Opacity = 1;

            NodeViewCtrl.TestBlinkAll();//Temp

            //Init
            {
                //NIMApp.Init(this);

                //EngineDispatcher.Init();

                NavBar.Navigate("Workspace");

                NodeViewCtrl.NodeClicked += NodeViewCtrl_NodeClicked;

                ReBuildNodes();

                //YDChart.SetAction(
                //  new Action<RealtimeLineChart>((Ref) =>
                //  {
                //      Ref.PushValue(NIMApp.ChartDataRef.GetCurrent());
                //  }),
                //  new Action<RealtimeLineChart>((Ref) =>
                //  {
                //      Ref.PushValue(NIMApp.ChartDataRef.Total);
                //  }),
                //  NIMApp.ChartDataRef
                // );

                //PluginViewCtrl.PluginProvider = NIM_Engine.GetAllPlugins;

                //PluginViewCtrl.EnableHandler = new Func<string, bool>((Key) =>
                //{
                //    return NIM_Engine.EnablePlugin(Key);
                //});

                //PluginViewCtrl.DisableHandler = new Func<string, bool>((Key) =>
                //{
                //    return NIM_Engine.DisablePlugin(Key);
                //});

                //SelectFristSettingNav();
                //InfoPage.SwitchPageByHorizontal(0);

                //if (TranslateConfigView == null)
                //{
                //    TranslateConfigView = new TranslationConfig(this);
                //    TranslateConfigView.Hide();
                //}
            }
        }
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            NIMApp.SaveAndExit();
        }
        #endregion

        #region LeftNav
        private void InitNav()
        {
            NavBar.NavClicked += NavBar_NavClicked;
            NavBar.ExpandChanged += NavBar_ExpandChanged;
            NavBar.NavWidthChanged += NavBar_NavWidthChanged;

            WindowButtons.Click += WindowButtons_Click;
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

            _Wingman_Border.IsAnimated = false;
            _Wingman_Border.AnimationFps = 60;
            _Wingman_Border.LapSeconds = 4;
            _Wingman_Border.TailLength = 0.25;
            _Wingman_Border.CometCount = 2;

            _Wingman_Mascot = WingmanMascot.Attach(this);
            _Wingman_Mascot.Align = MascotAlign.Left;

            // Put the mascot PNG images here, e.g. x:\xxx\Test.png
            _Wingman_Mascot.Register("Normal", "\\Pic\\CG.png");

            //_Wingman_Mascot.Register("Smile", "Images/smile.png");
            //_Wingman_Mascot.Register("Angry", "Images/angry.png");
            //_Wingman_Mascot.Register("Think", "Images/think.png");

            _Wingman_Mascot.SetExpression("Normal");
        }

        public void SetGlobalThemeColor(Color ThemeColor, Color HighlightColor)
        {
            double Luminance = ThemeColor.R * 0.299 + ThemeColor.G * 0.587 + ThemeColor.B * 0.114;
            bool IsDark = Luminance < 128.0;

            Color AccentSoft = Color.FromArgb(255,
            (byte)(ThemeColor.R * 0.35 + 255 * 0.65),
            (byte)(ThemeColor.G * 0.35 + 255 * 0.65),
            (byte)(ThemeColor.B * 0.35 + 255 * 0.65));

            if (IsDark)
            {
                PreviewDialogWindow.SetButtonColor(new SolidColorBrush(ThemeColor), new SolidColorBrush(AccentSoft), new SolidColorBrush(Colors.White));
            }
            else
            {
                PreviewDialogWindow.SetButtonColor(new SolidColorBrush(ThemeColor), new SolidColorBrush(AccentSoft), null);
            }

            Application.Current.Resources["ForegroundBrush"] = new SolidColorBrush(Colors.Black);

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
                _Wingman_Border.GlowRadius = 8;
                _Wingman_Border.GlowOpacity = 0.35;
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
                if (File.Exists(Any))
                {
                    SetBackground(new Uri(Any, UriKind.Absolute), Stretch);
                }
                else
                {
                    try
                    {
                        Uri Uri = new Uri(Any, UriKind.RelativeOrAbsolute);
                        var StreamInfo = Application.GetResourceStream(Uri);

                        if (StreamInfo != null)
                        {
                            var Bitmap = new BitmapImage();
                            Bitmap.BeginInit();
                            Bitmap.StreamSource = StreamInfo.Stream;
                            Bitmap.CacheOption = BitmapCacheOption.OnLoad;
                            Bitmap.EndInit();
                            Bitmap.Freeze();

                            StreamInfo.Stream.Dispose();

                            MainBackground.Background = new ImageBrush
                            {
                                ImageSource = Bitmap,
                                Stretch = Stretch
                            };
                        }
                    }
                    catch { }
                }
            }));
        }

        
        public void SetNodeColor(Color ThemeColor, Color SelectionColor)
        {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                Func<Color, Color, double, Color> Mix = (A, B, Amount) =>
                {
                    if (Amount < 0.0) Amount = 0.0;
                    else if (Amount > 1.0) Amount = 1.0;

                    return Color.FromRgb(
                        (byte)(A.R + (B.R - A.R) * Amount),
                        (byte)(A.G + (B.G - A.G) * Amount),
                        (byte)(A.B + (B.B - A.B) * Amount));
                };

                Func<Color, SolidColorBrush> MakeBrush = C =>
                {
                    var B = new SolidColorBrush(C);
                    B.Freeze();
                    return B;
                };

                // Compute luminance: values below 128 are treated as dark theme, otherwise light theme
                double Luminance = ThemeColor.R * 0.299 + ThemeColor.G * 0.587 + ThemeColor.B * 0.114;
                bool IsDark = Luminance < 128.0;

                byte LumaByte = (byte)Luminance;
                Color NeutralBase = Color.FromRgb(LumaByte, LumaByte, LumaByte);
                Color DominantBase = Mix(ThemeColor, NeutralBase, 0.15);

                Color SurfaceMain, HeaderBg, PillBg;
                Color BorderSoft, BorderStrong;
                Color TextPrimary, TextSecondary;
                Color HoverBg, CheckedBg;

                if (IsDark)
                {
                    // Invert for dark theme: lift surfaces and borders toward light tones
                    SurfaceMain = Mix(DominantBase, Colors.White, 0.04);
                    HeaderBg = Mix(DominantBase, Colors.White, 0.08);
                    PillBg = Mix(DominantBase, Colors.White, 0.12);

                    BorderSoft = Mix(DominantBase, Colors.White, 0.16);
                    BorderStrong = Mix(DominantBase, Colors.White, 0.28);

                    TextPrimary = Mix(Colors.White, NeutralBase, 0.15);
                    TextSecondary = Mix(Colors.White, NeutralBase, 0.50);

                    HoverBg = Mix(SurfaceMain, Colors.White, 0.06);
                    CheckedBg = Mix(SurfaceMain, SelectionColor, 0.22);
                }
                else
                {
                    // Light theme: keep primary color dominant and reserve SelectionColor for selection state
                    SurfaceMain = Mix(DominantBase, Colors.White, 0.65);
                    HeaderBg = Mix(DominantBase, Colors.White, 0.72);
                    PillBg = Mix(DominantBase, Colors.White, 0.55);

                    BorderSoft = Mix(DominantBase, Colors.Black, 0.14);
                    BorderStrong = Mix(DominantBase, Colors.Black, 0.26);

                    TextPrimary = Mix(Colors.Black, NeutralBase, 0.16);
                    TextSecondary = Mix(Colors.Black, NeutralBase, 0.50);

                    HoverBg = Mix(SurfaceMain, Colors.Black, 0.04);
                    CheckedBg = Mix(SurfaceMain, SelectionColor, 0.18);
                }

                Brush BrText = MakeBrush(TextPrimary);
                Brush BrSecondary = MakeBrush(TextSecondary);
                Brush BrSelection = MakeBrush(SelectionColor);

                // Node rows
                NodeViewCtrl.RowBackground = MakeBrush(SurfaceMain);
                NodeViewCtrl.RowHoverBackground = MakeBrush(HoverBg);
                NodeViewCtrl.RowBorderBrush = MakeBrush(BorderSoft);

                NodeViewCtrl.NameForeground = BrText;
                NodeViewCtrl.DisabledNameForeground = BrSecondary;
                NodeViewCtrl.SubTextForeground = BrSecondary;

                // Group headers
                NodeViewCtrl.HeaderBackground = MakeBrush(HeaderBg);
                NodeViewCtrl.HeaderBorderBrush = MakeBrush(BorderSoft);
                NodeViewCtrl.HeaderForeground = BrText;
                NodeViewCtrl.ChevronForeground = BrSecondary;

                // Count pill
                NodeViewCtrl.PillBackground = MakeBrush(PillBg);
                NodeViewCtrl.PillBorderBrush = MakeBrush(BorderStrong);
                NodeViewCtrl.PillForeground = BrText;

                // Switch
                NodeViewCtrl.SwitchBackground = MakeBrush(PillBg);
                NodeViewCtrl.SwitchBorderBrush = MakeBrush(BorderStrong);
                NodeViewCtrl.SwitchThumbBrush = BrSecondary;
                NodeViewCtrl.SwitchCheckedBackground = MakeBrush(CheckedBg);
                NodeViewCtrl.SwitchAccentBrush = BrSelection;

                // Scrollbar
                NodeViewCtrl.ScrollBarBackground = Brushes.Transparent;
                NodeViewCtrl.ScrollThumbBrush = MakeBrush(BorderStrong);
                NodeViewCtrl.ScrollThumbHoverBrush = BrSecondary;
                NodeViewCtrl.ScrollThumbDragBrush = BrText;
            }));
        }
        #endregion

        #region Nav

        private void NavBar_NavClicked(object sender, NavClickEventArgs e)
        {
            switch (e.Key)
            {
                case "Nodes":
                    {

                    }
                    break;
                case "Workspace":
                    {
                        StopLexGlowLoop();
                    }
                    break;

                case "Settings":
                    {
                        StopLexGlowLoop();
                    }
                    break;

                case "InFo":
                    {
                        StartLexGlowLoop();
                    }
                    break;

                case "DashBoard":
                    {
                        StopLexGlowLoop();
                    }
                    break;
            }
        }
        #endregion

        #region Node
        private void NodeViewCtrl_NodeClicked(object sender, NodeEventArgs e)
        {
            string SetKey = e.Config.Name;
            if (NIM_Engine.Config.PlatformConfigs.ContainsKey(SetKey))
            {
                NIM_Engine.Config.PlatformConfigs[SetKey].Enable = e.Enable;
            }
        }

        public void ReBuildNodes()
        {
            NodeViewCtrl.SetNodes(NIM_Engine.Config.PlatformConfigs.Values.ToList());
        }

        #endregion

        #region InFo Page


        #region AppName Effect

        public Storyboard XTGlowLoopStoryboard = null;
        private void StartLexGlowLoop()
        {
            XTGlowLoopStoryboard = (Storyboard)FindResource("XTGlowLoop");
            XTGlowLoopStoryboard.Begin();
        }
        private void StopLexGlowLoop()
        {
            XTGlowLoopStoryboard?.Stop();
            XTGlowLoopStoryboard = null;
        }

        #endregion

        private PageSwitcher InfoPage = null;
        private void ChangeInFoPage(object sender, MouseButtonEventArgs e)
        {
            int Index = P_Convert.ObjToInt((sender as Ellipse).Tag);

            if (sender is Ellipse)
            {
                InfoPage.SwitchPageByHorizontal(Index);

                foreach (var Child in ((sender as Ellipse).Parent as StackPanel).Children)
                {
                    if (Child is Ellipse OtherEllipse)
                    {
                        OtherEllipse.Style = (Style)FindResource("PageBtn");
                    }
                }

                (sender as Ellipse).Style = (Style)FindResource("PageBtnSelected");
            }
        }

        private void OpenUrl_MouseDown(object sender, MouseButtonEventArgs e)
        {
            string GetUrl = "";
            string GetTag = "";

            if (sender is Label)
            {
                GetUrl = "";
                GetTag = P_Convert.ObjToStr(((Label)sender).Tag);

                if (GetTag.Length > 0)
                {
                    GetUrl = GetTag;
                }
                else
                {
                    GetUrl = P_Convert.ObjToStr(((Label)sender).Content);
                }
            }
            if (sender is Run)
            {
                GetUrl = "";
                GetTag = P_Convert.ObjToStr(((Run)sender).Tag);

                if (GetTag.Length > 0)
                {
                    GetUrl = GetTag;
                }
                else
                {
                    GetUrl = P_Convert.ObjToStr(((Run)sender).Text);
                }
            }

            if (GetUrl.Length > 0)
            {
                if (MessageBoxExtend.Show(this, "Prompt", "Do you want to open your default browser and visit\n " + GetUrl + "\n?", PreviewDialogSeverity.Information, true))
                {
                    ExplorerHelper.OpenUrl(GetUrl);
                }
            }
        }
        #endregion


    }
}
