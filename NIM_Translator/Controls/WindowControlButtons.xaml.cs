using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace NIM.Controls
{
    [ContentProperty("Icon")]
    public class WindowButtonItem
    {
        public string Key { get; set; }
        public FrameworkElement Icon { get; set; }
    }

    public partial class WindowControlButtons : UserControl
    {
        private const double ButtonWidth = 42;
        private const double ButtonHeight = 32;
        private static readonly Duration Fast = new Duration(TimeSpan.FromMilliseconds(140));
        private static readonly Color DefaultHover = Color.FromArgb(0x26, 255, 255, 255);

        private class ControlItem
        {
            public string Key;
            public Border Button;
            public FrameworkElement Icon;
            public SolidColorBrush Fill;
            public bool Pressed;
        }

        private readonly List<ControlItem> _Items = new List<ControlItem>();
        private readonly List<WindowButtonItem> _ButtonItems = new List<WindowButtonItem>();
        private bool _XamlItemsAdded;

        public List<WindowButtonItem> ButtonItems { get { return _ButtonItems; } }

        public static readonly DependencyProperty ButtonBackgroundProperty =
            DependencyProperty.Register("ButtonBackground", typeof(Brush), typeof(WindowControlButtons),
                new PropertyMetadata(Brushes.Transparent));

        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register("CornerRadius", typeof(CornerRadius), typeof(WindowControlButtons),
                new PropertyMetadata(new CornerRadius(0), OnCornerChanged));

        public static readonly DependencyProperty IconBrushProperty =
            DependencyProperty.Register("IconBrush", typeof(Brush), typeof(WindowControlButtons),
                new PropertyMetadata(null, OnIconBrushChanged));

        public static readonly DependencyProperty HoverIconBrushProperty =
            DependencyProperty.Register("HoverIconBrush", typeof(Brush), typeof(WindowControlButtons),
                new PropertyMetadata(null, OnIconBrushChanged));

        public static readonly DependencyProperty SelectionBrushProperty =
            DependencyProperty.Register("SelectionBrush", typeof(Brush), typeof(WindowControlButtons),
                new PropertyMetadata(null));

        public Brush ButtonBackground { get { return (Brush)GetValue(ButtonBackgroundProperty); } set { SetValue(ButtonBackgroundProperty, value); } }
        public CornerRadius CornerRadius { get { return (CornerRadius)GetValue(CornerRadiusProperty); } set { SetValue(CornerRadiusProperty, value); } }
        public Brush IconBrush { get { return (Brush)GetValue(IconBrushProperty); } set { SetValue(IconBrushProperty, value); } }
        public Brush HoverIconBrush { get { return (Brush)GetValue(HoverIconBrushProperty); } set { SetValue(HoverIconBrushProperty, value); } }
        public Brush SelectionBrush { get { return (Brush)GetValue(SelectionBrushProperty); } set { SetValue(SelectionBrushProperty, value); } }

        public event EventHandler<string> Click;

        public WindowControlButtons()
        {
            InitializeComponent();
            Loaded += (s, e) => AddXamlItems();
        }

        private static void OnCornerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((WindowControlButtons)d).ApplyCorners();
        }

        private static void OnIconBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var self = (WindowControlButtons)d;
            foreach (var item in self._Items)
                self.ApplyIconBrush(item.Icon, self.CurrentIconBrush(item));
        }

        private Brush CurrentIconBrush(ControlItem item)
        {
            if (item.Button != null && item.Button.IsMouseOver && HoverIconBrush != null)
                return HoverIconBrush;
            return IconBrush;
        }

        private void AddXamlItems()
        {
            if (_XamlItemsAdded) return;
            _XamlItemsAdded = true;

            foreach (var item in _ButtonItems)
                AddButton(item.Key, item.Icon);
        }

        public void AddButton(string Key, FrameworkElement Icon)
        {
            AddXamlItems();

            if (string.IsNullOrEmpty(Key)) throw new ArgumentException("Key is required.", "Key");
            if (Icon == null) throw new ArgumentNullException("Icon");
            if (FindItem(Key) != null) throw new ArgumentException("Duplicate key: " + Key, "Key");

            Icon.HorizontalAlignment = HorizontalAlignment.Center;
            Icon.VerticalAlignment = VerticalAlignment.Center;
            Icon.IsHitTestVisible = false;
            Icon.Opacity = 1;

            var fill = new SolidColorBrush(Color.FromArgb(0, 255, 255, 255));

            var Button = new Border
            {
                Width = ButtonWidth,
                Height = ButtonHeight,
                Background = fill,
                Cursor = Cursors.Hand,
                Child = Icon
            };

            var item = new ControlItem { Key = Key, Button = Button, Icon = Icon, Fill = fill };

            ApplyIconBrush(Icon, IconBrush);
            Icon.Loaded += (s, e) => ApplyIconBrush(Icon, CurrentIconBrush(item));

            Button.MouseEnter += (s, e) => Refresh(item);
            Button.MouseLeave += (s, e) =>
            {
                item.Pressed = false;
                Refresh(item);
            };
            Button.MouseLeftButtonDown += (s, e) =>
            {
                item.Pressed = true;
                Button.CaptureMouse();
                Refresh(item);
                e.Handled = true;
            };
            Button.MouseLeftButtonUp += (s, e) =>
            {
                bool fire = item.Pressed && Button.IsMouseOver;
                item.Pressed = false;
                Button.ReleaseMouseCapture();
                Refresh(item);
                e.Handled = true;

                if (fire)
                {
                    var Handler = Click;
                    if (Handler != null) Handler(this, item.Key);
                }
            };

            _Items.Add(item);
            ButtonPanel.Children.Add(Button);
            ApplyCorners();
        }

        private ControlItem FindItem(string Key)
        {
            return _Items.Find(i => i.Key == Key);
        }

        private void ApplyCorners()
        {
            if (_Items.Count == 0) return;

            for (int i = 0; i < _Items.Count; i++)
            {
                bool last = i == _Items.Count - 1;
                _Items[i].Button.CornerRadius = new CornerRadius(0, last ? CornerRadius.TopRight : 0, 0, 0);
            }
        }

        private Color HoverColor()
        {
            var solid = SelectionBrush as SolidColorBrush;
            return solid != null ? solid.Color : DefaultHover;
        }

        private void Refresh(ControlItem item)
        {
            Color hover = HoverColor();
            Color invisible = Color.FromArgb(0, hover.R, hover.G, hover.B);
            Color target = invisible;

            if (item.Button.IsMouseOver)
            {
                target = hover;

                if (item.Pressed)
                {
                    if (hover.A < 255)
                        target = Color.FromArgb((byte)Math.Min(255, hover.A * 1.8), hover.R, hover.G, hover.B);
                    else
                        target = Color.FromArgb(255, (byte)(hover.R * 0.8), (byte)(hover.G * 0.8), (byte)(hover.B * 0.8));
                }
            }

            if (item.Fill.Color.A == 0)
            {
                item.Fill.BeginAnimation(SolidColorBrush.ColorProperty, null);
                item.Fill.Color = invisible;
            }

            item.Fill.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(target, Fast));

            ApplyIconBrush(item.Icon, CurrentIconBrush(item));
        }

        private void ApplyIconBrush(DependencyObject node, Brush brush)
        {
            if (brush == null || node == null) return;

            if (node is Shape shape)
            {
                if (shape.Fill != null) shape.Fill = brush;
                if (shape.Stroke != null) shape.Stroke = brush;
            }
            else if (node is Control control)
                control.Foreground = brush;
            else if (node is TextBlock tb)
                tb.Foreground = brush;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                ApplyIconBrush(VisualTreeHelper.GetChild(node, i), brush);
        }
    }
}