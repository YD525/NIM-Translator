using System.Windows.Controls;
using System.Windows.Media;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System;
using NIM.SkyrimManagement;
using NIM.UIManagement;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Windows.Markup;
using NIMEngine;
using NIMEngine.Unit;
using NIM.ModParser;
using System.Collections.Generic;

namespace NIM.UIManage
{
    public class ScanAnimator
    {
        private readonly TranslateTransform _ScanTransform;
        private readonly FrameworkElement _ProcessBar;
        private DoubleAnimation _Animation;

        private readonly double _Speed = 120;
        private double _PendingTo;

        public ScanAnimator(TranslateTransform scanTransform, FrameworkElement processBar, double speed = 120)
        {
            _ScanTransform = scanTransform;
            _ProcessBar = processBar;
            _Speed = speed;
        }

        public void UpdateAnimationTarget()
        {
            _PendingTo = _ProcessBar.ActualWidth;
        }

        public void Start()
        {
            if (_Animation != null) return;
            StartNewCycle();
        }

        public void Stop()
        {
            _ScanTransform.BeginAnimation(TranslateTransform.XProperty, null);
            _Animation = null;
        }

        private void StartNewCycle()
        {
            double from = -30;
            double to = _PendingTo > 0 ? _PendingTo : _ProcessBar.ActualWidth;
            if (to <= 0) return;

            double distance = to - from;
            double durationSeconds = distance / _Speed;

            _Animation = new DoubleAnimation
            {
                From = from,
                To = to,
                Duration = TimeSpan.FromSeconds(durationSeconds),
                AutoReverse = false,
                RepeatBehavior = new RepeatBehavior(1),
                FillBehavior = FillBehavior.Stop
            };

            Timeline.SetDesiredFrameRate(_Animation, 15);

            _Animation.Completed += (s, e) =>
            {
                _ScanTransform.BeginAnimation(TranslateTransform.XProperty, null);
                _Animation = null;

                StartNewCycle();
            };

            _ScanTransform.BeginAnimation(TranslateTransform.XProperty, _Animation);
        }
    }

    public enum UI_Brush
    {
        PrimaryColor,
        BackgroundColor,
        BackgroundAColor,
        HeaderColor,
        SelectedBackgroundColor,
        ControlBackgroundColor,
        ControlBorderColor,
        ForegroundColor,
        ActiveForegroundColor,
        CaretColor,
        PlaceholderColor,
        DescriptionColor,
        BorderColor,
        HighlightColor,
        SelectionColor,
        AccentColor,
        OverlayColor,
        SuccessColor,
        ErrorColor,
        NodeRowBackgroundColor,
        NodeRowHoverColor,

        EditorBackgroundColor,
        EditorBorderColor,
        EditorPrimaryColor,
        EditorSelectionColor,
        EditorForegroundColor
    }

    public class UIHelper
    {
        #region Brush

        private static readonly Dictionary<string, SolidColorBrush> BrushCache
        = new Dictionary<string, SolidColorBrush>();    
        public static SolidColorBrush GetBrush(UI_Brush Brush)
        {
            return GetBrush(Brush.ToString());
        }

        private static SolidColorBrush GetBrush(string Key)
        {
            if (!BrushCache.TryGetValue(Key, out SolidColorBrush Brush))
            {
                Brush = new SolidColorBrush(
                    (Color)Application.Current.FindResource(Key));

                Brush.Freeze();
                BrushCache[Key] = Brush;
            }

            return Brush;
        }

        public static void ClearBrushCache()
        {
            BrushCache.Clear();
        }

        #endregion

        public static void ShowButton(Border NormalButton, bool Enable)
        {
            if (Enable)
            {
                NormalButton.Cursor = Cursors.Hand;
                NormalButton.IsEnabled = true;
                NormalButton.Opacity = 1;
            }
            else
            {
                NormalButton.Cursor = null;
                NormalButton.Opacity = 0.5;
                NormalButton.IsEnabled = false;
            }
        }

        public static Grid SelectLine = null;

        public static double DefLineHeight = 42;
        public static double DefFontSize = 15;

        public static readonly Typeface _TypeFace =
    new Typeface(SystemFonts.MessageFontFamily,
                 FontStyles.Normal,
                 FontWeights.Normal,
                 FontStretches.Normal);

        public static double MeasureTextWidth(string Text, double FontSize)
        {
            if (string.IsNullOrEmpty(Text))
                return 0;


            if (Text.Length < 16)
                return Text.Length * FontSize * 0.6;

            var Font = new FormattedText(
                Text,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                _TypeFace,
                FontSize,
                Brushes.Black,
                null,
                1);

            return Font.WidthIncludingTrailingWhitespace;
        }

        public static FakeGrid CreateFakeLine(string Type, string Key, string SourceText, string TransText, double Score)
        {
            double AutoHeight = DefLineHeight;

            if (!string.IsNullOrEmpty(SourceText))
            {
                var MaxWidth = (NIMApp.WorkWin.ActualWidth / 3) - 135;

                int RoughCharLimit = (int)(MaxWidth / (SystemFonts.MessageFontSize * 0.6));

                if (SourceText.Length > RoughCharLimit)
                {
                    AutoHeight = 82;
                }
                else
                {
                    double Width = MeasureTextWidth(SourceText, SystemFonts.MessageFontSize);
                    if (Width > MaxWidth)
                        AutoHeight = 82;
                }
            }

            return new FakeGrid(AutoHeight, Type, Key, SourceText, TransText, Score);
        }

        public static Grid CreateLine(ModFile File, FakeGrid Item)
        {
            bool IsModify = false;
            if (Item.RealSource.Length > 0)
            {
                if (Item.RealSource != Item.Source)
                {
                    IsModify = true;
                }
            }
            return CreateLine(File,IsModify, Item.Height, Item.Type, Item.Key, Item.Source, Item.Translated,"",Item.Score);
        }

        public static Grid CreateLine(ModFile Mod,bool IsModify,double Height, string Type, string Key, string SourceText, string TransText, string Emotion, double Score)
        {
            Grid MainGrid = NIMApp.RowStyleWin.CreateLine(Mod, IsModify,Height, new BaseUnit(Mod.P_Translator.GetFileUniqueKey(), Key, Type, SourceText, TransText, Emotion, Score));
            return MainGrid;
        }

        public static void SyncFromStringsFile(ModFile Mod, YDListView View)
        {
            if (Mod.EspReader == null)
            {
                return;
            }

            var CanVasHandle = View.GetMainCanvas();
            CanVasHandle.Dispatcher.Invoke(new Action(() =>
            {
                CanVasHandle.IsEnabled = false;
            }));

            for (int i = 0; i < View.RealLines.Count; i++)
            {
                var Line = View.RealLines[i];

                if (Mod.EspReader.Records.ContainsKey(Line.Key))
                {
                    var GetRealRecord = Mod.EspReader.Records[Line.Key];
                    if (Mod.FromStringsFile.Strings.ContainsKey(GetRealRecord.StringID))
                    {
                        View.RealLines[i].Source = Mod.FromStringsFile.Strings[GetRealRecord.StringID].Value;
                        View.RealLines[i].RealSource = string.Empty;
                        View.RealLines[i].SyncUI(View);
                    }
                }
            }

            CanVasHandle.Dispatcher.Invoke(new Action(() =>
            {
                CanVasHandle.IsEnabled = true;
            }));
        }

        public static void TransViewSyncEspRecord(EspReader Instance,string ParentSig, YDListView View)
        {
            var CanVasHandle = View.GetMainCanvas();
            CanVasHandle.Dispatcher.Invoke(new Action(() =>
            {
                CanVasHandle.IsEnabled = false;
            }));

            var AllRecords = Instance.SelectSig(ParentSig);

            const int BatchSize = 10000;
            int Total = AllRecords.Count;

            for (int i = 0; i < Total; i += BatchSize)
            {
                var Batch = AllRecords.Skip(i).Take(BatchSize).ToList();

                View.Parent.Dispatcher.Invoke(new Action(() =>
                {
                    foreach (var Record in Batch)
                    {
                        View.AddRowR(LineRenderer.CreateLine(
                            Record.Value.ParentSig,
                            Record.Value.FormID,
                            Record.Value.UniqueKey,
                            Record.Value.String,
                            "",
                            999));
                    }
                }), System.Windows.Threading.DispatcherPriority.Background);
            }

            CanVasHandle.Dispatcher.Invoke(new Action(() =>
            {
                CanVasHandle.IsEnabled = true;
            }));
        }
        public static void NodeCallCallback(string Name,object Call)
        {
            try
            {
                if (!NIMApp.WorkWin.IsNodeExpanded)
                {
                    return;
                }

                NIMApp.WorkWin.Dispatcher.Invoke(() =>
                {
                    try
                    {
                        NIMApp.WorkWin.NodeViewCtrl.BlinkNode(Name,new Random(Guid.NewGuid().GetHashCode()).Next(300,1200));
                    }
                    catch { }
                });
            }
            catch { }
        }

        public static void SyncAvalonEditTextLayout(TranslateView View)
        {
            if (NIMApp.SelfSetting.TextDisplay == TextLayout.LTR)
            {
                View.ToStr.FlowDirection = FlowDirection.LeftToRight;
            }
            else
            {
                View.ToStr.FlowDirection = FlowDirection.RightToLeft;
            }
        }
        public enum StyleType
        {
            BlueStyle = 0, RetroStyle = 1
        }
        
        public static void SetGlobalStyle(StyleType Style)
        {
            switch (Style)
            {
                case StyleType.BlueStyle:
                    {
                        LoadResourceDictionary("/Themes/BlueStyle.xaml");
                    }
                    break;
                case StyleType.RetroStyle:
                    {
                        LoadResourceDictionary("/Themes/RetroStyle.xaml");
                    }
                    break;
            }
        }

        public static void LoadResourceDictionary(string resourceName)
        {
            var Dict = new ResourceDictionary();
            Dict.Source = new Uri(resourceName, UriKind.Relative);
            try
            {
                Application.Current.Resources.MergedDictionaries.Clear();
            }
            catch { }
            try
            {
                Application.Current.Resources.MergedDictionaries.Add(Dict);
            }
            catch { }
            Application.Current.MainWindow?.InvalidateVisual();
            Application.Current.MainWindow?.UpdateLayout();
        }

        public static T CloneElement<T>(T source) where T : UIElement
        {
            try
            {
                if (source == null) return null;

                string xaml = XamlWriter.Save(source);
                StringReader stringReader = new StringReader(xaml);
                System.Xml.XmlReader xmlReader = System.Xml.XmlReader.Create(stringReader);

                return (T)XamlReader.Load(xmlReader);
            }
            catch { return null; }
        }

        public static int NodeViewInit = 0;
        public static void SyncNodes()
        {
            if (NodeViewInit == 0)
            {
                NIMApp.WorkWin.NodeViewCtrl.NodeEnableChanged += (Sender, Node) => 
                {
                    NIM_Engine.Config.PlatformConfigs[Node.Config.Name].Enable = Node.Enable;
                    NIM_Engine.SaveConfig();
                };

                NodeViewInit++;
            }
            NIMApp.WorkWin.NodeViewCtrl.SetNodes(NIM_Engine.Config.PlatformConfigs.Values.ToList());
        }
    }

    public enum TextLayout
    {
        LTR = 0, RTL = 1
    }
}
