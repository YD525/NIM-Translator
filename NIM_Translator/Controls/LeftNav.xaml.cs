using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace NIM.Controls
{
    /// <summary>
    /// Data passed to the PageLoaded event.
    /// </summary>
    public class NavPageEventArgs : EventArgs
    {
        public string Key { get; private set; }
        public FrameworkElement Page { get; private set; }

        /// <summary>True only the first time this navigation item finishes loading.</summary>
        public bool IsFirstLoad { get; private set; }

        public NavPageEventArgs(string Key, FrameworkElement Page, bool IsFirstLoad)
        {
            this.Key = Key;
            this.Page = Page;
            this.IsFirstLoad = IsFirstLoad;
        }
    }

    /// <summary>
    /// Data passed to the ExpandChanged and NavWidthChanged events.
    /// </summary>
    public class NavWidthEventArgs : EventArgs
    {
        public bool IsExpanded { get; private set; }

        /// <summary>Target width for ExpandChanged, current animated width for NavWidthChanged.</summary>
        public double Width { get; private set; }

        public NavWidthEventArgs(bool IsExpanded, double Width)
        {
            this.IsExpanded = IsExpanded;
            this.Width = Width;
        }
    }

    /// <summary>
    /// Navigation item declared in XAML. The child element is the icon.
    /// </summary>
    [ContentProperty("Icon")]
    public class LeftNavItem
    {
        public string Key { get; set; }
        public string Title { get; set; }

        /// <summary>Page to show, e.g. Page="{x:Reference MainPage}".</summary>
        public FrameworkElement Page { get; set; }

        public Viewbox Icon { get; set; }
    }

    /// <summary>
    /// Vertical icon navigation bar with built-in page transitions.
    /// </summary>
    public partial class LeftNav : UserControl
    {
        public const double NarrowWidth = 39;
        private const double ItemHeight = 42;
        private const double IndicatorWidth = 3;
        private const int ExpandDurationMs = 250;

        private class NavItem
        {
            public string Key;
            public string Title;
            public Border Button;
            public FrameworkElement Page;
            public Grid Highlight;
            public Grid Indicator;
            public Viewbox Icon;
            public bool HasLoaded;
        }

        private readonly List<NavItem> _Items = new List<NavItem>();
        private readonly PageSwitcher _Switcher = new PageSwitcher();
        private NavItem _Current;
        private bool _IsExpanded;
        private bool _XamlItemsAdded;
        private readonly List<LeftNavItem> _NavItems = new List<LeftNavItem>();

        // Original local values of icon elements, so IconBrush = null can put them back
        private readonly Dictionary<DependencyObject, Dictionary<DependencyProperty, object>> _IconOriginals =
            new Dictionary<DependencyObject, Dictionary<DependencyProperty, object>>();

        /// <summary>Items declared in XAML.</summary>
        public List<LeftNavItem> NavItems
        {
            get { return _NavItems; }
        }

        public static readonly DependencyProperty NavBackgroundProperty =
            DependencyProperty.Register("NavBackground", typeof(Brush), typeof(LeftNav));

        public static readonly DependencyProperty SelectedBrushProperty =
            DependencyProperty.Register("SelectedBrush", typeof(Brush), typeof(LeftNav));

        public static readonly DependencyProperty SelectedOpacityProperty =
            DependencyProperty.Register("SelectedOpacity", typeof(double), typeof(LeftNav), new PropertyMetadata(0.2));

        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register("CornerRadius", typeof(CornerRadius), typeof(LeftNav),
                new PropertyMetadata(new CornerRadius(9, 0, 0, 9)));

        public static readonly DependencyProperty LogoProperty =
            DependencyProperty.Register("Logo", typeof(ImageSource), typeof(LeftNav),
                new PropertyMetadata(null, OnLogoChanged));

        public static readonly DependencyProperty HeaderTextProperty =
            DependencyProperty.Register("HeaderText", typeof(string), typeof(LeftNav), new PropertyMetadata(string.Empty));

        public static readonly DependencyProperty UnselectedOpacityProperty =
            DependencyProperty.Register("UnselectedOpacity", typeof(double), typeof(LeftNav),
                new PropertyMetadata(0.6, OnUnselectedOpacityChanged));

        public static readonly DependencyProperty IconBrushProperty =
            DependencyProperty.Register("IconBrush", typeof(Brush), typeof(LeftNav),
                new PropertyMetadata(null, OnIconBrushChanged));

        public static readonly DependencyProperty IconTextBrushProperty =
            DependencyProperty.Register("IconTextBrush", typeof(Brush), typeof(LeftNav),
                new PropertyMetadata(null, OnIconTextBrushChanged));

        public static readonly DependencyProperty ToggleBrushProperty =
            DependencyProperty.Register("ToggleBrush", typeof(Brush), typeof(LeftNav),
                new PropertyMetadata(null, OnToggleBrushChanged));

        // Animated width of the control.
        private static readonly DependencyProperty NavWidthProperty =
            DependencyProperty.Register("NavWidth", typeof(double), typeof(LeftNav),
                new PropertyMetadata(NarrowWidth, OnNavWidthChanged));

        /// <summary>Background of the navigation bar. Defaults to MenuBackgroundBrush.</summary>
        public Brush NavBackground
        {
            get { return (Brush)GetValue(NavBackgroundProperty); }
            set { SetValue(NavBackgroundProperty, value); }
        }

        /// <summary>Background of the selected item. Defaults to MenuSelectionBrush.</summary>
        public Brush SelectedBrush
        {
            get { return (Brush)GetValue(SelectedBrushProperty); }
            set { SetValue(SelectedBrushProperty, value); }
        }

        /// <summary>Opacity of the selected background. Use 1 to show the exact color.</summary>
        public double SelectedOpacity
        {
            get { return (double)GetValue(SelectedOpacityProperty); }
            set { SetValue(SelectedOpacityProperty, value); }
        }

        /// <summary>Corner radius of the navigation bar, to match the window shape.</summary>
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>Logo bitmap shown at the top in narrow mode.</summary>
        public ImageSource Logo
        {
            get { return (ImageSource)GetValue(LogoProperty); }
            set { SetValue(LogoProperty, value); }
        }

        /// <summary>Text shown at the top in expanded mode.</summary>
        public string HeaderText
        {
            get { return (string)GetValue(HeaderTextProperty); }
            set { SetValue(HeaderTextProperty, value); }
        }

        /// <summary>Icon opacity of items that are not selected (0 - 1). Default 0.6.</summary>
        public double UnselectedOpacity
        {
            get { return (double)GetValue(UnselectedOpacityProperty); }
            set { SetValue(UnselectedOpacityProperty, value); }
        }

        /// <summary>
        /// Color of all item icons (Path Fill/Stroke, or Foreground of icon controls).
        /// Null (default) leaves every icon with its own color untouched.
        /// </summary>
        public Brush IconBrush
        {
            get { return (Brush)GetValue(IconBrushProperty); }
            set { SetValue(IconBrushProperty, value); }
        }

        /// <summary>Color of the title text of all items. Null restores ForegroundBrush.</summary>
        public Brush IconTextBrush
        {
            get { return (Brush)GetValue(IconTextBrushProperty); }
            set { SetValue(IconTextBrushProperty, value); }
        }

        /// <summary>Color of the expand / collapse button. Null restores ForegroundBrush.</summary>
        public Brush ToggleBrush
        {
            get { return (Brush)GetValue(ToggleBrushProperty); }
            set { SetValue(ToggleBrushProperty, value); }
        }

        /// <summary>Width of the expanded navigation bar.</summary>
        public double ExpandedWidth { get; set; }

        /// <summary>Raised once when expanding or collapsing starts. Width is the target width.</summary>
        public event EventHandler<NavWidthEventArgs> ExpandChanged;

        /// <summary>Raised on every animation frame so the host can resize its container.</summary>
        public event EventHandler<NavWidthEventArgs> NavWidthChanged;

        public bool IsExpanded
        {
            get { return _IsExpanded; }
            set { SetExpanded(value); }
        }

        /// <summary>Raised after the page transition has finished.</summary>
        public event EventHandler<NavPageEventArgs> PageLoaded;

        /// <summary>Key of the selected item, or null when nothing is selected.</summary>
        public string CurrentKey
        {
            get { return _Current == null ? null : _Current.Key; }
        }

        /// <summary>False = slide vertically (default), true = slide horizontally.</summary>
        public bool IsHorizontal
        {
            get { return _Switcher.IsHorizontal; }
            set { _Switcher.IsHorizontal = value; }
        }

        public LeftNav()
        {
            InitializeComponent();

            ExpandedWidth = 160;
            Width = NarrowWidth;
            SetResourceReference(NavBackgroundProperty, "MenuBackgroundBrush");
            SetResourceReference(SelectedBrushProperty, "MenuSelectionBrush");

            Loaded += LeftNav_Loaded;
        }

        private void LeftNav_Loaded(object Sender, RoutedEventArgs E)
        {
            AddXamlItems();

            // Select the first item when nothing has been selected yet.
            if (_Current == null && _Items.Count > 0)
                Navigate(_Items[0].Key);
        }

        // Delayed until first use, so x:Reference to the pages is already resolved.
        private void AddXamlItems()
        {
            if (_XamlItemsAdded) return;
            _XamlItemsAdded = true;

            foreach (var Item in _NavItems)
                AddNav(Item.Key, Item.Title, Item.Icon, Item.Page);
        }

        /// <summary>
        /// Adds a navigation item. The order of the calls defines the slide direction.
        /// </summary>
        /// <param name="Key">Unique key of the item.</param>
        /// <param name="Title">Text shown when expanded, and as tooltip when narrow.</param>
        /// <param name="Icon">Icon of the item. One Viewbox per item, its size is kept.</param>
        /// <param name="Page">Page displayed by this item.</param>
        public void AddNav(string Key, string Title, Viewbox Icon, FrameworkElement Page)
        {
            AddXamlItems();

            if (string.IsNullOrEmpty(Key)) throw new ArgumentException("Key is required.", "Key");
            if (Icon == null) throw new ArgumentNullException("Icon");
            if (Page == null) throw new ArgumentNullException("Page");
            if (FindItem(Key) != null) throw new ArgumentException("Duplicate key: " + Key, "Key");

            var Highlight = new Grid { Visibility = Visibility.Hidden };
            Highlight.SetBinding(Panel.BackgroundProperty, new Binding("SelectedBrush") { Source = this });
            Highlight.SetBinding(OpacityProperty, new Binding("SelectedOpacity") { Source = this });

            var Indicator = new Grid
            {
                Width = IndicatorWidth,
                Height = 20,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Hidden
            };
            Indicator.SetResourceReference(Panel.BackgroundProperty, "ForegroundBrush");

            Icon.HorizontalAlignment = HorizontalAlignment.Center;
            Icon.VerticalAlignment = VerticalAlignment.Center;
            Icon.Opacity = UnselectedOpacity;

            // Visual children may not exist yet, so apply again once the icon is loaded
            ApplyIconBrush(Icon);
            Icon.Loaded += (s, e) => ApplyIconBrush(Icon);

            var Text = new TextBlock
            {
                Text = Title,
                FontSize = 13,
                Margin = new Thickness(4, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Text.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundBrush");

            // Fixed icon column, so icons do not move while expanding.
            var Root = new Grid();
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(NarrowWidth) });
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Grid.SetColumnSpan(Highlight, 2);
            Grid.SetColumnSpan(Indicator, 2);
            Grid.SetColumn(Text, 1);

            Root.Children.Add(Highlight);
            Root.Children.Add(Indicator);
            Root.Children.Add(Icon);
            Root.Children.Add(Text);

            var Button = new Border
            {
                // Local values override MenuBlockStyle, so the item always fills the bar.
                Width = double.NaN,
                Height = ItemHeight,
                Margin = new Thickness(0),
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(0),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = IsExpanded ? null : Title,
                ClipToBounds = true,
                Child = Root
            };
            Button.SetResourceReference(StyleProperty, "MenuBlockStyle");

            var Item = new NavItem
            {
                Key = Key,
                Title = Title,
                Button = Button,
                Page = Page,
                Highlight = Highlight,
                Indicator = Indicator,
                Icon = Icon
            };

            Button.PreviewMouseLeftButtonDown += (s, e) => Navigate(Item.Key);

            _Items.Add(Item);
            _Switcher.Add(Page);
            NavPanel.Children.Add(Button);
        }

        private static void OnLogoChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            ((LeftNav)Sender).LogoBrush.ImageSource = (ImageSource)E.NewValue;
        }

        private static void OnIconBrushChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            var Nav = (LeftNav)Sender;

            // Restore first, so the original values are captured fresh for the new brush
            Nav.RestoreIconBrush();
            foreach (var Item in Nav._Items)
                Nav.ApplyIconBrush(Item.Icon);
        }

        private static void OnIconTextBrushChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            var Nav = (LeftNav)Sender;
            Brush Value = (Brush)E.NewValue;

            foreach (var Item in Nav._Items)
            {
                var Root = Item.Button.Child as Grid;
                if (Root == null) continue;

                foreach (var Child in Root.Children)
                {
                    var Text = Child as TextBlock;
                    if (Text == null) continue;

                    if (Value == null)
                        Text.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundBrush");
                    else
                        Text.SetValue(TextBlock.ForegroundProperty, Value);
                }
            }
        }

        private static void OnToggleBrushChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            var Nav = (LeftNav)Sender;
            Brush Value = (Brush)E.NewValue;

            var Border = Nav.Content as Border;
            if (Border == null) return;

            var Content = Border.Child as Grid;
            if (Content == null) return;

            foreach (var Child in Content.Children)
            {
                var Toggle = Child as Grid;
                if (Toggle == null || Toggle.VerticalAlignment != VerticalAlignment.Bottom) continue;

                foreach (var Element in Toggle.Children)
                {
                    var Shape = Element as Shape;
                    if (Shape == null) continue;

                    if (Value == null)
                        Shape.SetResourceReference(Shape.StrokeProperty, "ForegroundBrush");
                    else
                        Shape.SetValue(Shape.StrokeProperty, Value);
                }
            }
        }

        private void ApplyIconBrush(DependencyObject Node)
        {
            Brush Value = IconBrush;
            if (Value == null || Node == null) return;

            OverrideIconColor(Node, Value);

            if (Node is Visual && VisualTreeHelper.GetChildrenCount(Node) > 0)
            {
                int Count = VisualTreeHelper.GetChildrenCount(Node);
                for (int Index = 0; Index < Count; Index++)
                    ApplyIconBrush(VisualTreeHelper.GetChild(Node, Index));
            }
            else
            {
                foreach (object Child in LogicalTreeHelper.GetChildren(Node))
                {
                    var ChildObject = Child as DependencyObject;
                    if (ChildObject != null) ApplyIconBrush(ChildObject);
                }
            }
        }

        private void OverrideIconColor(DependencyObject Node, Brush Value)
        {
            var Shape = Node as Shape;
            if (Shape != null)
            {
                bool HasFill = Shape.Fill != null;
                bool HasStroke = Shape.Stroke != null;

                // Outline-only paths keep an empty fill
                if (HasFill || !HasStroke) SetIconProperty(Shape, Shape.FillProperty, Value);
                if (HasStroke) SetIconProperty(Shape, Shape.StrokeProperty, Value);
            }
            else if (Node is Control)
                SetIconProperty(Node, Control.ForegroundProperty, Value);
            else if (Node is TextBlock)
                SetIconProperty(Node, TextBlock.ForegroundProperty, Value);
        }

        private void SetIconProperty(DependencyObject Node, DependencyProperty Property, Brush Value)
        {
            Dictionary<DependencyProperty, object> Saved;
            if (!_IconOriginals.TryGetValue(Node, out Saved))
            {
                Saved = new Dictionary<DependencyProperty, object>();
                _IconOriginals[Node] = Saved;
            }

            if (!Saved.ContainsKey(Property))
                Saved[Property] = Node.ReadLocalValue(Property);

            Node.SetValue(Property, Value);
        }

        private void RestoreIconBrush()
        {
            foreach (var Entry in _IconOriginals)
            {
                foreach (var Saved in Entry.Value)
                {
                    try
                    {
                        if (Saved.Value == DependencyProperty.UnsetValue)
                            Entry.Key.ClearValue(Saved.Key);
                        else
                            Entry.Key.SetValue(Saved.Key, Saved.Value);
                    }
                    catch
                    {
                        // Binding-like originals cannot always be set back as values
                        Entry.Key.ClearValue(Saved.Key);
                    }
                }
            }
            _IconOriginals.Clear();
        }

        private static void OnUnselectedOpacityChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            ((LeftNav)Sender).UpdateSelection();
        }

        private void Header_MouseLeftButtonDown(object Sender, MouseButtonEventArgs E)
        {
            var Host = Window.GetWindow(this);
            if (Host != null && E.ButtonState == MouseButtonState.Pressed)
                Host.DragMove();
        }

        private void Toggle_MouseLeftButtonDown(object Sender, MouseButtonEventArgs E)
        {
            IsExpanded = !IsExpanded;
            E.Handled = true;
        }

        private void SetExpanded(bool Expanded)
        {
            if (_IsExpanded == Expanded) return;
            _IsExpanded = Expanded;

            // ">" expands, "<" collapses.
            ToggleArrow.Data = Geometry.Parse(Expanded ? "M4,0 L0,4.5 L4,9" : "M0,0 L4,4.5 L0,9");

            foreach (var Item in _Items)
                Item.Button.ToolTip = Expanded ? null : Item.Title;

            // Cross-fade between logo and header text.
            var FadeDuration = TimeSpan.FromMilliseconds(ExpandDurationMs);
            LogoImage.BeginAnimation(OpacityProperty, new DoubleAnimation(Expanded ? 0 : 1, FadeDuration));
            HeaderBlock.BeginAnimation(OpacityProperty, new DoubleAnimation(Expanded ? 1 : 0, FadeDuration));

            double Target = Expanded ? ExpandedWidth : NarrowWidth;

            var Handler = ExpandChanged;
            if (Handler != null)
                Handler(this, new NavWidthEventArgs(Expanded, Target));

            var Anim = new DoubleAnimation(Target, TimeSpan.FromMilliseconds(ExpandDurationMs))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            BeginAnimation(NavWidthProperty, Anim);
        }

        private static void OnNavWidthChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            var Nav = (LeftNav)Sender;
            double Value = (double)E.NewValue;
            Nav.Width = Value;

            var Handler = Nav.NavWidthChanged;
            if (Handler != null)
                Handler(Nav, new NavWidthEventArgs(Nav.IsExpanded, Value));
        }

        /// <summary>
        /// Selects an item and switches to its page.
        /// </summary>
        public void Navigate(string Key)
        {
            AddXamlItems();

            var Item = FindItem(Key);
            if (Item == null || Item == _Current) return;

            _Current = Item;
            UpdateSelection();

            _Switcher.SwitchTo(Item.Page, () => RaisePageLoaded(Item));
        }

        private NavItem FindItem(string Key)
        {
            return _Items.Find(Item => Item.Key == Key);
        }

        private void UpdateSelection()
        {
            foreach (var Item in _Items)
            {
                bool Selected = Item == _Current;
                Item.Highlight.Visibility = Selected ? Visibility.Visible : Visibility.Hidden;
                Item.Indicator.Visibility = Selected ? Visibility.Visible : Visibility.Hidden;
                Item.Icon.Opacity = Selected ? 1.0 : UnselectedOpacity;
            }
        }

        private void RaisePageLoaded(NavItem Item)
        {
            bool IsFirstLoad = !Item.HasLoaded;
            Item.HasLoaded = true;

            var Handler = PageLoaded;
            if (Handler != null)
                Handler(this, new NavPageEventArgs(Item.Key, Item.Page, IsFirstLoad));
        }
    }

    /// <summary>
    /// Slide / fade transition between pages. Used by LeftNav, and reusable for other page groups.
    /// </summary>
    public class PageSwitcher
    {
        private const double EdgeBuffer = 70.0;
        private const int SlideDurationMs = 350;
        private const int FadeDurationMs = 2000;

        private readonly List<FrameworkElement> _Pages = new List<FrameworkElement>();
        private FrameworkElement _CurrentPage;
        private int _Version;

        public bool IsHorizontal { get; set; }
        public bool Playing { get; private set; }

        /// <summary>Registers a page. It stays collapsed until switched to.</summary>
        public void Add(FrameworkElement Page)
        {
            if (_Pages.Contains(Page)) return;

            _Pages.Add(Page);
            Page.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// Switches to a registered page. Completed is skipped if another switch interrupts this one.
        /// </summary>
        public void SwitchTo(FrameworkElement NewPage, Action Completed = null)
        {
            int NewIndex = _Pages.IndexOf(NewPage);
            if (NewIndex < 0) return;

            // Another item may share the same page: nothing to animate.
            if (NewPage == _CurrentPage)
            {
                if (!Playing && Completed != null) Completed();
                return;
            }

            var OldPage = _CurrentPage;
            _CurrentPage = NewPage;
            int Version = ++_Version;

            ResetPages();
            NewPage.Visibility = Visibility.Visible;
            Playing = true;

            // First page: fade in.
            if (OldPage == null)
            {
                var Fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(FadeDurationMs));
                Fade.Completed += (s, e) => Finish(Version, Completed);
                NewPage.BeginAnimation(UIElement.OpacityProperty, Fade);
                return;
            }

            OldPage.Visibility = Visibility.Visible;

            bool Forward = NewIndex > _Pages.IndexOf(OldPage);
            double Distance = GetDistance(NewPage);
            var Property = IsHorizontal ? TranslateTransform.XProperty : TranslateTransform.YProperty;
            var Ease = new CubicEase { EasingMode = EasingMode.EaseInOut };
            var Duration = TimeSpan.FromMilliseconds(SlideDurationMs);

            var OldAnim = new DoubleAnimation(0, Forward ? -Distance : Distance, Duration) { EasingFunction = Ease };
            var NewAnim = new DoubleAnimation(Forward ? Distance : -Distance, 0, Duration) { EasingFunction = Ease };

            NewAnim.Completed += (s, e) => Finish(Version, Completed);

            GetTransform(OldPage).BeginAnimation(Property, OldAnim);
            GetTransform(NewPage).BeginAnimation(Property, NewAnim);
        }

        private void Finish(int Version, Action Completed)
        {
            // Ignore callbacks from an interrupted transition.
            if (Version != _Version) return;

            ResetPages();
            _CurrentPage.Visibility = Visibility.Visible;
            Playing = false;

            if (Completed != null) Completed();
        }

        // Stops all animations and collapses every page.
        private void ResetPages()
        {
            foreach (var Page in _Pages)
            {
                Page.BeginAnimation(UIElement.OpacityProperty, null);
                Page.Opacity = 1;
                Page.Visibility = Visibility.Collapsed;

                var Transform = GetTransform(Page);
                Transform.BeginAnimation(TranslateTransform.XProperty, null);
                Transform.BeginAnimation(TranslateTransform.YProperty, null);
                Transform.X = 0;
                Transform.Y = 0;
            }
        }

        private double GetDistance(FrameworkElement Page)
        {
            FrameworkElement Area = Window.GetWindow(Page) ?? Page;
            return (IsHorizontal ? Area.ActualWidth : Area.ActualHeight) + EdgeBuffer;
        }

        private static TranslateTransform GetTransform(FrameworkElement Page)
        {
            var Transform = Page.RenderTransform as TranslateTransform;
            if (Transform == null || Transform.IsFrozen)
            {
                Transform = new TranslateTransform();
                Page.RenderTransform = Transform;
            }
            return Transform;
        }
    }
}