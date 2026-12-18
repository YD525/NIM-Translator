// ===================== TranslateRow.xaml.cs =====================
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using NIM.SkyrimManagement;
using NIM.UIManage;
using NIM.UIManagement;
using NIMEngine.Additional;
using NIMEngine.Memory;
using NIM.ModParser;
using NIMEngine;
using NIMEngine.Engine.Translate;

namespace NIM.Controls
{
    public partial class TranslateRow : UserControl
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

        static TranslateRow()
        {
            ModifiedStateBrush = new SolidColorBrush(Color.FromRgb(184, 225, 242));
            ModifiedStateBrush.Freeze();
        }

        public FakeGrid Data { get; private set; }
        public string Key { get; private set; } = "";

        private ModFile _Mod = null;
        private bool _IsNormalView = false;

        public TranslateRow()
        {
            InitializeComponent();
            TranslatedEditor.TextArea.LeftMargins.Clear();
        }

        // ---------------------------------------------------------------
        //  Binding
        // ---------------------------------------------------------------

        public void Bind(ModFile Mod, FakeGrid Item)
        {
            Item.SyncData(Mod,out bool IsCloud);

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
            if (FontColor == Colors.White)
            {
                FontColor = (Color)Application.Current.Resources["DefFontColor"];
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
                TranslatedEditor.TextArea.Caret.CaretBrush = Brushes.White;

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
            SolidColorBrush Brush = new SolidColorBrush(FontColor);
            Brush.Freeze();

            TypeText.Foreground = Brush;
            OriginalText.Foreground = Brush;
            TranslatedEditor.Foreground = Brush;
        }

        public void SetModified(bool Modified)
        {
            if (Modified)
                StateMark.Background = ModifiedStateBrush;
            else
                StateMark.ClearValue(Panel.BackgroundProperty);
        }

        public void MarkHead(bool Check = true)
        {
            HeadArrow.Visibility = Check ? Visibility.Visible : Visibility.Collapsed;
        }

        public void SetSelected(bool Selected)
        {
            if (Selected)
            {
                LineBorder.BorderBrush = UIHelper.GetBrush(UI_Brush.EditorSelectionColor);
                ColorColumn.Width = new GridLength(15, GridUnitType.Pixel);
            }
            else
            {
                LineBorder.BorderBrush = new SolidColorBrush((Color)Application.Current.Resources["LineANormal"]);
                ColorColumn.Width = new GridLength(0, GridUnitType.Pixel);
            }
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

            if (NIMApp.SelfSetting.TextDisplay == UIManage.TextLayout.RTL)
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

                TranslateView.CurrentHistory?.RefreshData();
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