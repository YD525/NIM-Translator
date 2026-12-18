using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using NIM.ApplicationLayer;
using NIM.Common;
using NIM.IO;
using NIMEngine;

namespace NIM.Controls
{
    public class PluginItem : INotifyPropertyChanged
    {
        public string FilePath { get; set; }
        public string Name { get; set; }
        public string Author { get; set; }
        public string Description { get; set; }
        public string Version { get; set; }
        public string Hash { get; set; }
        public string OpenSourceUrl { get; set; }

        private string _Tags = "";
        public string Tags
        {
            get { return _Tags; }
            set
            {
                _Tags = value ?? "";
                TagList = _Tags.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                               .Select(x => x.Trim())
                               .Where(x => x.Length > 0)
                               .Distinct(StringComparer.OrdinalIgnoreCase)
                               .ToList();
            }
        }

        public List<string> TagList { get; private set; } = new List<string>();
        public bool HasTags { get { return TagList.Count > 0; } }

        private bool _IsEnabled;
        public bool IsEnabled
        {
            get { return _IsEnabled; }
            set
            {
                if (_IsEnabled == value) return;
                _IsEnabled = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEnabled)));
            }
        }

        public bool HasSource { get { return PluginView.IsWebUrl(OpenSourceUrl); } }
        public string SourceText
        {
            get
            {
                if (HasSource) return OpenSourceUrl.Trim();
                return string.IsNullOrWhiteSpace(OpenSourceUrl) ? "Not provided" : "Invalid: " + OpenSourceUrl.Trim();
            }
        }

        public string VersionText { get { return string.IsNullOrWhiteSpace(Version) ? "v?" : "v" + Version.TrimStart('v', 'V'); } }
        public string AuthorText { get { return string.IsNullOrWhiteSpace(Author) ? "Unknown" : Author; } }
        public string FileName { get { try { return Path.GetFileName(FilePath ?? ""); } catch { return FilePath; } } }
        public string ShortHash
        {
            get
            {
                if (string.IsNullOrEmpty(Hash)) return "-";
                return Hash.Length > 20 ? Hash.Substring(0, 12) + "…" + Hash.Substring(Hash.Length - 8) : Hash;
            }
        }

        public bool HasTag(string Tag)
        {
            return TagList.Any(x => string.Equals(x, Tag, StringComparison.OrdinalIgnoreCase));
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public partial class PluginView : UserControl
    {
        /// <summary>
        /// Bind to PluginHub.Instance.GetPlugins.
        /// New layout (9): FilePath, Name, Author, Description, Tags, OpenSourceUrl, Version, SHA256, Enabled.
        /// Legacy layout (6/7): FilePath, Name, Author, Description, Version, SHA256, [Enabled].
        /// </summary>
        public Func<List<string[]>> PluginProvider { get; set; }

        /// <summary>Bind to PluginHub.Instance.EnablePlugin.</summary>
        public Func<string, bool> EnableHandler { get; set; }

        /// <summary>Bind to PluginHub.Instance.DisablePlugin.</summary>
        public Func<string, bool> DisableHandler { get; set; }

        private readonly ObservableCollection<PluginItem> _Items = new ObservableCollection<PluginItem>();
        private ICollectionView _View;
        private string _Filter = "all";
        private string _TagFilter = null; // null = all tags

        private static readonly Brush CountBrush = MakeFrozen(0x6A, 0x6A, 0x6A);

        public PluginView()
        {
            InitializeComponent();

            _View = CollectionViewSource.GetDefaultView(_Items);
            _View.Filter = FilterItem;
            CardList.ItemsSource = _View;
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (_Items.Count == 0) Refresh();
        }

        public void Refresh()
        {
            _Items.Clear();
            if (PluginProvider == null) { RebuildTagChips(); ApplyFilter(); return; }

            List<string[]> Data;
            try { Data = PluginProvider() ?? new List<string[]>(); }
            catch { Data = new List<string[]>(); }

            foreach (var P in Data.Where(x => x != null && x.Length >= 6))
            {
                string Tags = "", Url = "", Ver, Hash, En = null;

                if (P.Length >= 9)
                {
                    Tags = P[4];
                    Url = P[5];
                    Ver = P[6];
                    Hash = P[7];
                    En = P[8];
                }
                else
                {
                    Ver = P[4];
                    Hash = P[5];
                    if (P.Length >= 7) En = P[6];
                }

                bool On = !string.IsNullOrEmpty(En) && (En == "1" || En.Equals("true", StringComparison.OrdinalIgnoreCase));

                _Items.Add(new PluginItem
                {
                    FilePath = P[0],
                    Name = string.IsNullOrWhiteSpace(P[1]) ? Path.GetFileNameWithoutExtension(P[0] ?? "") : P[1],
                    Author = P[2],
                    Description = string.IsNullOrWhiteSpace(P[3]) ? "No description." : P[3],
                    Tags = Tags,
                    OpenSourceUrl = Url,
                    Version = Ver,
                    Hash = Hash,
                    IsEnabled = On
                });
            }

            RebuildTagChips();
            ApplyFilter();
        }

        private bool FilterItem(object O)
        {
            var I = O as PluginItem;
            if (I == null) return false;

            if (_Filter == "on" && !I.IsEnabled) return false;
            if (_Filter == "off" && I.IsEnabled) return false;

            if (_TagFilter != null && !I.HasTag(_TagFilter)) return false;

            string Q = SearchBox == null ? "" : SearchBox.Text.Trim();
            if (Q.Length == 0) return true;

            return Contains(I.Name, Q) || Contains(I.Author, Q) || Contains(I.Description, Q)
                || Contains(I.Tags, Q) || Contains(I.OpenSourceUrl, Q)
                || Contains(I.Hash, Q) || Contains(I.FileName, Q);
        }

        private static bool Contains(string S, string Q)
        {
            return !string.IsNullOrEmpty(S) && S.IndexOf(Q, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void UpdateCount()
        {
            if (CountText == null) return;
            int Shown = _View.Cast<object>().Count();
            int On = _Items.Count(x => x.IsEnabled);
            CountText.Text = Shown + " / " + _Items.Count + "  ·  " + On + " on";
            NoResult.Visibility = Shown == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ApplyFilter()
        {
            if (_View == null) return;
            _View.Refresh();
            UpdateCount();
        }

        // ===== tag chips =====

        private void RebuildTagChips()
        {
            if (TagChipPanel == null) return;

            foreach (var Old in TagChipPanel.Children.OfType<RadioButton>())
                Old.Checked -= TagChip_Checked;
            TagChipPanel.Children.Clear();

            var Groups = _Items.SelectMany(x => x.TagList)
                               .GroupBy(x => x, StringComparer.OrdinalIgnoreCase)
                               .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                               .ToList();

            // selected tag vanished after refresh -> fall back to all
            if (_TagFilter != null && !Groups.Any(g => string.Equals(g.Key, _TagFilter, StringComparison.OrdinalIgnoreCase)))
                _TagFilter = null;

            TagChipPanel.Children.Add(MakeTagChip(null, "All tags", _Items.Count));
            foreach (var G in Groups)
                TagChipPanel.Children.Add(MakeTagChip(G.First(), G.First(), G.Count()));

            TagRow.Visibility = Groups.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        private RadioButton MakeTagChip(string Tag, string Text, int Count)
        {
            var Content = new StackPanel { Orientation = Orientation.Horizontal };
            Content.Children.Add(new TextBlock { Text = Text });
            Content.Children.Add(new TextBlock { Text = Count.ToString(), Foreground = CountBrush, Margin = new Thickness(6, 0, 0, 0) });

            var R = new RadioButton
            {
                GroupName = "TagFilter",
                Tag = Tag,
                Style = (Style)FindResource("Chip"),
                Content = Content,
                IsChecked = string.Equals(Tag, _TagFilter, StringComparison.OrdinalIgnoreCase)
            };

            // hook after IsChecked so building does not trigger filtering
            R.Checked += TagChip_Checked;
            return R;
        }

        private void TagChip_Checked(object sender, RoutedEventArgs e)
        {
            var R = sender as RadioButton;
            _TagFilter = R == null ? null : R.Tag as string;
            ApplyFilter();
        }

        private void SelectTag(string Tag)
        {
            // clicking the already-selected tag clears the tag filter
            if (Tag != null && string.Equals(Tag, _TagFilter, StringComparison.OrdinalIgnoreCase))
                Tag = null;

            foreach (var R in TagChipPanel.Children.OfType<RadioButton>())
            {
                if (string.Equals(R.Tag as string, Tag, StringComparison.OrdinalIgnoreCase))
                {
                    R.IsChecked = true;
                    return;
                }
            }
        }

        private void CardTag_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var F = sender as FrameworkElement;
            var Tag = F == null ? null : F.DataContext as string;
            if (string.IsNullOrEmpty(Tag)) return;

            SelectTag(Tag);
            e.Handled = true;
        }

        // ===== toolbar =====

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            bool Empty = SearchBox.Text.Length == 0;
            PlaceholderText.Visibility = Empty ? Visibility.Visible : Visibility.Collapsed;
            ClearBtn.Visibility = Empty ? Visibility.Collapsed : Visibility.Visible;
            ApplyFilter();
        }

        private void ClearSearch_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            SearchBox.Clear();
            SearchBox.Focus();
        }

        private void Chip_Checked(object sender, RoutedEventArgs e)
        {
            var R = sender as RadioButton;
            _Filter = R == null ? "all" : (R.Tag as string ?? "all");
            ApplyFilter();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            Refresh();
        }

        private void DisableAll_Click(object sender, RoutedEventArgs e)
        {
            SetMany(false);
        }

        private void SetMany(bool On)
        {
            // only touches what is currently visible (respects search / status / tag filter)
            foreach (var I in _View.Cast<PluginItem>().ToList())
                Apply(I, On);
            ApplyFilter();
        }

        // ===== card =====

        private void Toggle_Click(object sender, RoutedEventArgs e)
        {
            var T = sender as ToggleButton;
            var Mod = T == null ? null : T.DataContext as PluginItem;
            if (Mod == null) return;

            bool Want = T.IsChecked == true;

            if (Want)
            {
                if (!NIM_Engine.IsTrustedPlugin(Mod.Hash))
                {
                    if (!MessageBoxExtend.Show(NIMApp.WorkWin, "Prompt", "Do you want to enable this third-party plugin? Before enabling, please check whether the plugin's open-source code is safe. NIM is not responsible for this plugin. According to the plugin rules, all plugins designed for NIM must be open source. If you cannot obtain the source code, enabling it is not recommended.", PreviewDialogSeverity.Information, true))
                    {
                        T.SetCurrentValue(ToggleButton.IsCheckedProperty, false);
                        return;
                    }
                }
            }

            if (!Apply(Mod, Want))
            {
                // SetCurrentValue keeps the OneWay binding alive; a plain assignment would destroy it.
                T.SetCurrentValue(ToggleButton.IsCheckedProperty, Mod.IsEnabled);
            }

            ApplyFilter();
        }

        private bool Apply(PluginItem I, bool On)
        {
            if (string.IsNullOrEmpty(I.Hash)) return false;

            var Handler = On ? EnableHandler : DisableHandler;
            if (Handler == null) return false;

            bool Ok;
            try { Ok = Handler(I.Hash); }
            catch { Ok = false; }

            if (Ok) I.IsEnabled = On;
            return Ok;
        }

        private void Source_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var F = sender as FrameworkElement;
            var I = F == null ? null : F.DataContext as PluginItem;
            if (I == null || !I.HasSource) return;

            string Url = I.OpenSourceUrl.Trim();

            if (MessageBoxExtend.Show(NIMApp.WorkWin, "Prompt", "Do you want to open the plugin's source code page in your browser?\n " + Url + "\n?", PreviewDialogSeverity.Information, true))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true });
                }
                catch { }
            }
        }

        private void File_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var F = sender as FrameworkElement;
            var I = F == null ? null : F.DataContext as PluginItem;
            if (I == null || string.IsNullOrEmpty(I.FilePath)) return;

            if (MessageBoxExtend.Show(NIMApp.WorkWin, "Prompt", "Do you want to call explorer.exe and open the plugin directory\n " + I.FilePath + "\n?", PreviewDialogSeverity.Information, true))
            {
                ExplorerHelper.SelectFile(I.FilePath);
            }
        }

        internal static bool IsWebUrl(string Url)
        {
            if (string.IsNullOrWhiteSpace(Url)) return false;
            Uri U;
            if (!Uri.TryCreate(Url.Trim(), UriKind.Absolute, out U)) return false;
            return U.Scheme == Uri.UriSchemeHttp || U.Scheme == Uri.UriSchemeHttps;
        }

        private static Brush MakeFrozen(byte R, byte G, byte B)
        {
            var Br = new SolidColorBrush(Color.FromRgb(R, G, B));
            Br.Freeze();
            return Br;
        }
    }
}