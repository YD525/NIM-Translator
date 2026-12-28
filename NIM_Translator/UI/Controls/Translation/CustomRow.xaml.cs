using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using NIM.SkyrimManagement;
using NIM.UI;
using NIMEngine.Additional;
using NIMEngine.Memory;
using NIM.ModParser;
using NIMEngine;
using NIMEngine.Engine.Translate;

namespace NIM.Controls
{
    public partial class CustomRow : UserControl
    {
        public const double TallHeight = 82;

        private static double TextMaxWidth
        {
            get
            {
                if (NIMApp.WorkWin == null || !NIMApp.WorkWin.Dispatcher.CheckAccess())
                    return 0;

                return (NIMApp.WorkWin.ActualWidth / 2) - 165;
            }
        }

        private static int RoughCharLimit(double MaxWidth)
        {
            return (int)(MaxWidth / (SystemFonts.MessageFontSize * 0.6));
        }

        public static double EstimateHeight(string Source)
        {
            if (string.IsNullOrEmpty(Source))
                return UIHelper.DefLineHeight;

            double MaxWidth = TextMaxWidth;
            if (MaxWidth <= 0)
                return UIHelper.DefLineHeight;

            return Source.Length > RoughCharLimit(MaxWidth) ? TallHeight : UIHelper.DefLineHeight;
        }

        public static double MeasureHeight(string Source)
        {
            if (string.IsNullOrEmpty(Source))
                return UIHelper.DefLineHeight;

            double MaxWidth = TextMaxWidth;

            if (Source.Length > RoughCharLimit(MaxWidth))
                return TallHeight;

            if (UIHelper.MeasureTextWidth(Source, SystemFonts.MessageFontSize) > MaxWidth)
                return TallHeight;

            return UIHelper.DefLineHeight;
        }

        // ---------------------------------------------------------------
        //  State
        // ---------------------------------------------------------------

        public static List<string> RecordModifyStates = new List<string>();

        private static readonly SolidColorBrush ModifiedStateBrush;
        private static readonly SolidColorBrush NormalStateBrush;

        static CustomRow()
        {
            ModifiedStateBrush = new SolidColorBrush(Color.FromRgb(184, 225, 242));
            ModifiedStateBrush.Freeze();

            NormalStateBrush = new SolidColorBrush(Color.FromRgb(0x45, 0x45, 0x45));
            NormalStateBrush.Freeze();
        }

        // Shared by all rows, changing Color repaints every visible row. UI thread only.
        private static class Theme
        {
            public static readonly SolidColorBrush Font = new SolidColorBrush(Colors.White);                               // Default: White
            public static readonly SolidColorBrush Divider = new SolidColorBrush(Color.FromArgb(0x80, 0, 0, 0));          // Default: #80000000
            public static readonly SolidColorBrush SelectedLine = new SolidColorBrush(Color.FromArgb(0x80, 255, 255, 255));
            public static readonly SolidColorBrush SelectedBack = new SolidColorBrush(Colors.Transparent);                // Default: none
            public static readonly SolidColorBrush Box = new SolidColorBrush(Color.FromArgb(0x1A, 255, 255, 255));
        }

        public static void SetTheme(Color font, Color highlight, Color? selected = null)
        {
            Theme.Font.Color = font;
            Theme.SelectedLine.Color = Color.FromArgb(0x80, highlight.R, highlight.G, highlight.B);
            Theme.SelectedBack.Color = selected ?? Colors.Transparent;
            Theme.Box.Color = Color.FromArgb(0x1A, highlight.R, highlight.G, highlight.B);
        }

        public FakeGrid Data { get; private set; }
        public string Key { get; private set; } = "";

        private ModFile _Mod = null;
        private bool _IsNormalView = false;

        public CustomRow()
        {
            InitializeComponent();
            TranslatedEditor.TextArea.LeftMargins.Clear();
            TranslatedEditor.TextArea.SelectionBrush = Theme.Box;
            TranslatedEditor.TextArea.SelectionForeground = Theme.Font;
            TranslatedEditor.TextArea.SelectionBorder = null;

            OriginalText.CaretBrush = Theme.Font;
            HeadArrow.Fill = Theme.Font;
            LineBorder.BorderBrush = Theme.Divider;
        }

        // ---------------------------------------------------------------
        //  Binding
        // ---------------------------------------------------------------

        public void Bind(ModFile Mod, FakeGrid Item)
        {
            Item.SyncData(Mod, out bool IsCloud);

            _Mod = Mod;
            Data = Item;
            Key = Item.Key;
            _IsNormalView = NIMApp.SelfSetting.ViewMode == "Normal";

            bool FromDictionary = Item.Prepare(Mod);

            if (FromDictionary && !RecordModifyStates.Contains(Key))
            {
                RecordModifyStates.Add(Key);
            }
            SetModified(FromDictionary || RecordModifyStates.Contains(Key));

            // Local values override whatever LineStyle sets
            this.Height = Item.Height;
            RootGrid.Height = Item.Height;

            SyncColumnWidth(Mod.Win.TransViewHeader.ColumnDefinitions);

            // Type column
            EspReader EspInstance = null;
            if (Mod.Type == GameFileType.ESP)
            {
                EspInstance = Mod.EspReader;
            }

            if (EspInstance != null)
            {
                if (EspInstance.Records.ContainsKey(Key))
                {
                    TypeText.Text = EspInstance.Records[Key].ParentSig + " " + EspInstance.Records[Key].ChildSig;
                }
            }
            else
            {
                TypeText.Text = Item.Type;
            }

            LeaderMark.Visibility = Mod.HeadKeys.Contains(Key) ? Visibility.Visible : Visibility.Hidden;

            OriginalText.Text = Item.Source;
            TranslatedEditor.Text = Item.Translated;

            // Font color
            Color FontColor = Colors.White;
            var QueryColor = FontColorFinder.FindColor(NIM_Engine.GetFileUniqueKey(), Key);
            if (QueryColor != null)
            {
                FontColor = Color.FromRgb((byte)QueryColor.R, (byte)QueryColor.G, (byte)QueryColor.B);
            }
            SetFontColor(FontColor);

            // View mode
            if (_IsNormalView)
            {
                TranslatedEditor.Cursor = Cursors.Hand;
                TranslatedBorder.Background = null;
                TranslatedBorder.Cursor = null;

                TranslatedEditor.IsReadOnly = true;
                TranslatedEditor.TextArea.Caret.Hide();
                TranslatedEditor.IsHitTestVisible = false;
                TranslatedEditor.TextArea.Caret.CaretBrush = Brushes.Transparent;
            }
            else
            {
                TranslatedBorder.Background = Theme.Box;
                TranslatedEditor.TextArea.Caret.CaretBrush = Theme.Font;

                TranslatedEditor.Cursor = Cursors.IBeam;
                TranslatedEditor.IsReadOnly = false;
            }

            ApplyLTROrRtl();

            // Negative score = invalid line
            if (Item.Score < 0)
            {
                OriginalText.Foreground = Brushes.Red;
                TranslatedEditor.Foreground = Brushes.Red;
                TypeText.Foreground = Brushes.Red;
                TranslatedBorder.Visibility = Visibility.Collapsed;
                TranslatedEditor.IsReadOnly = true;
            }
        }

        // ---------------------------------------------------------------
        //  Small API used by YDListView / FakeGrid / the tab
        // ---------------------------------------------------------------

        public void SyncColumnWidth(ColumnDefinitionCollection Cols)
        {
            ColKey.Width = Cols[0].Width;
            ColOriginal.Width = Cols[1].Width;
            ColTranslated.Width = Cols[2].Width;
        }

        public void SetOriginal(string Text)
        {
            OriginalText.Text = Text;
        }

        public void SetTranslated(string Text)
        {
            TranslatedEditor.Text = Text;
        }

        public void SetFontColor(int R, int G, int B)
        {
            SetFontColor(Color.FromRgb((byte)R, (byte)G, (byte)B));
        }

        public void SetFontColor(Color FontColor)
        {
            // White means "not marked", so it follows the theme font color
            SolidColorBrush Brush = FontColor == Colors.White ? Theme.Font : new SolidColorBrush(FontColor);

            TypeText.Foreground = Brush;
            OriginalText.Foreground = Brush;
            TranslatedEditor.Foreground = Brush;
        }

        public void SetModified(bool Modified)
        {
            if (Modified)
                StateMark.Background = ModifiedStateBrush;
            else
                StateMark.Background = NormalStateBrush;
        }

        public void MarkHead(bool Check = true)
        {
            HeadArrow.Visibility = Check ? Visibility.Visible : Visibility.Collapsed;
        }

        public void SetSelected(bool Selected)
        {
            LineBorder.BorderBrush = Selected ? Theme.SelectedLine : Theme.Divider;
            LineBorder.Background = Selected ? Theme.SelectedBack : null;
            ColorColumn.Width = new GridLength(Selected ? 15 : 0, GridUnitType.Pixel);
        }

        public void FocusEditor()
        {
            TranslatedEditor.Focus();
        }

        // ---------------------------------------------------------------
        //  Internals
        // ---------------------------------------------------------------

        private void ApplyLTROrRtl()
        {
            TranslatedEditor.HorizontalAlignment = HorizontalAlignment.Stretch;

            if (NIMApp.SelfSetting.TextDisplay == TextLayout.RTL)
            {
                TranslatedEditor.FlowDirection = FlowDirection.RightToLeft;
            }
            else
            {
                TranslatedEditor.FlowDirection = FlowDirection.LeftToRight;
            }
        }

        private void SaveText()
        {
            // Nothing to save in Normal view or without an active tab
            if (_IsNormalView ||
                NIMApp.WorkWin == null ||
                NIMApp.WorkWin.ActiveTab == null) return;

            string Text = TranslatedEditor.Text;
            var Target = NIMApp.WorkWin.ActiveTab.TransListView.KeyToFakeGrid(Key);

            if (Target != null)
            {
                TranslatorHub.TryGetLink(out P_Dict<string, P_String> Link);

                Link[Key] = new P_String(Text, P_StringType.User);

                Target.SyncData(NIMApp.WorkWin.ActiveTab.Mod, out bool IsCloud);

                MultiWindowController.HistoryWin?.RefreshData();
                NIMApp.WorkWin.ActiveTab.ReSetHistoryPointer();
            }

            ApplyLTROrRtl();
        }

        private void UpdateRowScrollBar()
        {
            TranslatedEditor.VerticalScrollBarVisibility = FitsOneLine() ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Auto;
        }

        private bool FitsOneLine()
        {
            string Text = TranslatedEditor.Text;

            if (string.IsNullOrEmpty(Text)) return true;
            if (Text.IndexOf('\n') >= 0 || Text.Length > 500) return false;
            if (TranslatedEditor.ActualWidth <= 0) return false;

            var Formatted = new FormattedText(
                Text,
                System.Globalization.CultureInfo.CurrentUICulture,
                TranslatedEditor.FlowDirection,
                new Typeface(TranslatedEditor.FontFamily, TranslatedEditor.FontStyle, TranslatedEditor.FontWeight, TranslatedEditor.FontStretch),
                TranslatedEditor.FontSize,
                Brushes.Black,
                null,
                1);

            return Formatted.WidthIncludingTrailingWhitespace <= TranslatedEditor.ActualWidth - 8;
        }

        // ---------------------------------------------------------------
        //  Event handlers (wired in xaml)
        // ---------------------------------------------------------------

        private void Editor_LostFocus(object sender, RoutedEventArgs e)
        {
            SaveText();
        }

        private void Editor_MouseLeave(object sender, MouseEventArgs e)
        {
            SaveText();
        }

        private void Editor_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_IsNormalView) UpdateRowScrollBar();
        }

        private void Editor_TextChanged(object sender, EventArgs e)
        {
            if (_IsNormalView) UpdateRowScrollBar();
        }

        // Rows must not eat the wheel, forward it to the list's ScrollViewer.
        private void ForwardMouseWheel(object sender, MouseWheelEventArgs e)
        {
            DependencyObject Up = VisualTreeHelper.GetParent((DependencyObject)sender);

            while (Up != null && !(Up is ScrollViewer))
            {
                Up = VisualTreeHelper.GetParent(Up);
            }

            ScrollViewer Sv = Up as ScrollViewer;
            if (Sv != null)
            {
                Sv.ScrollToVerticalOffset(Sv.VerticalOffset - e.Delta);
                e.Handled = true;
            }
        }

        private void Swatch_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_Mod == null || _Mod.ListView == null) return;

            SolidColorBrush Brush = ((Border)sender).Background as SolidColorBrush;
            if (Brush == null) return;

            _Mod.ListView.ChangeFontColor(NIM_Engine.GetFileUniqueKey(), Brush.Color.R, Brush.Color.G, Brush.Color.B);
        }
    }
}