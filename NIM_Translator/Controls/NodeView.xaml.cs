using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using NIM.UIManage;
using NIMEngine;
using NIMEngine.Platform;
using NIMEngine.Platform.Nodes;

namespace NIM.Controls
{
    // =====================================================================
    //  Events
    // =====================================================================
    public class NodeEventArgs : EventArgs
    {
        /// <summary>Node config.</summary>
        public PlatformConfig Config { get; private set; }
        /// <summary>Group type (P_Node.xxx).</summary>
        public int Type { get; private set; }
        /// <summary>New enable state (only meaningful for NodeEnableChanged).</summary>
        public bool Enable { get; private set; }

        public NodeEventArgs(PlatformConfig config, int type, bool enable)
        {
            Config = config; Type = type; Enable = enable;
        }
    }

    // =====================================================================
    //  View models
    // =====================================================================
    public abstract class NotifyBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected void Raise([CallerMemberName] string name = null)
        {
            var h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
    }

    public class NodeItemVM : NotifyBase
    {
        private static readonly Brush Clear = Brushes.Transparent;

        private readonly Brush _lit, _dim, _glow, _row;
        private readonly Action<NodeItemVM> _onEnableChanged;
        private bool _isLit;
        private int _token;

        public PlatformConfig Config { get; private set; }
        public GroupVM Group { get; private set; }

        /// <summary>Node type colors are the only colors read straight from the theme.</summary>
        private static Color GetNodeColor(int type)
        {
            string key = null;

            if (type == P_Node.CloudAI) key = "NodeCloudColor";
            else if (type == P_Node.LocalAI) key = "NodeLocalColor";
            else if (type == P_Node.Traditional) key = "NodeTraditionalColor";
            else if (type == P_Node.Interactive) key = "NodeInteractiveColor";

            if (key != null && Application.Current != null)
            {
                object res = Application.Current.TryFindResource(key);
                if (res is Color) return (Color)res;
            }

            return Colors.Gray;
        }

        private static Color HighlightOf(Color color)
        {
            const double Amount = 0.5;

            return Color.FromRgb(
                (byte)(color.R + (255 - color.R) * Amount),
                (byte)(color.G + (255 - color.G) * Amount),
                (byte)(color.B + (255 - color.B) * Amount));
        }

        public NodeItemVM(PlatformConfig cfg, GroupVM group, Action<NodeItemVM> onEnableChanged)
        {
            Config = cfg;
            Group = group;
            _onEnableChanged = onEnableChanged;

            Color Accent = GetNodeColor(group.Type);
            Color Highlight = HighlightOf(Accent);

            _lit = Make(Accent);
            _dim = Make(Color.FromArgb(0x70, Accent.R, Accent.G, Accent.B));

            var glow = new RadialGradientBrush();
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(0xD0, Highlight.R, Highlight.G, Highlight.B), 0.0));
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(0x50, Accent.R, Accent.G, Accent.B), 0.45));
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, Accent.R, Accent.G, Accent.B), 1.0));
            glow.Freeze();
            _glow = glow;

            var row = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0.5),
                EndPoint = new Point(1, 0.5)
            };
            row.GradientStops.Add(new GradientStop(Color.FromArgb(0x35, Accent.R, Accent.G, Accent.B), 0.0));
            row.GradientStops.Add(new GradientStop(Color.FromArgb(0x18, Accent.R, Accent.G, Accent.B), 0.65));
            row.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, Accent.R, Accent.G, Accent.B), 1.0));
            row.Freeze();
            _row = row;
        }

        private static Brush Make(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        // ---- data ----
        public string Name { get { return Config.Name; } }

        public string SubText
        {
            get { return string.IsNullOrEmpty(Config.Model) ? "" : Config.Model; }
        }

        public Visibility SubVisibility
        {
            get { return string.IsNullOrEmpty(Config.Model) ? Visibility.Collapsed : Visibility.Visible; }
        }

        public bool Enable
        {
            get { return Config.Enable; }
            set
            {
                if (Config.Enable == value) return;
                Config.Enable = value;
                if (!value) { _token++; _isLit = false; }
                RaiseAll();
                if (_onEnableChanged != null) _onEnableChanged(this);
            }
        }

        // ---- look ----
        public Brush LightBrush { get { return _isLit ? _lit : _dim; } }
        public Brush GlowBrush { get { return _isLit ? _glow : Clear; } }
        public Brush RowBrush { get { return _isLit ? _row : Clear; } }
        public Brush BarBrush { get { return Config.Enable ? _lit : Clear; } }

        private void RaiseAll()
        {
            Raise("Enable");
            Raise("LightBrush");
            Raise("GlowBrush");
            Raise("RowBrush");
            Raise("BarBrush");
        }

        private void RaiseLight()
        {
            Raise("LightBrush");
            Raise("GlowBrush");
            Raise("RowBrush");
        }

        /// <summary>Must be called on the UI thread. Re-triggering extends the lit time.</summary>
        public async void Blink(int ms)
        {
            if (!Config.Enable) return;

            int token = ++_token;
            _isLit = true;
            RaiseLight();

            await Task.Delay(ms);

            if (token == _token)
            {
                _isLit = false;
                RaiseLight();
            }
        }
    }

    public class GroupVM : NotifyBase
    {
        private bool _expanded = true;

        public int Type { get; private set; }
        public string Title { get; private set; }
        public ObservableCollection<NodeItemVM> Nodes { get; private set; }

        public GroupVM(string title, int type)
        {
            Title = title;
            Type = type;
            Nodes = new ObservableCollection<NodeItemVM>();
        }

        public bool IsExpanded
        {
            get { return _expanded; }
            set
            {
                if (_expanded == value) return;
                _expanded = value;
                Raise("IsExpanded");
                Raise("ChevronText");
                Raise("BodyVisibility");
            }
        }

        public string ChevronText { get { return _expanded ? "▾" : "▸"; } }
        public Visibility BodyVisibility { get { return _expanded ? Visibility.Visible : Visibility.Collapsed; } }

        public string CountText
        {
            get { return string.Format("{0} / {1} Enabled", Nodes.Count(n => n.Config.Enable), Nodes.Count); }
        }

        public void UpdateCount() { Raise("CountText"); }
    }

    // =====================================================================
    //  Control
    // =====================================================================
    public partial class NodeView : UserControl
    {
        // ---- color properties ---------------------------------------------

        private static DependencyProperty RegisterBrush(string name)
        {
            return DependencyProperty.Register(name, typeof(Brush), typeof(NodeView), new PropertyMetadata(null));
        }

        // row
        public static readonly DependencyProperty RowBackgroundProperty = RegisterBrush("RowBackground");
        public static readonly DependencyProperty RowHoverBackgroundProperty = RegisterBrush("RowHoverBackground");
        public static readonly DependencyProperty RowBorderBrushProperty = RegisterBrush("RowBorderBrush");
        public static readonly DependencyProperty NameForegroundProperty = RegisterBrush("NameForeground");
        public static readonly DependencyProperty DisabledNameForegroundProperty = RegisterBrush("DisabledNameForeground");
        public static readonly DependencyProperty SubTextForegroundProperty = RegisterBrush("SubTextForeground");
        public static readonly DependencyProperty LedStrokeProperty = RegisterBrush("LedStroke");

        // group header
        public static readonly DependencyProperty HeaderBackgroundProperty = RegisterBrush("HeaderBackground");
        public static readonly DependencyProperty HeaderBorderBrushProperty = RegisterBrush("HeaderBorderBrush");
        public static readonly DependencyProperty HeaderForegroundProperty = RegisterBrush("HeaderForeground");
        public static readonly DependencyProperty ChevronForegroundProperty = RegisterBrush("ChevronForeground");
        public static readonly DependencyProperty PillBackgroundProperty = RegisterBrush("PillBackground");
        public static readonly DependencyProperty PillBorderBrushProperty = RegisterBrush("PillBorderBrush");
        public static readonly DependencyProperty PillForegroundProperty = RegisterBrush("PillForeground");

        // switch
        public static readonly DependencyProperty SwitchBackgroundProperty = RegisterBrush("SwitchBackground");
        public static readonly DependencyProperty SwitchBorderBrushProperty = RegisterBrush("SwitchBorderBrush");
        public static readonly DependencyProperty SwitchThumbBrushProperty = RegisterBrush("SwitchThumbBrush");
        public static readonly DependencyProperty SwitchCheckedBackgroundProperty = RegisterBrush("SwitchCheckedBackground");
        public static readonly DependencyProperty SwitchAccentBrushProperty = RegisterBrush("SwitchAccentBrush");

        // scrollbar
        public static readonly DependencyProperty ScrollBarBackgroundProperty = RegisterBrush("ScrollBarBackground");
        public static readonly DependencyProperty ScrollThumbBrushProperty = RegisterBrush("ScrollThumbBrush");
        public static readonly DependencyProperty ScrollThumbHoverBrushProperty = RegisterBrush("ScrollThumbHoverBrush");
        public static readonly DependencyProperty ScrollThumbDragBrushProperty = RegisterBrush("ScrollThumbDragBrush");

        public Brush RowBackground { get { return (Brush)GetValue(RowBackgroundProperty); } set { SetValue(RowBackgroundProperty, value); } }
        public Brush RowHoverBackground { get { return (Brush)GetValue(RowHoverBackgroundProperty); } set { SetValue(RowHoverBackgroundProperty, value); } }
        public Brush RowBorderBrush { get { return (Brush)GetValue(RowBorderBrushProperty); } set { SetValue(RowBorderBrushProperty, value); } }
        public Brush NameForeground { get { return (Brush)GetValue(NameForegroundProperty); } set { SetValue(NameForegroundProperty, value); } }
        public Brush DisabledNameForeground { get { return (Brush)GetValue(DisabledNameForegroundProperty); } set { SetValue(DisabledNameForegroundProperty, value); } }
        public Brush SubTextForeground { get { return (Brush)GetValue(SubTextForegroundProperty); } set { SetValue(SubTextForegroundProperty, value); } }
        public Brush LedStroke { get { return (Brush)GetValue(LedStrokeProperty); } set { SetValue(LedStrokeProperty, value); } }

        public Brush HeaderBackground { get { return (Brush)GetValue(HeaderBackgroundProperty); } set { SetValue(HeaderBackgroundProperty, value); } }
        public Brush HeaderBorderBrush { get { return (Brush)GetValue(HeaderBorderBrushProperty); } set { SetValue(HeaderBorderBrushProperty, value); } }
        public Brush HeaderForeground { get { return (Brush)GetValue(HeaderForegroundProperty); } set { SetValue(HeaderForegroundProperty, value); } }
        public Brush ChevronForeground { get { return (Brush)GetValue(ChevronForegroundProperty); } set { SetValue(ChevronForegroundProperty, value); } }
        public Brush PillBackground { get { return (Brush)GetValue(PillBackgroundProperty); } set { SetValue(PillBackgroundProperty, value); } }
        public Brush PillBorderBrush { get { return (Brush)GetValue(PillBorderBrushProperty); } set { SetValue(PillBorderBrushProperty, value); } }
        public Brush PillForeground { get { return (Brush)GetValue(PillForegroundProperty); } set { SetValue(PillForegroundProperty, value); } }

        public Brush SwitchBackground { get { return (Brush)GetValue(SwitchBackgroundProperty); } set { SetValue(SwitchBackgroundProperty, value); } }
        public Brush SwitchBorderBrush { get { return (Brush)GetValue(SwitchBorderBrushProperty); } set { SetValue(SwitchBorderBrushProperty, value); } }
        public Brush SwitchThumbBrush { get { return (Brush)GetValue(SwitchThumbBrushProperty); } set { SetValue(SwitchThumbBrushProperty, value); } }
        public Brush SwitchCheckedBackground { get { return (Brush)GetValue(SwitchCheckedBackgroundProperty); } set { SetValue(SwitchCheckedBackgroundProperty, value); } }
        public Brush SwitchAccentBrush { get { return (Brush)GetValue(SwitchAccentBrushProperty); } set { SetValue(SwitchAccentBrushProperty, value); } }

        public Brush ScrollBarBackground { get { return (Brush)GetValue(ScrollBarBackgroundProperty); } set { SetValue(ScrollBarBackgroundProperty, value); } }
        public Brush ScrollThumbBrush { get { return (Brush)GetValue(ScrollThumbBrushProperty); } set { SetValue(ScrollThumbBrushProperty, value); } }
        public Brush ScrollThumbHoverBrush { get { return (Brush)GetValue(ScrollThumbHoverBrushProperty); } set { SetValue(ScrollThumbHoverBrushProperty, value); } }
        public Brush ScrollThumbDragBrush { get { return (Brush)GetValue(ScrollThumbDragBrushProperty); } set { SetValue(ScrollThumbDragBrushProperty, value); } }

        /// <summary>Defaults follow the theme; setting a property on the control overrides them.</summary>
        private void ApplyDefaultBrushes()
        {
            SetResourceReference(RowBackgroundProperty, "NodeRowBackgroundBrush");
            SetResourceReference(RowHoverBackgroundProperty, "NodeRowHoverBrush");
            SetResourceReference(RowBorderBrushProperty, "BackgroundABrush");
            SetResourceReference(NameForegroundProperty, "ForegroundBrush");
            SetResourceReference(DisabledNameForegroundProperty, "DescriptionBrush");
            SetResourceReference(SubTextForegroundProperty, "DescriptionBrush");
            SetResourceReference(LedStrokeProperty, "ControlBorderBrush");

            SetResourceReference(HeaderBackgroundProperty, "HeaderBrush");
            SetResourceReference(HeaderBorderBrushProperty, "BorderBrush");
            SetResourceReference(HeaderForegroundProperty, "ForegroundBrush");
            SetResourceReference(ChevronForegroundProperty, "DescriptionBrush");
            SetResourceReference(PillBackgroundProperty, "BackgroundABrush");
            SetResourceReference(PillBorderBrushProperty, "ControlBorderBrush");
            SetResourceReference(PillForegroundProperty, "ForegroundBrush");

            SetResourceReference(SwitchBackgroundProperty, "BackgroundBrush");
            SetResourceReference(SwitchBorderBrushProperty, "ControlBorderBrush");
            SetResourceReference(SwitchThumbBrushProperty, "DescriptionBrush");
            SetResourceReference(SwitchCheckedBackgroundProperty, "SelectedBackgroundBrush");
            SetResourceReference(SwitchAccentBrushProperty, "PrimaryBrush");

            SetResourceReference(ScrollBarBackgroundProperty, "BackgroundBrush");
            SetResourceReference(ScrollThumbBrushProperty, "DescriptionBrush");
            SetResourceReference(ScrollThumbHoverBrushProperty, "ForegroundBrush");
            SetResourceReference(ScrollThumbDragBrushProperty, "PrimaryBrush");
        }

        // ---- events -------------------------------------------------------

        /// <summary>Raised after the user flips a node's switch. Config.Enable is already updated; persist it here.</summary>
        public event EventHandler<NodeEventArgs> NodeEnableChanged;
        /// <summary>Raised when the user clicks a node row (not the switch).</summary>
        public event EventHandler<NodeEventArgs> NodeClicked;

        private struct GroupDef
        {
            public string Title;
            public int Type;
        }

        private readonly ObservableCollection<GroupVM> _groups = new ObservableCollection<GroupVM>();
        private readonly Dictionary<string, NodeItemVM> _map = new Dictionary<string, NodeItemVM>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, bool> _expanded = new Dictionary<int, bool>();
        private List<PlatformConfig> _source = new List<PlatformConfig>();

        public NodeView()
        {
            InitializeComponent();
            ApplyDefaultBrushes();
            GroupList.ItemsSource = _groups;
        }

        private static GroupDef[] Defs()
        {
            return new[]
            {
                new GroupDef { Title = "Cloud AI Nodes", Type = P_Node.CloudAI },
                new GroupDef { Title = "Local AI Nodes", Type = P_Node.LocalAI },
                new GroupDef { Title = "Traditional Nodes", Type = P_Node.Traditional },
                new GroupDef { Title = "Interactive Nodes", Type = P_Node.Interactive },
            };
        }

        // ---- public API ---------------------------------------------------

        /// <summary>Show a platform list. Rebuilds the whole view (collapse states are kept).</summary>
        public void SetNodes(IEnumerable<PlatformConfig> configs)
        {
            List<PlatformConfig> ActiveNodes = new List<PlatformConfig>();

            foreach (var GetNode in configs)
            {
                if (PlatformHub.IsNodeActive(GetNode.Name))
                {
                    ActiveNodes.Add(GetNode);
                }
            }

            _source = ActiveNodes;
            Rebuild();
        }

        /// <summary>Rebuild from the last list passed to SetNodes. Call after changing node type colors.</summary>
        public void Refresh()
        {
            Rebuild();
        }

        /// <summary>
        /// Light up a node's LED. Thread-safe. Returns false if the node does not exist.
        /// Disabled nodes do not light up.
        /// </summary>
        public bool BlinkNode(string name, int ms = 800)
        {
            NodeItemVM vm;
            if (name == null || !_map.TryGetValue(name, out vm)) return false;

            if (Dispatcher.CheckAccess()) vm.Blink(ms);
            else Dispatcher.BeginInvoke(new Action(() => vm.Blink(ms)));

            return true;
        }

        public void ScrollToTop() { Scroller.ScrollToTop(); }

        // ---- build --------------------------------------------------------

        private void Rebuild()
        {
            _groups.Clear();
            _map.Clear();

            foreach (var def in Defs())
            {
                var group = new GroupVM(def.Title, def.Type);

                bool exp;
                if (_expanded.TryGetValue(def.Type, out exp)) group.IsExpanded = exp;

                foreach (var cfg in _source.Where(c => c.Type == def.Type))
                {
                    var vm = new NodeItemVM(cfg, group, OnItemEnableChanged);
                    group.Nodes.Add(vm);
                    if (!string.IsNullOrEmpty(cfg.Name)) _map[cfg.Name] = vm;
                }

                _groups.Add(group);
            }
        }

        private void OnItemEnableChanged(NodeItemVM vm)
        {
            vm.Group.UpdateCount();
            var h = NodeEnableChanged;
            if (h != null) h(this, new NodeEventArgs(vm.Config, vm.Group.Type, vm.Config.Enable));
        }

        // ---- UI handlers --------------------------------------------------

        private void Row_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var vm = (sender as FrameworkElement).DataContext as NodeItemVM;
            if (vm == null) return;
            var h = NodeClicked;
            if (h != null) h(this, new NodeEventArgs(vm.Config, vm.Group.Type, vm.Config.Enable));
        }

        private void Group_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var g = (sender as FrameworkElement).DataContext as GroupVM;
            if (g == null) return;
            g.IsExpanded = !g.IsExpanded;
            _expanded[g.Type] = g.IsExpanded;
        }

        private bool _testBlinkAll;

        public async void TestBlinkAll()
        {
            if (_testBlinkAll) { _testBlinkAll = false; return; }
            _testBlinkAll = true;

            while (_testBlinkAll)
            {
                foreach (var Item in _map.Values)
                {
                    Item.Blink(800);
                }
                await Task.Delay(1000);
            }
        }
    }
}