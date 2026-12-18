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
    /// Data passed to the NavClicked event.
    /// </summary>
    public class NavClickEventArgs : EventArgs
    {
        public string Key { get; private set; }
        public string Title { get; private set; }

        /// <summary>True for a header, false for a normal page item.</summary>
        public bool IsHeader { get; private set; }

        /// <summary>Headers only: true when this click opened the side panel.</summary>
        public bool IsOpen { get; private set; }

        public NavClickEventArgs(string Key, string Title, bool IsHeader, bool IsOpen)
        {
            this.Key = Key;
            this.Title = Title;
            this.IsHeader = IsHeader;
            this.IsOpen = IsOpen;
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

        public FrameworkElement Icon { get; set; }
    }

    /// <summary>
    /// Special navigation entry declared in XAML. It opens a side panel to the right.
    /// The child element is the panel content and is entirely up to the host.
    /// </summary>
    [ContentProperty("Content")]
    public class LeftNavHeader
    {
        /// <summary>Unique key of the header. Title is used when empty.</summary>
        public string Key { get; set; }
        public string Title { get; set; }
        public FrameworkElement Icon { get; set; }

        /// <summary>Panel content, declared inline. x:Name and events work as usual.</summary>
        public FrameworkElement Content { get; set; }

        /// <summary>Width of the side panel. Not set = LeftNav.SubPanelWidth.</summary>
        public double PanelWidth { get; set; }

        /// <summary>True = the side panel starts open.</summary>
        public bool IsOpen { get; set; }

        public LeftNavHeader()
        {
            PanelWidth = double.NaN;
        }
    }

    /// <summary>
    /// Vertical icon navigation bar with built-in page transitions.
    /// Built in code on purpose: a UserControl with its own XAML would not allow
    /// x:Name on the header content declared by the host (error MC3093).
    /// </summary>
    public class LeftNav : UserControl
    {
        public const double NarrowWidth = 39;
        private const double ItemHeight = 42;
        private const double IndicatorWidth = 3;
        private const double LogoAreaHeight = 50;
        private const double NoLogoTopMargin = 25;
        private const double GroupGap = 8;
        private const double DefaultSubPanelWidth = 160;
        private const int ExpandDurationMs = 250;

        // Visual parts shared by items and group headers.
        private class NavRow
        {
            public string Key;
            public string Title;
            public Border Button;
            public Grid Highlight;
            public Grid Indicator;
            public FrameworkElement Icon;
            public TextBlock Text;
        }

        private class NavItem : NavRow
        {
            public FrameworkElement Page;
            public bool HasLoaded;
        }

        private class NavGroup : NavRow
        {
            public Border Host;
            public double PanelWidth;
            public Path Arrow;
            public RotateTransform ArrowRotate;
            public bool IsOpen;
        }

        private readonly List<NavItem> _Items = new List<NavItem>();
        private readonly List<NavGroup> _Groups = new List<NavGroup>();
        private readonly PageSwitcher _Switcher = new PageSwitcher();
        private NavItem _Current;
        private bool _IsExpanded;
        private bool _XamlItemsAdded;
        private double _SubPanelWidth;

        // Visual parts, created by BuildVisuals.
        private ColumnDefinition BarColumn;
        private Grid TopArea;
        private Ellipse LogoImage;
        private ImageBrush LogoBrush;
        private TextBlock HeaderBlock;
        private Grid BodyGrid;
        private StackPanel NavPanel;
        private ScrollViewer HeaderScroll;
        private StackPanel HeaderPanel;
        private Ellipse ToggleCircle;
        private Path ToggleArrow;
        private Grid SubContent;
        private Grid SubHost;
        private readonly List<LeftNavItem> _NavItems = new List<LeftNavItem>();
        private readonly List<LeftNavHeader> _Headers = new List<LeftNavHeader>();

        // Original local values of icon elements, so IconBrush = null can put them back
        private readonly Dictionary<DependencyObject, Dictionary<DependencyProperty, object>> _IconOriginals =
            new Dictionary<DependencyObject, Dictionary<DependencyProperty, object>>();

        /// <summary>Items declared in XAML.</summary>
        public List<LeftNavItem> NavItems
        {
            get { return _NavItems; }
        }

        /// <summary>Special entries declared in XAML, shown below the logo.</summary>
        public List<LeftNavHeader> Headers
        {
            get { return _Headers; }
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

        // Animated width of the side panel.
        private static readonly DependencyProperty SubWidthProperty =
            DependencyProperty.Register("SubWidth", typeof(double), typeof(LeftNav),
                new PropertyMetadata(0.0, OnNavWidthChanged));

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

        /// <summary>Default width of the side panel, for headers without PanelWidth.</summary>
        public double SubPanelWidth
        {
            get { return _SubPanelWidth; }
            set
            {
                _SubPanelWidth = value;
                AnimateSubPanel();
            }
        }

        /// <summary>Raised once when expanding or collapsing starts. Width is the target width.</summary>
        public event EventHandler<NavWidthEventArgs> ExpandChanged;

        /// <summary>
        /// Raised on every animation frame so the host can resize its container.
        /// Width includes the side panel.
        /// </summary>
        public event EventHandler<NavWidthEventArgs> NavWidthChanged;

        public bool IsExpanded
        {
            get { return _IsExpanded; }
            set { SetExpanded(value); }
        }

        /// <summary>
        /// Raised on every user click on an item or header, also when it is already selected.
        /// Calling Navigate or SetHeaderOpen from code does not raise it.
        /// </summary>
        public event EventHandler<NavClickEventArgs> NavClicked;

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
            BuildVisuals();

            ExpandedWidth = 160;
            SubPanelWidth = DefaultSubPanelWidth;
            Width = NarrowWidth;
            SetResourceReference(NavBackgroundProperty, "MenuBackgroundBrush");
            SetResourceReference(SelectedBrushProperty, "MenuSelectionBrush");

            UpdateTopArea();
            BodyGrid.SizeChanged += (s, e) => ArrangeNav();
            NavPanel.SizeChanged += (s, e) => ArrangeNav();
            HeaderPanel.SizeChanged += (s, e) => ArrangeNav();

            Loaded += LeftNav_Loaded;
        }

        private void BuildVisuals()
        {
            HorizontalAlignment = HorizontalAlignment.Left;
            ClipToBounds = true;

            var Root = new Border();
            Root.SetBinding(Border.BackgroundProperty, new Binding("NavBackground") { Source = this });
            Root.SetBinding(Border.CornerRadiusProperty, new Binding("CornerRadius") { Source = this });

            var Layout = new Grid();
            BarColumn = new ColumnDefinition { Width = new GridLength(NarrowWidth) };
            Layout.ColumnDefinitions.Add(BarColumn);
            Layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Top area: logo when narrow, text when expanded. Also drags the window.
            TopArea = new Grid { Height = LogoAreaHeight, Background = Brushes.Transparent };
            TopArea.MouseLeftButtonDown += Header_MouseLeftButtonDown;

            LogoBrush = new ImageBrush { Stretch = Stretch.UniformToFill };
            LogoImage = new Ellipse
            {
                Width = 26,
                Height = 26,
                Margin = new Thickness(6.5, 0, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                Fill = LogoBrush
            };
            RenderOptions.SetBitmapScalingMode(LogoImage, BitmapScalingMode.HighQuality);

            HeaderBlock = new TextBlock
            {
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Opacity = 0,
                Margin = new Thickness(8, 0, 8, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            HeaderBlock.SetBinding(TextBlock.TextProperty, new Binding("HeaderText") { Source = this });
            HeaderBlock.SetResourceReference(TextBlock.ForegroundProperty, "ForegroundBrush");

            TopArea.Children.Add(LogoImage);
            TopArea.Children.Add(HeaderBlock);

            // Items are centered until the headers push them down.
            BodyGrid = new Grid { ClipToBounds = true };
            Grid.SetRow(BodyGrid, 1);

            NavPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
            HeaderPanel = new StackPanel();
            HeaderScroll = new ScrollViewer
            {
                VerticalAlignment = VerticalAlignment.Top,
                Focusable = false,
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = HeaderPanel
            };

            BodyGrid.Children.Add(NavPanel);
            BodyGrid.Children.Add(HeaderScroll);

            // Expand / collapse button
            var Toggle = new Grid
            {
                Width = 39,
                Height = 39,
                Margin = new Thickness(0, 0, 0, 10),
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            Grid.SetRow(Toggle, 2);
            Toggle.MouseLeftButtonDown += Toggle_MouseLeftButtonDown;

            ToggleCircle = new Ellipse { Width = 24, Height = 24, StrokeThickness = 1.5, Opacity = 0.8 };
            ToggleCircle.SetResourceReference(Shape.StrokeProperty, "ForegroundBrush");

            ToggleArrow = new Path
            {
                Data = Geometry.Parse("M0,0 L4,4.5 L0,9"),
                StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            ToggleArrow.SetResourceReference(Shape.StrokeProperty, "ForegroundBrush");

            Toggle.Children.Add(ToggleCircle);
            Toggle.Children.Add(ToggleArrow);

            // Side panel of the headers, stretches to the right.
            var SubPanel = new Border { ClipToBounds = true };
            Grid.SetColumn(SubPanel, 1);
            Grid.SetRowSpan(SubPanel, 3);

            var Divider = new Rectangle
            {
                Width = 1,
                HorizontalAlignment = HorizontalAlignment.Left,
                Opacity = 0.1
            };
            Divider.SetResourceReference(Shape.FillProperty, "ForegroundBrush");

            SubHost = new Grid { Margin = new Thickness(1, 0, 0, 0) };
            SubContent = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
            SubContent.Children.Add(Divider);
            SubContent.Children.Add(SubHost);
            SubPanel.Child = SubContent;

            Layout.Children.Add(TopArea);
            Layout.Children.Add(BodyGrid);
            Layout.Children.Add(Toggle);
            Layout.Children.Add(SubPanel);

            Root.Child = Layout;
            Content = Root;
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

            foreach (var Header in _Headers)
            {
                string HeaderKey = string.IsNullOrEmpty(Header.Key) ? Header.Title : Header.Key;
                AddHeader(HeaderKey, Header.Title, Header.Icon, Header.Content, Header.PanelWidth);

                if (Header.IsOpen) SetHeaderOpen(HeaderKey, true);
            }

            foreach (var Item in _NavItems)
                AddNav(Item.Key, Item.Title, Item.Icon, Item.Page);
        }

        /// <summary>
        /// Adds a navigation item. The order of the calls defines the slide direction.
        /// </summary>
        /// <param name="Key">Unique key of the item.</param>
        /// <param name="Title">Text shown when expanded, and as tooltip when narrow.</param>
        /// <param name="Icon">Icon of the item. One element per item, its size is kept.</param>
        /// <param name="Page">Page displayed by this item.</param>
        public void AddNav(string Key, string Title, FrameworkElement Icon, FrameworkElement Page)
        {
            AddXamlItems();

            if (string.IsNullOrEmpty(Key)) throw new ArgumentException("Key is required.", "Key");
            if (Icon == null) throw new ArgumentNullException("Icon");
            if (Page == null) throw new ArgumentNullException("Page");
            if (FindItem(Key) != null) throw new ArgumentException("Duplicate key: " + Key, "Key");

            var Item = new NavItem { Key = Key, Title = Title, Icon = Icon, Page = Page };
            BuildRow(Item);

            // Picking a normal item closes the side panel.
            Item.Button.PreviewMouseLeftButtonDown += (s, e) =>
            {
                CloseHeader();
                Navigate(Item.Key);
                RaiseNavClicked(Item, false, false);
            };

            _Items.Add(Item);
            _Switcher.Add(Page);
            NavPanel.Children.Add(Item.Button);
            UpdateSelection();
        }

        /// <summary>
        /// Adds a special entry below the logo that opens a side panel.
        /// </summary>
        /// <param name="Content">Anything to show in the panel. LeftNav only hosts it.</param>
        /// <param name="PanelWidth">NaN = SubPanelWidth.</param>
        public void AddHeader(string Key, string Title, FrameworkElement Icon, FrameworkElement Content,
            double PanelWidth = double.NaN)
        {
            AddXamlItems();

            if (string.IsNullOrEmpty(Key)) throw new ArgumentException("Key is required.", "Key");
            if (Icon == null) throw new ArgumentNullException("Icon");
            if (FindGroup(Key) != null) throw new ArgumentException("Duplicate key: " + Key, "Key");

            var Group = new NavGroup { Key = Key, Title = Title, Icon = Icon, PanelWidth = PanelWidth };
            BuildRow(Group);

            // ">" closed, turned to "<" when open. Clipped away while the bar is narrow.
            Group.ArrowRotate = new RotateTransform(0);
            Group.Arrow = new Path
            {
                Data = Geometry.Parse("M0,0 L3.5,3.5 L0,7"),
                StrokeThickness = 1.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0),
                Opacity = 0.7,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = Group.ArrowRotate
            };
            ApplyTextBrush(Group.Arrow, Shape.StrokeProperty);
            Grid.SetColumn(Group.Arrow, 1);
            ((Grid)Group.Button.Child).Children.Add(Group.Arrow);
            Group.Text.Margin = new Thickness(4, 0, 22, 0);

            Group.Host = new Border { Visibility = Visibility.Collapsed };
            if (Content != null)
            {
                Detach(Content);
                Content.Visibility = Visibility.Visible;
                Group.Host.Child = Content;
            }

            Group.Button.PreviewMouseLeftButtonDown += (s, e) =>
            {
                SetGroupOpen(Group, !Group.IsOpen);
                RaiseNavClicked(Group, true, Group.IsOpen);
            };

            _Groups.Add(Group);
            HeaderPanel.Children.Add(Group.Button);
            SubHost.Children.Add(Group.Host);
            UpdateSelection();
        }

        // An element declared elsewhere in the window has to leave its parent first.
        private static void Detach(FrameworkElement Element)
        {
            var Parent = Element.Parent;
            if (Parent == null) return;

            if (Parent is Panel)
                ((Panel)Parent).Children.Remove(Element);
            else if (Parent is Decorator)
                ((Decorator)Parent).Child = null;
            else if (Parent is ContentControl)
                ((ContentControl)Parent).Content = null;
            else
                throw new InvalidOperationException("Panel content cannot be moved out of " + Parent.GetType().Name);
        }

        /// <summary>Opens or closes the side panel of a header.</summary>
        public void SetHeaderOpen(string HeaderKey, bool Open)
        {
            AddXamlItems();

            var Group = FindGroup(HeaderKey);
            if (Group != null) SetGroupOpen(Group, Open);
        }

        // Builds highlight, indicator, icon column and title of one row.
        private void BuildRow(NavRow Row)
        {
            Row.Highlight = new Grid { Visibility = Visibility.Hidden };
            Row.Highlight.SetBinding(Panel.BackgroundProperty, new Binding("SelectedBrush") { Source = this });
            Row.Highlight.SetBinding(OpacityProperty, new Binding("SelectedOpacity") { Source = this });

            Row.Indicator = new Grid
            {
                Width = IndicatorWidth,
                Height = 20,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Hidden
            };
            Row.Indicator.SetResourceReference(Panel.BackgroundProperty, "ForegroundBrush");

            var Icon = Row.Icon;
            Icon.HorizontalAlignment = HorizontalAlignment.Center;
            Icon.VerticalAlignment = VerticalAlignment.Center;
            Icon.Opacity = UnselectedOpacity;

            // Visual children may not exist yet, so apply again once the icon is loaded
            ApplyIconBrush(Icon);
            Icon.Loaded += (s, e) => ApplyIconBrush(Icon);

            Row.Text = new TextBlock
            {
                Text = Row.Title,
                FontSize = 13,
                Margin = new Thickness(4, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            ApplyTextBrush(Row.Text, TextBlock.ForegroundProperty);

            // Fixed icon column, so icons do not move while expanding.
            var Root = new Grid();
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(NarrowWidth) });
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Grid.SetColumnSpan(Row.Highlight, 2);
            Grid.SetColumnSpan(Row.Indicator, 2);
            Grid.SetColumn(Row.Text, 1);

            Root.Children.Add(Row.Highlight);
            Root.Children.Add(Row.Indicator);
            Root.Children.Add(Icon);
            Root.Children.Add(Row.Text);

            Row.Button = new Border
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
                ToolTip = IsExpanded ? null : Row.Title,
                ClipToBounds = true,
                Child = Root
            };
            Row.Button.SetResourceReference(StyleProperty, "MenuBlockStyle");
        }

        // Only one side panel is open at a time.
        private void SetGroupOpen(NavGroup Group, bool Open)
        {
            if (Group.IsOpen == Open) return;

            if (Open)
            {
                foreach (var Other in _Groups)
                {
                    SetArrow(Other, false);
                    Other.Host.Visibility = Visibility.Collapsed;
                }
                Group.Host.Visibility = Visibility.Visible;
            }

            // The content stays visible while closing, the panel clips it.
            SetArrow(Group, Open);
            AnimateSubPanel();
            UpdateSelection();
        }

        private void SetArrow(NavGroup Group, bool Open)
        {
            if (Group.IsOpen == Open) return;
            Group.IsOpen = Open;
            Group.ArrowRotate.BeginAnimation(RotateTransform.AngleProperty, CreateEase(Open ? 180 : 0));
        }

        /// <summary>Closes the side panel.</summary>
        public void CloseHeader()
        {
            var Group = _Groups.Find(Item => Item.IsOpen);
            if (Group != null) SetGroupOpen(Group, false);
        }

        private void AnimateSubPanel()
        {
            var Group = _Groups.Find(Item => Item.IsOpen);
            double Target = 0;

            if (Group != null)
            {
                Target = double.IsNaN(Group.PanelWidth) ? SubPanelWidth : Group.PanelWidth;

                // The content keeps its full width, so it does not reflow while stretching.
                SubContent.Width = Target;
            }

            BeginAnimation(SubWidthProperty, CreateEase(Target));
        }

        // Same motion for the bar width, side panel and arrow.
        private static DoubleAnimation CreateEase(double Target)
        {
            return new DoubleAnimation(Target, TimeSpan.FromMilliseconds(ExpandDurationMs))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
        }

        // Top level items stay centered in the control until the headers push them down.
        // When space runs out, the header area scrolls with the mouse wheel.
        private void ArrangeNav()
        {
            double Body = BodyGrid.ActualHeight;
            if (Body <= 0) return;

            double NavHeight = NavPanel.ActualHeight;
            double GroupBottom = 0;

            if (_Groups.Count > 0)
            {
                double Limit = Math.Max(ItemHeight, Body - NavHeight - GroupGap);
                HeaderScroll.MaxHeight = Limit;
                GroupBottom = Math.Min(HeaderPanel.ActualHeight, Limit) + GroupGap;
            }

            double Centered = (ActualHeight - NavHeight) / 2 - TopArea.ActualHeight;
            var Margin = new Thickness(0, Math.Max(GroupBottom, Math.Max(0, Centered)), 0, 0);

            if (NavPanel.Margin != Margin) NavPanel.Margin = Margin;
        }

        // Without a logo the groups take its place, 25px from the top.
        private void UpdateTopArea()
        {
            TopArea.Height = Logo == null ? NoLogoTopMargin : LogoAreaHeight;
        }

        private static void OnLogoChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            var Nav = (LeftNav)Sender;
            Nav.LogoBrush.ImageSource = (ImageSource)E.NewValue;
            Nav.UpdateTopArea();
        }

        private IEnumerable<NavRow> AllRows()
        {
            foreach (var Group in _Groups)
                yield return Group;

            foreach (var Item in _Items)
                yield return Item;
        }

        private static void OnIconBrushChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            var Nav = (LeftNav)Sender;

            // Restore first, so the original values are captured fresh for the new brush
            Nav.RestoreIconBrush();
            foreach (var Row in Nav.AllRows())
                Nav.ApplyIconBrush(Row.Icon);
        }

        private void ApplyTextBrush(FrameworkElement Element, DependencyProperty Property)
        {
            if (IconTextBrush == null)
                Element.SetResourceReference(Property, "ForegroundBrush");
            else
                Element.SetValue(Property, IconTextBrush);
        }

        private static void OnIconTextBrushChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            var Nav = (LeftNav)Sender;

            foreach (var Row in Nav.AllRows())
                Nav.ApplyTextBrush(Row.Text, TextBlock.ForegroundProperty);

            foreach (var Group in Nav._Groups)
                Nav.ApplyTextBrush(Group.Arrow, Shape.StrokeProperty);
        }

        private static void OnToggleBrushChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            var Nav = (LeftNav)Sender;
            Brush Value = (Brush)E.NewValue;

            foreach (Shape Element in new Shape[] { Nav.ToggleCircle, Nav.ToggleArrow })
            {
                if (Value == null)
                    Element.SetResourceReference(Shape.StrokeProperty, "ForegroundBrush");
                else
                    Element.Stroke = Value;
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

            foreach (var Row in AllRows())
                Row.Button.ToolTip = Expanded ? null : Row.Title;

            // Cross-fade between logo and header text.
            var FadeDuration = TimeSpan.FromMilliseconds(ExpandDurationMs);
            LogoImage.BeginAnimation(OpacityProperty, new DoubleAnimation(Expanded ? 0 : 1, FadeDuration));
            HeaderBlock.BeginAnimation(OpacityProperty, new DoubleAnimation(Expanded ? 1 : 0, FadeDuration));

            double Target = Expanded ? ExpandedWidth : NarrowWidth;

            var Handler = ExpandChanged;
            if (Handler != null)
                Handler(this, new NavWidthEventArgs(Expanded, Target + (double)GetValue(SubWidthProperty)));

            BeginAnimation(NavWidthProperty, CreateEase(Target));
        }

        private static void OnNavWidthChanged(DependencyObject Sender, DependencyPropertyChangedEventArgs E)
        {
            var Nav = (LeftNav)Sender;
            double BarWidth = (double)Nav.GetValue(NavWidthProperty);

            Nav.BarColumn.Width = new GridLength(BarWidth);
            Nav.Width = BarWidth + (double)Nav.GetValue(SubWidthProperty);

            var Handler = Nav.NavWidthChanged;
            if (Handler != null)
                Handler(Nav, new NavWidthEventArgs(Nav.IsExpanded, Nav.Width));
        }

        /// <summary>
        /// Selects an item and switches to its page. The side panel is left as it is,
        /// so controls inside the panel can call this.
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

        private NavGroup FindGroup(string Key)
        {
            return _Groups.Find(Group => Group.Key == Key);
        }

        private void UpdateSelection()
        {
            foreach (var Item in _Items)
            {
                bool Selected = Item == _Current;
                SetRowState(Item, Selected, Selected);
            }

            // Headers are special entries: no highlight and no indicator.
            foreach (var Group in _Groups)
                SetRowState(Group, false, Group.IsOpen);
        }

        private void SetRowState(NavRow Row, bool Marked, bool Bright)
        {
            Row.Highlight.Visibility = Marked ? Visibility.Visible : Visibility.Hidden;
            Row.Indicator.Visibility = Marked ? Visibility.Visible : Visibility.Hidden;
            Row.Icon.Opacity = Bright ? 1.0 : UnselectedOpacity;
        }

        private void RaiseNavClicked(NavRow Row, bool IsHeader, bool IsOpen)
        {
            var Handler = NavClicked;
            if (Handler != null)
                Handler(this, new NavClickEventArgs(Row.Key, Row.Title, IsHeader, IsOpen));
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