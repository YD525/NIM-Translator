using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using NIM.ModParser;
using NIM.SkyrimManagement;
using NIM.UI;

namespace NIM
{
    public class TrackingItem
    {
        public ModFile ModRef;
        public string Key = "";
        public TrackingItem(ModFile ModRef, string Key)
        {
            this.ModRef = ModRef;
            this.Key = Key;
        }
    }

    public class TrackingCard
    {
        public string Text { get; }
        public string Emotion { get; set; }
        public bool IsTitle { get; set; }
        public string Label { get; set; }
        public string Info { get; set; }
        public bool IsCurrent { get; set; }
        public TrackingItem Track { get; set; }

        public TrackingCard(string Text)
        {
            this.Text = Text ?? "";
        }
    }

    public partial class RecordTracking : Window
    {
        private bool _NpcUserCollapsed = false;
        private bool _RelatedTextUserCollapsed = false;
        private bool _DialogueUserCollapsed = false;

        private Window _Owner;

        private bool _NpcExpanded = true;
        private bool _RelatedTextExpanded = true;
        private bool _DialogueExpanded = true;

        public ModFile ModRef = null;

        public RecordTracking(ModFile Mod, Window Owner, Color? ThemeColor = null, Color? HighlightColor = null)
        {
            InitializeComponent();

            _Owner = Owner;
            this.ModRef = Mod;

            if (ThemeColor.HasValue && HighlightColor.HasValue)
            {
                SetThemeColor(ThemeColor.Value, HighlightColor.Value);
            }

            this.Owner = _Owner;
            this.Loaded += RecordTracking_Loaded;
            this.Closed += RecordTracking_Closed;

            _Owner.LocationChanged += OwnerMainWindow_LocationChanged;
            _Owner.SizeChanged += OwnerMainWindow_SizeChanged;
            _Owner.StateChanged += OwnerMainWindow_StateChanged;
            _Owner.Closed += OwnerMainWindow_Closed;
        }

        // ================= Theme =================

        private static Color Mix(Color A, Color B, double Amount)
        {
            if (Amount < 0.0) Amount = 0.0;
            else if (Amount > 1.0) Amount = 1.0;

            return Color.FromRgb(
                (byte)(A.R + (B.R - A.R) * Amount),
                (byte)(A.G + (B.G - A.G) * Amount),
                (byte)(A.B + (B.B - A.B) * Amount));
        }

        private static double Luma(Color C)
        {
            return C.R * 0.299 + C.G * 0.587 + C.B * 0.114;
        }

        private static SolidColorBrush MakeBrush(Color C)
        {
            var B = new SolidColorBrush(C);
            B.Freeze();
            return B;
        }

        private Color? _LastThemeColor = null;
        private Color? _LastHighlightColor = null;

        public void SetThemeColor(Color ThemeColor, Color HighlightColor)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(() => SetThemeColor(ThemeColor, HighlightColor)));
                return;
            }

            if (_LastThemeColor == ThemeColor && _LastHighlightColor == HighlightColor)
                return;

            _LastThemeColor = ThemeColor;
            _LastHighlightColor = HighlightColor;

            double Luminance = Luma(ThemeColor);
            bool IsDark = Luminance < 128.0;

            byte LumaByte = (byte)Luminance;
            Color NeutralBase = Color.FromRgb(LumaByte, LumaByte, LumaByte);
            Color DominantBase = Mix(ThemeColor, NeutralBase, 0.15);

            Color Card, BorderSoft, BorderStrong, TextPrimary, TextSecondary, Accent;

            if (IsDark)
            {
                Card = Mix(DominantBase, Colors.White, 0.08);
                BorderSoft = Mix(DominantBase, Colors.White, 0.16);
                BorderStrong = Mix(DominantBase, Colors.White, 0.28);
                TextPrimary = Mix(Colors.White, NeutralBase, 0.15);
                TextSecondary = Mix(Colors.White, NeutralBase, 0.50);
                Accent = Mix(DominantBase, Colors.White, 0.75);
            }
            else
            {
                Card = Mix(DominantBase, Colors.Black, 0.06);
                BorderSoft = Mix(DominantBase, Colors.Black, 0.14);
                BorderStrong = Mix(DominantBase, Colors.Black, 0.26);
                TextPrimary = Mix(Colors.Black, NeutralBase, 0.16);
                TextSecondary = Mix(Colors.Black, NeutralBase, 0.50);
                Accent = Mix(DominantBase, Colors.Black, 0.55);
            }

            Color OnHighlight = Luma(HighlightColor) >= 140.0 ? Colors.Black : Colors.White;
            Color OnTitleBadge = Luma(TextSecondary) >= 140.0 ? Colors.Black : Colors.White;

            Resources["WinBackgroundBrush"] = MakeBrush(ThemeColor);
            Resources["WinBorderBrush"] = MakeBrush(BorderSoft);
            Resources["CardBrush"] = MakeBrush(Card);
            Resources["TextBrush"] = MakeBrush(TextPrimary);
            Resources["SubTextBrush"] = MakeBrush(TextSecondary);
            Resources["AccentBrush"] = MakeBrush(Accent);
            Resources["HighlightBrush"] = MakeBrush(HighlightColor);
            Resources["HighlightTextBrush"] = MakeBrush(OnHighlight);
            Resources["TitleBadgeBrush"] = MakeBrush(TextSecondary);
            Resources["TitleBadgeTextBrush"] = MakeBrush(OnTitleBadge);
            Resources["ScrollThumbBrush"] = MakeBrush(BorderStrong);
            Resources["ScrollThumbHoverBrush"] = MakeBrush(TextSecondary);
        }

        // ================= Window follow =================

        private void RecordTracking_Loaded(object Sender, RoutedEventArgs E)
        {
            UpdateFollowPosition();
        }

        private void OwnerMainWindow_LocationChanged(object Sender, EventArgs E)
        {
            UpdateFollowPosition();
        }

        private void OwnerMainWindow_SizeChanged(object Sender, SizeChangedEventArgs E)
        {
            UpdateFollowPosition();
        }

        public void UpdateAllSectionHeights()
        {
            NpcRow.BeginAnimation(RowDefinition.HeightProperty, null);
            NpcChevronRotate.BeginAnimation(RotateTransform.AngleProperty, null);
            bool hasNpc = NpcList.Items.Count > 0;
            bool NpcOpen = hasNpc && !_NpcUserCollapsed;
            NpcRow.Height = new GridLength(NpcOpen ? 1 : 0, GridUnitType.Star);
            NpcChevronRotate.Angle = NpcOpen ? 0 : 180;
            _NpcExpanded = NpcOpen;

            RelatedTextRow.BeginAnimation(RowDefinition.HeightProperty, null);
            RelatedTextChevronRotate.BeginAnimation(RotateTransform.AngleProperty, null);
            bool hasRelated = RelatedTextList.Items.Count > 0;
            bool RelatedOpen = hasRelated && !_RelatedTextUserCollapsed;
            RelatedTextRow.Height = new GridLength(RelatedOpen ? 1 : 0, GridUnitType.Star);
            RelatedTextChevronRotate.Angle = RelatedOpen ? 0 : 180;
            _RelatedTextExpanded = RelatedOpen;

            DialogueRow.BeginAnimation(RowDefinition.HeightProperty, null);
            DialogueChevronRotate.BeginAnimation(RotateTransform.AngleProperty, null);
            bool hasDialogue = DialogueList.Items.Count > 0;
            bool DialogueOpen = hasDialogue && !_DialogueUserCollapsed;
            DialogueRow.Height = new GridLength(DialogueOpen ? 1 : 0, GridUnitType.Star);
            DialogueChevronRotate.Angle = DialogueOpen ? 0 : 180;
            _DialogueExpanded = DialogueOpen;
        }

        private void OwnerMainWindow_StateChanged(object Sender, EventArgs E)
        {
            if (_Owner.WindowState == WindowState.Minimized)
            {
                this.Hide();
            }
            else
            {
                this.Show();
                UpdateFollowPosition();
            }
        }

        private void OwnerMainWindow_Closed(object Sender, EventArgs E)
        {
            MultiWindowController.TrackingWin = null;
            this.Close();
        }

        private void RecordTracking_Closed(object Sender, EventArgs E)
        {
            _Owner.LocationChanged -= OwnerMainWindow_LocationChanged;
            _Owner.SizeChanged -= OwnerMainWindow_SizeChanged;
            _Owner.StateChanged -= OwnerMainWindow_StateChanged;
            _Owner.Closed -= OwnerMainWindow_Closed;
        }

        private void UpdateFollowPosition()
        {
            double Gap = 3;

            this.Left = _Owner.Left + _Owner.ActualWidth + Gap;
            this.Top = _Owner.Top;
            this.Height = _Owner.ActualHeight;
        }

        // ================= Sections =================

        private void NpcHeader_PreviewMouseDown(object Sender, MouseButtonEventArgs E)
        {
            ToggleSection(NpcContentHost, NpcRow, NpcChevronRotate, ref _NpcExpanded, ref _NpcUserCollapsed);
        }

        private void RelatedTextHeader_PreviewMouseDown(object Sender, MouseButtonEventArgs E)
        {
            ToggleSection(RelatedTextContentHost, RelatedTextRow, RelatedTextChevronRotate, ref _RelatedTextExpanded, ref _RelatedTextUserCollapsed);
        }

        private void DialogueHeader_PreviewMouseDown(object Sender, MouseButtonEventArgs E)
        {
            ToggleSection(DialogueContentHost, DialogueRow, DialogueChevronRotate, ref _DialogueExpanded, ref _DialogueUserCollapsed);
        }

        private void ToggleSection(Border ContentHost, RowDefinition Row, RotateTransform ChevronRotate, ref bool IsExpanded, ref bool UserCollapsed)
        {
            if (IsExpanded)
            {
                CollapseSection(Row, ChevronRotate);
            }
            else
            {
                ExpandSection(Row, ChevronRotate);
            }

            IsExpanded = !IsExpanded;
            UserCollapsed = !IsExpanded;
        }

        private void CollapseSection(RowDefinition Row, RotateTransform ChevronRotate)
        {
            Row.BeginAnimation(RowDefinition.HeightProperty, null);
            ChevronRotate.BeginAnimation(RotateTransform.AngleProperty, null);

            GridLengthAnimation HeightAnimation = new GridLengthAnimation();
            HeightAnimation.From = Row.Height;
            HeightAnimation.To = new GridLength(0, GridUnitType.Star);
            HeightAnimation.Duration = new Duration(TimeSpan.FromMilliseconds(220));
            HeightAnimation.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut };
            HeightAnimation.FillBehavior = FillBehavior.HoldEnd;

            DoubleAnimation RotateAnimation = new DoubleAnimation();
            RotateAnimation.To = 180;
            RotateAnimation.Duration = new Duration(TimeSpan.FromMilliseconds(220));
            RotateAnimation.FillBehavior = FillBehavior.HoldEnd;

            Row.BeginAnimation(RowDefinition.HeightProperty, HeightAnimation);
            ChevronRotate.BeginAnimation(RotateTransform.AngleProperty, RotateAnimation);
        }

        private void ExpandSection(RowDefinition Row, RotateTransform ChevronRotate)
        {
            Row.BeginAnimation(RowDefinition.HeightProperty, null);
            ChevronRotate.BeginAnimation(RotateTransform.AngleProperty, null);

            GridLengthAnimation HeightAnimation = new GridLengthAnimation();
            HeightAnimation.From = Row.Height;
            HeightAnimation.To = new GridLength(1, GridUnitType.Star);
            HeightAnimation.Duration = new Duration(TimeSpan.FromMilliseconds(220));
            HeightAnimation.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut };
            HeightAnimation.FillBehavior = FillBehavior.HoldEnd;

            DoubleAnimation RotateAnimation = new DoubleAnimation();
            RotateAnimation.To = 0;
            RotateAnimation.Duration = new Duration(TimeSpan.FromMilliseconds(220));
            RotateAnimation.FillBehavior = FillBehavior.HoldEnd;

            Row.BeginAnimation(RowDefinition.HeightProperty, HeightAnimation);
            ChevronRotate.BeginAnimation(RotateTransform.AngleProperty, RotateAnimation);
        }

        // ================= Data =================

        public void ClearNpc() => NpcList.ItemsSource = null;

        public void ClearRelatedText() => RelatedTextList.ItemsSource = null;

        public void ClearDialogue() => DialogueList.ItemsSource = null;

        public void ClearRecords()
        {
            ClearNpc();
            ClearRelatedText();
            ClearDialogue();
        }

        public void LoadNpcRecord(RecordItem Record, string NpcName, string Gender)
        {
            var Cards = new List<TrackingCard>();

            if (Record != null)
            {
                ModFile Mod = ModRef;
                string Text = ResolveText(Mod, Record, false);
                Cards.Add(new TrackingCard(Text)
                {
                    Label = NpcName,
                    Info = "  (" + Gender + ")"
                });
            }

            NpcList.ItemsSource = Cards;
        }

        public void LoadRelatedTextRecords(string CurrentKey, List<RecordItem> Records, CancellationToken Token)
        {
            var Cards = new List<TrackingCard>();

            if (Records != null)
            {
                foreach (var GetRecord in Records)
                {
                    if (Token.IsCancellationRequested) break;
                    Cards.Add(BuildRelatedTextCard(CurrentKey, GetRecord));
                }
            }

            ShowCards(RelatedTextList, Cards, Token);
        }

        public void LoadBookRecords(string CurrentKey, ModFile ModRef, List<RecordItem> Records, CancellationToken Token)
        {
            AutoLabName.Content = "Related Book Entries";

            var Cards = new List<TrackingCard>();

            if (Records != null)
            {
                foreach (var GetRecord in Records)
                {
                    if (Token.IsCancellationRequested) break;
                    Cards.Add(BuildRelatedTextCard(CurrentKey, GetRecord, "Linked"));
                }
            }

            ShowCards(DialogueList, Cards, Token);
        }

        public void LoadDialogueRecords(string CurrentKey, ModFile ModRef, List<ManagedDialNode> Records, CancellationToken Token)
        {
            AutoLabName.Content = "Related Dialogue Scenes";

            var Cards = new List<TrackingCard>();

            if (Records != null)
            {
                foreach (var GetNode in Records)
                {
                    if (Token.IsCancellationRequested) break;
                    var Card = BuildDialogueCard(CurrentKey, ModRef, GetNode);
                    if (Card != null)
                    {
                        Cards.Add(Card);
                    }
                }
            }

            ShowCards(DialogueList, Cards, Token);
        }

        private static string ResolveText(ModFile Mod, RecordItem Item, bool PreferTranslated)
        {
            var GetFakeGrid = Mod?.ListView?.KeyToFakeGrid(Item.UniqueKey);

            if (GetFakeGrid == null) return Item.String;

            GetFakeGrid.SyncData(Mod, out bool IsCloud);

            if (PreferTranslated && GetFakeGrid.Translated.Length > 0)
            {
                return GetFakeGrid.Translated;
            }

            return GetFakeGrid.GetSource();
        }

        private TrackingCard BuildRelatedTextCard(string CurrentKey, RecordItem Item, string Tag = "Matched")
        {
            ModFile Mod = ModRef;

            string Text = ResolveText(Mod, Item, true);

            return new TrackingCard(Text)
            {
                Label = Tag,
                Info = "  #" + Item.ParentSig + " " + Item.ChildSig + " #" + Item.UniqueKey,
                IsCurrent = CurrentKey == Item.UniqueKey,
                Track = new TrackingItem(Mod, Item.UniqueKey)
            };
        }

        private TrackingCard BuildDialogueCard(string CurrentKey, ModFile Mod, ManagedDialNode Item)
        {
            if (Item.RecordOffset == -1) return null;

            var GetRecord = Mod.EspReader.GetRecordItemByOffsets(false, Item.RecordOffset, Item.SubOffset);
            if (GetRecord == null) return null;

            string Emotion = "";
            bool IsTitle = false;

            if (Item.EmotionType != 999)
            {
                Emotion = EmotionTypeHelper.FromRaw(Item.EmotionType).ToString();
            }
            else
            if (Item.SubOffset == 0)
            {
                Emotion = "Tittle";
                IsTitle = true;
            }

            string Text = ResolveText(Mod, GetRecord, true);

            return new TrackingCard(Text)
            {
                Emotion = Emotion,
                IsTitle = IsTitle,
                Label = "Linked",
                Info = "  #" + GetRecord.ParentSig + " " + GetRecord.ChildSig + " #" + GetRecord.UniqueKey,
                IsCurrent = CurrentKey == GetRecord.UniqueKey,
                Track = new TrackingItem(Mod, GetRecord.UniqueKey)
            };
        }

        private void ShowCards(ListBox List, List<TrackingCard> Cards, CancellationToken Token)
        {
            List.ItemsSource = Cards;

            var Current = Cards.Find(Card => Card.IsCurrent);

            if (Current != null)
            {
                ScrollToCurrentCardDeferred(List, Current, Token);
            }
        }

        private void AnyCard_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is TrackingCard Card && Card.Track != null)
            {
                TrackingItem GetTrack = Card.Track;

                if (!GetTrack.ModRef.ListView.Goto(GetTrack.Key))
                {
                    GetTrack.ModRef?.Win.SelectSig("ALL", new Action(() =>
                    {
                        GetTrack.ModRef.ListView.Goto(GetTrack.Key);
                    }));
                }
            }
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            MultiWindowController.TrackingWin = null;
        }

        // ================= Scrolling =================

        private void ScrollIntoViewCentered(ScrollViewer Sv, FrameworkElement Element)
        {
            try
            {
                if (Sv == null || Element == null) return;
                if (!Element.IsDescendantOf(Sv)) return;
                if (Element.ActualHeight == 0 || Sv.ViewportHeight == 0) return;

                GeneralTransform Transform = Element.TransformToAncestor(Sv);
                Point Position = Transform.Transform(new Point(0, 0));

                double CurrentOffset = Sv.VerticalOffset;
                double ElementTop = CurrentOffset + Position.Y;

                double TargetOffset = ElementTop - (Sv.ViewportHeight - Element.ActualHeight) / 2;

                if (TargetOffset < 0) TargetOffset = 0;
                if (TargetOffset > Sv.ScrollableHeight) TargetOffset = Sv.ScrollableHeight;

                Sv.ScrollToVerticalOffset(TargetOffset);
            }
            catch
            {
            }
        }

        private static ScrollViewer FindScrollViewer(DependencyObject Root)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(Root); i++)
            {
                var Child = VisualTreeHelper.GetChild(Root, i);
                var Found = Child as ScrollViewer ?? FindScrollViewer(Child);
                if (Found != null) return Found;
            }

            return null;
        }

        private void ScrollToCurrentCardDeferred(ListBox List, TrackingCard Card, CancellationToken Token)
        {
            if (List == null || Card == null) return;
            if (Token.IsCancellationRequested) return;
            if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;

            void TryScroll()
            {
                if (Token.IsCancellationRequested) return;
                try
                {
                    List.UpdateLayout();
                    List.ScrollIntoView(Card);
                    List.UpdateLayout();

                    var Container = List.ItemContainerGenerator.ContainerFromItem(Card) as FrameworkElement;
                    ScrollIntoViewCentered(FindScrollViewer(List), Container);
                }
                catch
                {
                }
            }

            DispatcherOperation Op;
            try
            {
                Op = Dispatcher.BeginInvoke(new Action(TryScroll), DispatcherPriority.Loaded);
            }
            catch
            {
                return;
            }

            CancellationTokenRegistration Registration = default;
            Registration = Token.Register(() =>
            {
                try { Op.Abort(); } catch { }
                Registration.Dispose();
            });

            Task.Delay(240, Token).ContinueWith(T =>
            {
                if (T.IsCanceled) return;
                try
                {
                    if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
                    Dispatcher.Invoke(TryScroll);
                }
                catch
                {
                }
            }, TaskScheduler.Default);
        }

        public void MatchTransItem(string Original, uint StringKey, CancellationToken CancellationToken)
        {
            //MatchView.Dispatcher.Invoke(new Action(() =>
            //{
            //    MatchView.Children.Clear();
            //}));

            //List<string> UniqueResult = new List<string>();
            //List<string> UniqueKeys = new List<string>();

            //var MatchCloudItems = LocalDBCache.MatchLocalItem((int)TranslatorInterface.Instance.To, Original);

            //foreach (var GetMatch in MatchCloudItems)
            //{
            //    if (!UniqueResult.Contains(GetMatch.Result))
            //    {
            //        UniqueResult.Add(GetMatch.Result);
            //        if (!UniqueKeys.Contains(GetMatch.Key))
            //        {
            //            UniqueKeys.Add(GetMatch.Key);
            //            MatchView.Dispatcher.Invoke(new Action(() =>
            //            {
            //                MatchView.Children.Add(UIHelper.CreatMatchLine(
            //                  UniqueKeyHelper.RowidToOriginalKey(GetMatch.FileUniqueKey),//Get Original File Name
            //                  GetMatch.Key,
            //                  GetMatch.Result
            //                  ));
            //            }));
            //        }
            //    }
            //}

            //foreach (var GetMatch in CloudDBCache.MatchCloudItem((int)TranslatorInterface.Instance.To, Original))
            //{
            //    if (!UniqueResult.Contains(GetMatch.Result))
            //    {
            //        UniqueResult.Add(GetMatch.Result);
            //        if (!UniqueKeys.Contains(GetMatch.Key))
            //        {
            //            UniqueKeys.Add(GetMatch.Key);
            //            MatchView.Dispatcher.Invoke(new Action(() =>
            //            {
            //                MatchView.Children.Add(UIHelper.CreatMatchLine(
            //                  UniqueKeyHelper.RowidToOriginalKey(GetMatch.FileUniqueKey),//Get Original File Name
            //                  GetMatch.Key,
            //                  GetMatch.Result
            //                  ));
            //            }));
            //        }
            //    }
            //}


            //Find DL IL Strings
            //if (StringKey != 0)
            //    if (DeFine.WorkingWin.CurrentTransType == 2)
            //    {
            //        if (EspInstance.ToStringsFile != null)
            //        {
            //            if (EspInstance.ToStringsFile.Strings.ContainsKey(StringKey) == true)
            //            {
            //                string AutoFileName = "Strings";
            //                var FindItem = EspInstance.ToStringsFile.Strings[StringKey];

            //                if (FindItem.Type == StringsFileType.DL)
            //                {
            //                    AutoFileName += ".dlstrings";
            //                }
            //                else
            //                if (FindItem.Type == StringsFileType.IL)
            //                {
            //                    AutoFileName += ".ilstrings";
            //                }
            //                else
            //                {
            //                    AutoFileName += ".strings";
            //                }
            //                MatchView.Dispatcher.Invoke(new Action(() =>
            //                {
            //                    MatchView.Children.Add(UIHelper.CreatMatchLine(
            //                    FindItem.Type.ToString(),
            //                    FindItem.ID.ToString(),
            //                    FindItem.Value
            //                    ));
            //                }));
            //            }
            //        }
            //    }
        }
    }
}