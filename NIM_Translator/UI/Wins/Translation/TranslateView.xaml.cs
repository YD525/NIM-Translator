using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;
using ICSharpCode.AvalonEdit.Highlighting;
using NIM.SkyrimManagement;
using NIMEngine.Common;
using System.Windows.Media;
using NIMEngine.Engine;
using NIMEngine.Language;
using NIMEngine.ADO;
using NIMEngine.Unit;
using NIMEngine.Additional;
using Newtonsoft.Json;
using System.Text;
using System.IO;
using NIMEngine;
using NIMEngine.Memory;
using NIMEngine.Engine.ADO;
using NIM.ApplicationLayer;
using NIM.ModParser;
using System.Linq;
using NIMEngine.Game;
using NIM.EngineApi;
using NIMEngine.Engine.Translate;
using NIM.IO;
using NIM.IDE;

namespace NIM.UI
{
    public class SearchData
    {
        public string FristChar = "";
        public Dictionary<string, int> KeyWords = new Dictionary<string, int>();
    }
    /// <summary>
    /// Interaction logic for TranslateView.xaml
    /// </summary>
    public partial class TranslateView : UserControl
    {
        public YDListView TransListView = null;
        public string Path = "";
        public ModFile Mod = null;
        public Completer Completer = null;

        public TranslateView()
        {
            InitializeComponent();
            UpdateTheme();
        }

        public static readonly DependencyProperty PrimaryColorProperty = RegisterColor(nameof(PrimaryColor), Color.FromRgb(0x4F, 0xC3, 0xF7));   // Default: #4FC3F7
        public static readonly DependencyProperty BackColorProperty = RegisterColor(nameof(BackColor), Color.FromRgb(0x1F, 0x1F, 0x1F));   // Default: #1F1F1F
        public static readonly DependencyProperty FontColorProperty = RegisterColor(nameof(FontColor), Color.FromRgb(0xFF, 0xFF, 0xFF));   // Default: #FFFFFF
        public static readonly DependencyProperty HighlightColorProperty = RegisterColor(nameof(HighlightColor), Color.FromRgb(0xFF, 0xFF, 0xFF));   // Default: #FFFFFF

        public static readonly DependencyProperty RowColorProperty = RegisterColor(nameof(RowColor), Color.FromRgb(0x1E, 0x1E, 0x1E));   // Default: #1E1E1E
        public static readonly DependencyProperty RowFontColorProperty = RegisterColor(nameof(RowFontColor), Color.FromRgb(0xFF, 0xFF, 0xFF));   // Default: #FFFFFF

        public static readonly DependencyProperty RowSelectedColorProperty = DependencyProperty.Register(
            nameof(RowSelectedColor), typeof(Color?), typeof(TranslateView),
            new PropertyMetadata(null, (d, e) => ((TranslateView)d).UpdateTheme()));   // Default: null (no fill)

        public static readonly DependencyProperty BackOpacityProperty = DependencyProperty.Register(
            nameof(BackOpacity), typeof(double), typeof(TranslateView),
            new PropertyMetadata(1.0, (d, e) => ((TranslateView)d).UpdateTheme()));   // Default: 1 (range 0-1)

        private static DependencyProperty RegisterColor(string name, Color value)
        {
            return DependencyProperty.Register(name, typeof(Color), typeof(TranslateView),
                new PropertyMetadata(value, (d, e) => ((TranslateView)d).UpdateTheme()));
        }

        public Color PrimaryColor
        {
            get => (Color)GetValue(PrimaryColorProperty);
            set => SetValue(PrimaryColorProperty, value);
        }

        public Color BackColor
        {
            get => (Color)GetValue(BackColorProperty);
            set => SetValue(BackColorProperty, value);
        }

        public Color FontColor
        {
            get => (Color)GetValue(FontColorProperty);
            set => SetValue(FontColorProperty, value);
        }

        public Color HighlightColor
        {
            get => (Color)GetValue(HighlightColorProperty);
            set => SetValue(HighlightColorProperty, value);
        }

        public Color RowColor
        {
            get => (Color)GetValue(RowColorProperty);
            set => SetValue(RowColorProperty, value);
        }

        public Color RowFontColor
        {
            get => (Color)GetValue(RowFontColorProperty);
            set => SetValue(RowFontColorProperty, value);
        }

        public Color? RowSelectedColor
        {
            get => (Color?)GetValue(RowSelectedColorProperty);
            set => SetValue(RowSelectedColorProperty, value);
        }

        public double BackOpacity
        {
            get => (double)GetValue(BackOpacityProperty);
            set => SetValue(BackOpacityProperty, value);
        }

        public void SetRowColor(Color Background, Color Font, double Opacity = 1.0, Color? Selected = null)   // Default: opaque, no selected fill
        {
            RowColor = Background;
            RowFontColor = Font;
            BackOpacity = Opacity;
            RowSelectedColor = Selected;
        }

        public void SetThemeColor(Color Primary, Color Background, Color Font, Color Highlight)
        {
            PrimaryColor = Primary;
            BackColor = Background;
            FontColor = Font;
            HighlightColor = Highlight;
        }

        private void UpdateTheme()
        {
            Color ControlColor = Mix(BackColor, FontColor, 0.10);

            SetBrush("TvHighlight", HighlightColor);
            SetBrush("TvBackground", BackColor);
            SetBrush("TvForeground", FontColor);
            SetBrush("TvSurface", Mix(BackColor, FontColor, 0.04));
            SetBrush("TvControl", ControlColor);
            SetBrush("TvBorder", Mix(BackColor, FontColor, 0.17));
            SetBrush("TvSubText", Mix(BackColor, FontColor, 0.46));
            SetBrush("TvHover", Color.FromArgb(0x14, HighlightColor.R, HighlightColor.G, HighlightColor.B));
            SetBrush("TvSelected", Color.FromArgb(0x26, HighlightColor.R, HighlightColor.G, HighlightColor.B));

            // Only background layers get the alpha, text and controls stay opaque
            byte Alpha = (byte)(Math.Max(0, Math.Min(1, BackOpacity)) * 255);
            Color Surface = Mix(BackColor, FontColor, 0.04);
            SetBrush("TvPanel", Color.FromArgb(Alpha, BackColor.R, BackColor.G, BackColor.B));
            SetBrush("TvPanelSurface", Color.FromArgb(Alpha, Surface.R, Surface.G, Surface.B));

            var ListBrush = new SolidColorBrush(Color.FromArgb(Alpha, RowColor.R, RowColor.G, RowColor.B));
            ListBrush.Freeze();
            TransView.Background = ListBrush;

            NIM.Controls.CustomRow.SetTheme(RowFontColor, HighlightColor, RowSelectedColor);

            foreach (var Editor in new[] { FromStr, ToStr })
            {
                Editor.TextArea.SelectionBrush = (Brush)Resources["TvSelected"];
                Editor.TextArea.SelectionForeground = (Brush)Resources["TvForeground"];
                Editor.TextArea.SelectionBorder = null;
            }

            PrimaryBar.SetColor(PrimaryColor, ControlColor, FontColor);
        }

        private void SetBrush(string key, Color color)
        {
            var Brush = new SolidColorBrush(color);
            Brush.Freeze();
            Resources[key] = Brush;
        }

        private static Color Mix(Color a, Color b, double t)
        {
            return Color.FromRgb(
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t));
        }

        public NIMGui _Parent = null;
        public void SetFile(NIMGui Parent, string Path, string PluginKey = null, P_ModContent Content = null)
        {
            if (Mod == null)
            {
                this._Parent = Parent;

                this.Path = Path;

                bool FromPlugin = false;
                if (!string.IsNullOrEmpty(PluginKey))
                {
                    FromPlugin = true;
                }

                Mod = new ModFile(Path,
                    FromPlugin, PluginKey, Content);

                if (Mod.Type == GameFileType.ESP)
                {
                    var SourceFilterStr = Mod.EspReader.GetFilterByStr();

                    if (NIMApp.SelfSetting.CustomFilterStr.Trim().Length > 0)
                    {
                        if (SourceFilterStr.ToUpper() != NIMApp.SelfSetting.CustomFilterStr.ToUpper())
                        {
                            var FilterDict = Mod.EspReader.ParseFilterString(NIMApp.SelfSetting.CustomFilterStr);
                            Mod.EspReader.SetFilter(FilterDict);
                        }
                    }
                }

                TransListView = new YDListView(Mod, TransView);
                TransListView.Clear();

                Mod.Win = this;
                TransListView.LineSelectedEvent = null;
                TransListView.LineSelectedEvent += (Key) =>
                {
                    this.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        SetSelectFromAndToText(Key);
                        MultiWindowController.TrackSelection(Key, _Parent, Mod);
                    }), DispatcherPriority.Background);
                };

                Mod.SetListView(TransListView);

                EngineDispatcher.SetFrom(NIMApp.SelfSetting.SourceLanguage);
                EngineDispatcher.SetTo(NIMApp.SelfSetting.TargetLanguage);

                this.ReloadStringsFile();

                Mod.Load();

                CompletionManager = new WordCompletionManager(ToStr);

                Completer = new Completer(this);

                this.Completer?.CheckLang(EngineDispatcher.GetTo());

                SyncConfig();

                if (Mod.Type != GameFileType.ESP)
                {
                    ReloadData();
                }

                ReSetTypes();

                UIHelper.SyncAvalonEditTextLayout(this);

                AutoShowTraditional();

                SyncTrd = new Thread(() =>
                {
                    while (true)
                    {
                        if (CanExitSyncTrd)
                        {
                            return;
                        }

                        Thread.Sleep(1000);

                        try
                        {
                            this.SyncTranslationStatus();
                        }
                        catch
                        {
                        }
                    }
                });

                SyncTrd.Start();

                if (!this.CheckDictionary())
                {
                    this.RefreshDictionary.Opacity = 0.5;
                }
                else
                {
                    this.RefreshDictionary.Opacity = 1.0;
                }

                ReSetHistoryPointer();
                MultiWindowController.HistoryWin?.RefreshData();

                //Automatically shrink records when there are more than 10,000 records.
                HistoryDBCache.CompactHistory(NIM_Engine.GetFileUniqueKey());
            }
        }

        //If the user uses Ctrl + Z to scroll back multiple times, the current key may not be the latest. The key selection needs to be reset when reopening the file, including when applying string translations.
        public void ReSetHistoryPointer()
        {
            var GetLastID = HistoryDBCache.GetLastID(NIM_Engine.GetFileUniqueKey());
            if (GetLastID > 0)
            {
                HistoryDBCache.SelectID(NIM_Engine.GetFileUniqueKey(), GetLastID);
            }
        }

        public void Active()
        {
            SyncListView();
        }

        private DispatcherTimer _SyncTimer;
        private double DefWindowWidth = 0;
        public void SyncListView()
        {
            if (_SyncTimer == null)
            {
                _SyncTimer = new DispatcherTimer();
                _SyncTimer.Interval = TimeSpan.FromMilliseconds(100);

                _SyncTimer.Tick += (s, e) =>
                {
                    _SyncTimer.Stop();

                    if (NIMApp.WorkWin != null)
                        if (DefWindowWidth != NIMApp.WorkWin.ActualWidth)
                        {
                            TransListView.HotReload();
                            DefWindowWidth = NIMApp.WorkWin.ActualWidth;
                        }
                };
            }

            _SyncTimer.Stop();
            _SyncTimer.Start();
        }

        public void ReSetTypes()
        {
            List<string> Types = new List<string>();

            TypeSelector.Items.Clear();

            switch (Mod.Type)
            {
                case GameFileType.ESP:
                    {
                        Types.Add("ALL");

                        if (Mod.EspReader.Types != null)
                        {
                            Types.AddRange(Mod.EspReader.Types);
                        }
                    }
                    break;
                case GameFileType.PEX:
                    {
                        Types.Add("ALL");
                    }
                    break;
                default:
                    {
                        Types.Add("ALL");
                    }
                    break;
            }

            foreach (var GetType in Types)
            {
                TypeSelector.Items.Add(GetType);
            }

            TypeSelector.SelectedValue = TypeSelector.Items[0];
        }

        public void Close()
        {
            DisposeAny();
            Mod?.Close();
        }

        public void InitIDE()
        {
            string GetName = "NIM" + ".IDE_Styles.TextStyle.xshd";

            System.Reflection.Assembly assembly = System.Reflection.Assembly.GetExecutingAssembly();

            using (System.IO.Stream s = assembly.GetManifestResourceStream(GetName))
            {
                using (System.Xml.XmlTextReader reader = new System.Xml.XmlTextReader(s))
                {
                    var xshd = HighlightingLoader.LoadXshd(reader);

                    this.Dispatcher.Invoke(new Action(() =>
                    {
                        FromStr.SyntaxHighlighting = HighlightingLoader.Load(xshd, HighlightingManager.Instance);
                        ToStr.SyntaxHighlighting = HighlightingLoader.Load(xshd, HighlightingManager.Instance);
                    }));
                }
            }
        }

        public void SyncConfig()
        {
            InitIDE();

            if (NIMApp.SelfSetting.ViewMode == "Normal")
            {
                EnableNormalModel();

            }
            else
            {
                EnableQuickModel();
                EmptyFromAndToText();
            }

            if (NIMApp.SelfSetting.CanClearCloudTranslationCache)
            {
                CloudTranslationCache.IsChecked = true;
            }
            else
            {
                CloudTranslationCache.IsChecked = false;
            }

            if (NIMApp.SelfSetting.CanClearUserInputTranslationCache)
            {
                UserTranslationCache.IsChecked = true;
            }
            else
            {
                UserTranslationCache.IsChecked = false;
            }

            if (NIMApp.SelfSetting.AutoSpeak)
            {
                AutoSpeak.IsChecked = true;
            }
            else
            {
                AutoSpeak.IsChecked = false;
            }

            if (NIMApp.SelfSetting.TableAuto)
            {
                SetHotKeyDot(true);
                NextAutoEnable = 1;
                _AutoLoop = true;
            }

            if (NIMApp.SelfSetting.WordCompletion)
            {
                AutoWordCompletion.IsChecked = true;
            }
            else
            {
                AutoWordCompletion.IsChecked = false;
            }

            if (NIMApp.WordCompleter == null)
            {
                HideWordCompletion();
            }
            else
            {
                ShowWordCompletion();
            }
        }

        public void HideWordCompletion()
        {
            AutoWordCompletion.Visibility = Visibility.Collapsed;
            UIAutoWordCompletion.Visibility = Visibility.Collapsed;
        }

        public void ShowWordCompletion()
        {
            AutoWordCompletion.Visibility = Visibility.Visible;
            UIAutoWordCompletion.Visibility = Visibility.Visible;
        }


        public int NextAutoEnable = 0;
        private const string ToolTipNextAutoOff = "Auto Next: OFF — Click to enable. When enabled, pressing Tab will automatically jump to the next untranslated entry.";
        private const string ToolTipNextAutoOn = "Auto Next: ON — Tab key is now redirected to jump to the next untranslated entry. Click to disable.";
        private bool _AutoLoop = false;

        public void SetHotKeyDot(bool Enable)
        {
            if (Enable)
            {
                HotKeyDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "TvHighlight");
                HotKeyArea.ToolTip = ToolTipNextAutoOn;
            }
            else
            {
                HotKeyDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "TvSubText");
                HotKeyArea.ToolTip = ToolTipNextAutoOff;
            }
        }

        public bool CheckDictionary()
        {
            return Mod.OriginalDictionaryReader.CheckDictionary();
        }

        public void SetLog(string Str)
        {
            this.Dispatcher.Invoke(new Action(() =>
            {
                CurrentLog.Text = "Log: " + Str;
            }));
        }

        public string LastSetKey = "";

        public void EmptyFromAndToText()
        {
            this.Dispatcher.Invoke(new Action(() =>
            {
                CurrentKeyBox.Visibility = Visibility.Collapsed;
                FromStr.Text = string.Empty;
                ToStr.Text = string.Empty;
            }));
            LastSetKey = string.Empty;
        }

        public void SetSelectFromAndToText(string Key)
        {
            EmptyFromAndToText();

            LastSetKey = Key;

            if (Mod.Type == GameFileType.ESP)
            {
                if (Mod.EspReader.Records.ContainsKey(LastSetKey))
                {
                    var GetRecord = Mod.EspReader.Records[LastSetKey];
                    SetLog("KEY:" + Key + ",EDITID:" + GetRecord.EditorID);
                }
            }
            else
            {
                SetLog("KEY:" + LastSetKey);
            }

            if (Mod.Type == GameFileType.ESP)
            {
                if (Mod.EspReader.GameCharacters.ContainsKey(Key))
                {
                    NpcView.Visibility = Visibility.Visible;
                    NpcName.Text = Mod.EspReader.GameCharacters[Key][0].Name;
                    NpcSex.Content = Mod.EspReader.GameCharacters[Key][0].Gender.ToString();
                }
                else
                {
                    NpcView.Visibility = Visibility.Collapsed;
                }
            }


            if (Key.Length > 0)
            {
                CurrentKeyBox.Visibility = Visibility.Visible;
            }

            if (TransListView != null)
            {
                var GridHandle = TransListView.KeyToFakeGrid(Key);

                if (GridHandle != null)
                {
                    if (GridHandle.Score < 0)
                    {
                        LastSetKey = string.Empty;
                        return;
                    }

                    GridHandle.SyncData(Mod, out bool IsCloud);

                    this.Dispatcher.Invoke(new Action(() =>
                    {
                        if (GridHandle.Score < 5)
                        {
                            ToStr.Foreground = new SolidColorBrush(Colors.Red);
                        }
                        else
                        {
                            ToStr.SetResourceReference(ForegroundProperty, "TvForeground");
                        }


                        FromStr.Text = TransListView.RealLines[TransListView.SelectLineID].Source;
                        ToStr.Text = TransListView.RealLines[TransListView.SelectLineID].Translated;

                        UIHelper.ShowButton(ApplyBtn, true);

                        if (FromStr.Text.Length > 0)
                        {
                            UIHelper.ShowButton(CancelBtn, true);
                        }

                        if (NIMApp.SelfSetting.AutoSpeak)
                        {
                            SpeechHelper.TryPlaySound(EngineDispatcher.GetFrom(), FromStr.Text, true);
                        }

                        Point MousePos = Mouse.GetPosition(ToStr);
                        if (MousePos.X >= 0 && MousePos.X <= ToStr.ActualWidth &&
                            MousePos.Y >= 0 && MousePos.Y <= ToStr.ActualHeight)
                        {
                            ToStr.Focus();
                            ToStr.CaretOffset = ToStr.Text.Length;
                        }
                    }));

                    //DeFine.ExtendWin.SetOriginal(GridHandle.SourceText, Mod.EspReader.ToStringsFile.QueryData(GridHandle.Key));
                }
            }
        }

        private System.Timers.Timer ReloadDebounceTimer;
        private readonly object ReloadLock = new object();
        private bool UseHotReloadFlag;

        public bool ReadTrdWorkState = false;
        public void ReloadData(bool UseHotReload = false, bool ForceReload = false)
        {
            lock (ReloadLock)
            {
                UseHotReloadFlag = UseHotReload;

                if (ForceReload)
                {
                    ReloadDebounceTimer = null;
                }

                if (ReloadDebounceTimer == null)
                {
                    ReloadDebounceTimer = new System.Timers.Timer(200);
                    ReloadDebounceTimer.AutoReset = false;
                    ReloadDebounceTimer.Elapsed += (s, e) =>
                    {
                        if (!ReadTrdWorkState)
                        {
                            new Thread(() =>
                            {
                                ReloadDataFunc(UseHotReloadFlag);
                            }).Start();
                        }
                    };
                }

                ReloadDebounceTimer.Stop();
                ReloadDebounceTimer.Start();
            }
        }
        public void AutoShowTraditional()
        {
            bool IsVisible = false;
            if (NIMApp.SelfSetting.SourceLanguage == "SimplifiedChinese" || NIMApp.SelfSetting.SourceLanguage == "TraditionalChinese")
            {
                if (NIMApp.SelfSetting.SourceLanguage == "TraditionalChinese" || NIMApp.SelfSetting.SourceLanguage == "SimplifiedChinese")
                {
                    Traditional.Visibility = Visibility.Visible;
                    IsVisible = true;
                }
            }

            if (!IsVisible)
            {
                Traditional.Visibility = Visibility.Collapsed;
            }
        }
        public void ReloadStringsFile()
        {
            if (Mod.Type == GameFileType.ESP)
            {
                Mod.LoadStringsFile();

                if (Mod.FromStringsFile.Strings.Count > 0)
                {
                    Application.Current.Dispatcher.Invoke(new Action(() =>
                    {
                        FromStringsFile.Visibility = Visibility.Visible;
                        UIHelper.SyncFromStringsFile(Mod, TransListView);
                    }));
                }
                else
                {
                    Application.Current.Dispatcher.Invoke(new Action(() =>
                    {
                        FromStringsFile.Visibility = Visibility.Collapsed;
                    }));
                }
            }
        }

        public object LockerAddTrd = new object();
        public string LastSetSig = "";
        public Thread DataLoadingTrd = null;


        public event Action OnDataReloadCompleted;

        public bool DataLoading = false;

        public string CurrentSig = "";
        public void ReloadDataFunc(bool UseHotReload = false)
        {
            lock (LockerAddTrd)
            {
                DataLoading = true;
                ReadTrdWorkState = true;

                if (LastSetSig != CurrentSig)
                {
                    LastSetSig = CurrentSig;
                }

                if (!UseHotReload)
                {
                    this.Dispatcher.Invoke(new Action(() =>
                    {
                        TransListView.Clear();
                    }));
                }
                else
                {
                    this.Dispatcher.Invoke(new Action(() =>
                    {
                        TransListView.HotReload();
                    }));
                }

                if (!UseHotReload)
                {
                    if (Mod.Type == GameFileType.ESP)
                    {
                        Mod.EspReader.Query();

                        if (DataLoadingTrd != null)
                        {
                            try
                            {
                                DataLoadingTrd.Abort();
                            }
                            catch { }

                            DataLoadingTrd = null;

                            TransListView.Parent.Dispatcher.Invoke(new Action(() =>
                            {
                                TransListView.Clear();
                            }));
                        }

                        DataLoadingTrd = new Thread(() =>
                        {
                            UIHelper.TransViewSyncEspRecord(Mod.EspReader, CurrentSig, TransListView);

                            ReloadStringsFile();

                            Thread.Sleep(100);

                            DataLoading = false;

                            DataLoadingTrd = null;
                        });

                        DataLoadingTrd.Start();
                    }
                    else
                    if (Mod.Type == GameFileType.MCM)
                    {
                        foreach (var GetItem in Mod.GetRecords<MCMStrings>())
                        {
                            this.Dispatcher.Invoke(new Action(() =>
                            {
                                TransListView.AddRowR(LineRenderer.CreateLine("MCM", GetItem.Value.EditID, GetItem.Key, GetItem.Value.Source, GetItem.Value.Translated, 999));
                            }));
                        }

                        DataLoading = false;
                    }
                    else
                    if (Mod.Type == GameFileType.PEX)
                    {
                        string AutoSig = CurrentSig;
                        if (AutoSig == "ALL")
                        {
                            AutoSig = string.Empty;
                        }

                        foreach (var GetItem in Mod.GetRecords<PexStrings>())
                        {
                            if (GetItem.Value.FunctionRef != null)
                            {
                                int CalcLineIndex = GetItem.Value.FunctionRef.PscStartLineIndex;

                                if (Mod.PexReader.PexLinks.ContainsKey(GetItem.Key))
                                {
                                    Mod.PexReader.PexLinks[GetItem.Key] = CalcLineIndex;
                                }
                                else
                                {
                                    Mod.PexReader.PexLinks.Add(GetItem.Key, CalcLineIndex);
                                }
                            }

                            this.Dispatcher.Invoke(new Action(() =>
                            {
                                TransListView.AddRowR(LineRenderer.CreateLine("Auto", P_Convert.ObjToStr(GetItem.Value.StringTableID), GetItem.Key, GetItem.Value.Source, "", GetItem.Value.Score));
                            }));
                        }

                        DataLoading = false;
                    }
                    else
                    if (Mod.Type == GameFileType.JSON)
                    {
                        foreach (var GetItem in Mod.RamCacheReader.RamLines)
                        {
                            this.Dispatcher.Invoke(new Action(() =>
                            {
                                TransListView.AddRowR(LineRenderer.CreateLine(GetItem.Type, "", GetItem.Key, GetItem.Source, GetItem.Translated, GetItem.Score));
                            }));
                        }

                        DataLoading = false;
                    }
                    else
                    if (Mod.Type == GameFileType.XML)
                    {
                        foreach (var GetItem in Mod.GetRecords<XmlStrings>())
                        {
                            this.Dispatcher.Invoke(new Action(() =>
                            {
                                TransListView.AddRowR(LineRenderer.CreateLine("XML", GetItem.Value.EDID, GetItem.Key, GetItem.Value.Source, "", 999));
                            }));
                        }

                        DataLoading = false;
                    }
                    else
                    if (Mod.Type == GameFileType.Custom)
                    {
                        var Content = Mod.ModReader.Get();

                        foreach (var GetLine in Content.Lines)
                        {
                            this.Dispatcher.Invoke(new Action(() =>
                            {
                                TransListView.AddRowR(LineRenderer.CreateLine("Custom", GetLine.Key, GetLine.Key, GetLine.Value.Data, string.Empty, 999));
                            }));
                        }

                        DataLoading = false;
                    }

                    this.Mod.Prepare();
                }

                ReadTrdWorkState = false;

                this.Dispatcher.Invoke(new Action(() =>
                {
                    TransListView.UpdateVisibleRows(true);
                }));

                this.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ContextIdle, new Action(() =>
                {
                    OnDataReloadCompleted?.Invoke();
                }));
            }
        }

        public void SyncTransStateUI()
        {
            PrimaryBar.TStop.Opacity = 0.5;

            if (Mod.StateControlCode == StateControl.Run)
            {
                PrimaryBar.Start();
                PrimaryBar.TRun.Visibility = Visibility.Collapsed;
                PrimaryBar.TStop.Visibility = Visibility.Visible;
                PrimaryBar.TCancel.Visibility = Visibility.Visible;

                ThreadInFo.Visibility = Visibility.Visible;
            }
            else
            if (Mod.StateControlCode == StateControl.Pause)
            {
                PrimaryBar.Stop();
                PrimaryBar.TStop.Opacity = 1;
                PrimaryBar.TRun.Visibility = Visibility.Collapsed;
                PrimaryBar.TStop.Visibility = Visibility.Visible;
                PrimaryBar.TCancel.Visibility = Visibility.Visible;

                ThreadInFo.Visibility = Visibility.Visible;
            }
            else
            if (Mod.StateControlCode == StateControl.Cancel || Mod.StateControlCode == StateControl.Null)
            {
                PrimaryBar.Stop();
                PrimaryBar.TRun.Visibility = Visibility.Visible;
                PrimaryBar.TStop.Visibility = Visibility.Collapsed;
                PrimaryBar.TCancel.Visibility = Visibility.Collapsed;

                ThreadInFo.Visibility = Visibility.Collapsed;
            }

            if (Mod.StateControlCode == StateControl.Run || Mod.StateControlCode == StateControl.Pause)
            {
                this._Parent.TranslateConfigView.SFrom.IsEnabled = false;
                this._Parent.TranslateConfigView.STo.IsEnabled = false;
            }
            else
            {
                this._Parent.TranslateConfigView.SFrom.IsEnabled = true;
                this._Parent.TranslateConfigView.STo.IsEnabled = true;
            }
        }

        private void ChangeTransState(object sender, MouseButtonEventArgs e)
        {
            bool IsKeep = false;
            bool CallSuccess = false;
            if (TransListView != null)
            {
                if (TransListView.Rows > 0)
                {
                    if (sender is Border)
                    {
                        Border ButtonHandle = (Border)sender;

                        string GetButtonName = ButtonHandle.Name;

                        switch (GetButtonName)
                        {
                            case "TRun":
                                {
                                    if (PrimaryBar.Title.StartsWith("STRINGS("))
                                    {
                                        if (EngineDispatcher.GetFrom()?.Name == EngineDispatcher.GetTo()?.Name)
                                        {
                                            MessageBoxExtend.Show(this._Parent, "Msg", "The source language and target language cannot be the same!", PreviewDialogSeverity.Warning);
                                            CallSuccess = false;

                                            ShowLocalEngineSettingView();
                                            return;
                                        }

                                        if (!NIM_Engine.CheckAvailableNodes())
                                        {
                                            MessageBoxExtend.Show(this._Parent, "Msg", "Please enable at least one translation platform node.", PreviewDialogSeverity.Warning);
                                            CallSuccess = false;

                                            if (!_Parent.IsNodeExpanded)
                                            {
                                                _Parent.SyncAnimation();
                                                _Parent.ShowNodeMenu(true);
                                                _Parent.LogView.Visibility = Visibility.Visible;
                                            }
                                            return;
                                        }

                                        for (int i = 0; i < NIMApp.EngineSetting.PlatformConfigs.Count; i++)
                                        {
                                            var Key = NIMApp.EngineSetting.PlatformConfigs.ElementAt(i).Key;
                                            if (NIMApp.EngineSetting.PlatformConfigs[Key].Enable)
                                            {
                                                NIMApp.EngineSetting.PlatformConfigs[Key].Model = string.Empty;
                                            }
                                        }

                                        PrimaryBar.TRun.Visibility = Visibility.Collapsed;

                                        Mod.StateControlCode = StateControl.Run;
                                        CallSuccess = true;
                                        IsKeep = false;
                                    }
                                }
                                break;
                            case "TStop":
                                {
                                    if (PrimaryBar.TStop.Opacity == 0.5)
                                    {
                                        Mod.StateControlCode = StateControl.Pause;
                                        CallSuccess = true;
                                    }
                                    else
                                    {
                                        if (Mod.StateControlCode == StateControl.Pause)
                                        {
                                            IsKeep = true;
                                        }

                                        Mod.StateControlCode = StateControl.Run;
                                        CallSuccess = true;
                                    }
                                }
                                break;
                            case "TCancel":
                                {
                                    Mod.StateControlCode = StateControl.Cancel;
                                    CallSuccess = true;
                                }
                                break;
                        }

                        if (CallSuccess)
                        {
                            //Mod.SyncTransState(new Action(() =>
                            //{
                            //    Application.Current.Dispatcher.Invoke(new Action(() =>
                            //    {
                            //        SyncTransStateUI();
                            //    }));
                            //}), IsKeep);
                        }
                    }
                }
            }
            if (!CallSuccess)
            {
                MessageBoxExtend.Show(this._Parent, "Msg", "Batch translation is not possible at the current state.\nPlease wait until the file loading is finished.", PreviewDialogSeverity.Information);
            }
        }

        private void AutoSpeak_Click(object sender, RoutedEventArgs e)
        {
            if (AutoSpeak.IsChecked == true)
            {
                NIMApp.SelfSetting.AutoSpeak = true;
            }
            else
            {
                NIMApp.SelfSetting.AutoSpeak = false;
            }
        }

        private void ReplaceStr(object sender, MouseButtonEventArgs e)
        {
            var ReplaceWin = new ReplaceWin(this);
            ReplaceWin.Owner = NIMApp.WorkWin;
            ReplaceWin.Show();
        }


        private string LastUntranslatedKey = null;
        private void EnableHotKey_MouseDown(object sender, MouseButtonEventArgs e)
        {
            _AutoLoop = !_AutoLoop;

            LastUntranslatedKey = null;

            if (_AutoLoop)
            {
                SetHotKeyDot(true);
                NextAutoEnable = 1;

                NIMApp.SelfSetting.TableAuto = true;
                NIMApp.SelfSetting.SaveConfig();
            }
            else
            {
                SetHotKeyDot(false);
                NextAutoEnable = 0;

                NIMApp.SelfSetting.TableAuto = false;
                NIMApp.SelfSetting.SaveConfig();
            }

            e.Handled = true;
        }

        private void ExportToDsd_Click(object sender, RoutedEventArgs e)
        {
            if (TransListView != null)
            {
                if (Mod.Type == GameFileType.ESP && TransListView.Rows > 0)
                {
                    if (Mod.EspReader.Records != null)
                    {
                        var GetWritePath = DataHelper.ShowSaveFileDialog(Mod.FileName + ".json", "DSD (*.json)|*.json");

                        var DSDFile = DSDConverter.RecordsToDSDFile(Mod);
                        if (DSDFile != null)
                        {
                            if (DSDFile.DSDItems.Count > 0)
                            {
                                List<DSDItem> DSDItems = new List<DSDItem>();
                                DSDItems = DSDFile.DSDItems;
                                string GetJson = JsonConvert.SerializeObject(DSDItems, Formatting.Indented);

                                if (File.Exists(GetWritePath))
                                {
                                    File.Delete(GetWritePath);
                                }
                                DataHelper.WriteFile(GetWritePath, Encoding.UTF8.GetBytes(GetJson));
                            }
                        }
                    }
                }
                else
                {
                    MessageBoxExtend.Show(this._Parent, "Msg", "The current file does not support exporting to DSD format.", ApplicationLayer.PreviewDialogSeverity.Information);
                }
            }
        }
        public void UPDateFile(bool CanSetSource)
        {
            if (TransListView != null)
            {
                for (int i = 0; i < TransListView.Rows; i++)
                {
                    TransListView.RealLines[i].SyncData(Mod, out bool IsCloud);

                    string GetKey = TransListView.RealLines[i].Key;

                    string GetTransText = TransListView.RealLines[i].Translated;

                    if (CanSetSource)
                    {
                        if (string.IsNullOrEmpty(GetTransText))
                        {
                            GetTransText = TransListView.RealLines[i].Source;
                        }
                    }

                    TranslatorHub.TryGetLink(out P_Dict<string, P_String> LinkRef);
                    var Link = LinkRef;
                    Link[GetKey] = new P_String(GetTransText, P_StringType.App);
                }
            }
        }

        private void ExportToRamCache_Click(object sender, RoutedEventArgs e)
        {
            if (TransListView != null)
            {
                if (TransListView.Rows > 0)
                {
                    var GetWritePath = DataHelper.ShowSaveFileDialog(Mod.FileName + "_C.Json", "RamCache (*.Json)|*.Json");

                    UPDateFile(false);

                    string GetJson = JsonConvert.SerializeObject(TransListView.RealLines, Formatting.Indented);

                    if (GetWritePath != null)
                    {
                        if (GetWritePath.Trim().Length > 0)
                        {
                            if (File.Exists(GetWritePath))
                            {
                                File.Delete(GetWritePath);
                            }
                            DataHelper.WriteFile(GetWritePath, Encoding.UTF8.GetBytes(GetJson));
                        }
                    }
                }
            }
        }

        private void GridSplitter_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
        {
            NIMApp.SelfSetting.WritingAreaHeight = WritingArea.Height.Value;
        }

        private void AutoWordCompletion_Click(object sender, RoutedEventArgs e)
        {
            if (AutoWordCompletion.IsChecked == true)
            {
                NIMApp.SelfSetting.WordCompletion = true;
            }
            else
            {
                NIMApp.SelfSetting.WordCompletion = false;
            }

            NIMApp.SelfSetting.SaveConfig();
        }

        private void ImportDSDFile_Click(object sender, RoutedEventArgs e)
        {
            var GetMap = DSDConverter.GetDSDKeysMap(this.Mod);//first Create Map

            if (GetMap != null)
            {
                var Dialog = new System.Windows.Forms.OpenFileDialog();
                Dialog.Title = "Please select a DSD file";
                Dialog.Filter = "All files|*.*";
                Dialog.Multiselect = false;

                if (Dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    string SelectedFile = Dialog.FileName;

                    if (File.Exists(SelectedFile))
                    {
                        var EffectRows = DSDConverter.DSDFileToRecords(Encoding.UTF8.GetString(DataHelper.ReadFile(SelectedFile)), GetMap, this.Mod);

                        if (EffectRows > 0)
                        {
                            MessageBoxExtend.Show(this._Parent, "DSD", $"DSD imported successfully. {EffectRows} rows affected.", PreviewDialogSeverity.Information);
                        }
                    }
                }
            }
            else
            {
                MessageBoxExtend.Show(this._Parent, "DSD", $"Unsupported mod file format.", PreviewDialogSeverity.Information);
            }
        }
        private void ImportRamCache_Click(object sender, RoutedEventArgs e)
        {
            var Dialog = new System.Windows.Forms.OpenFileDialog();
            Dialog.Title = "Please select a RamCache file";
            Dialog.Filter = "All files|*.*";
            Dialog.Multiselect = false;

            if (Dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                string SelectedFile = Dialog.FileName;

                if (File.Exists(SelectedFile))
                {
                    if (TransListView != null)
                    {
                        if (TransListView.Rows > 0)
                        {
                            string GetRamCache = Encoding.UTF8.GetString(DataHelper.ReadFile(SelectedFile));
                            List<FakeGrid> RealLines = JsonConvert.DeserializeObject<List<FakeGrid>>(GetRamCache);

                            if (RealLines != null)
                            {
                                for (int i = 0; i < RealLines.Count; i++)
                                {
                                    if (RealLines[i].Source != RealLines[i].Translated)
                                    {
                                        TranslatorHub.SetLink(RealLines[i].Key, new P_String(RealLines[i].Translated, P_StringType.App));
                                    }
                                }

                                for (int i = 0; i < TransListView.Rows; i++)
                                {
                                    TransListView.RealLines[i].SyncData(Mod, out bool IsCloud);
                                    TransListView.RealLines[i].SyncUI(TransListView);
                                }
                            }
                        }
                    }
                }
            }
        }

        private void RefreshDictionary_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (MessageBoxExtend.Show(this._Parent, "Msg", "Are you sure you want to refresh the original text record? Doing so will lose the mod's original text information.", PreviewDialogSeverity.Warning) == false)
            {
                return;
            }
            if (!RefreshDictionary.IsEnabled)
            {
                return;
            }

            new Thread(() =>
            {
                RefreshDictionary.Dispatcher.Invoke(new Action(() =>
                {
                    RefreshDictionary.IsEnabled = false;
                }));
                var FileUniqueKey = NIM_Engine.GetFileUniqueKey();

                if (FileUniqueKey > 0)
                {
                    int CallFuncCount = 0;

                    string SetPath = NIMApp.GetFullPath(@"\Library\" + NIM_Engine.LastLoadFileName + ".Json");

                    if (File.Exists(SetPath))
                    {
                        File.Delete(SetPath);

                        CallFuncCount++;
                    }

                    Mod.OriginalDictionaryReader.Dictionary.Clear();

                    if (TransListView != null)
                    {
                        TransListView.QuickRefresh(Mod);
                    }

                    MessageBoxExtend.Show(this._Parent, "Msg", "Original source text has been refreshed from the current file.", ApplicationLayer.PreviewDialogSeverity.Information);
                }

                RefreshDictionary.Dispatcher.Invoke(new Action(() =>
                {
                    RefreshDictionary.IsEnabled = true;
                }));
            }).Start();
        }



        public SearchData CurrentSearchData = new SearchData();
        public void QuickSearch(bool MatchCase, bool FuzzyMatch)
        {
            if (SearchBox.Text.Trim().Length > 0)
            {
            NextSearch:
                string FristChar = SearchBox.Text.Substring(0, 1);

                if (!CurrentSearchData.FristChar.Equals(FristChar))
                {
                    CurrentSearchData.KeyWords.Clear();
                }

                CurrentSearchData.FristChar = FristChar;

                string SearchAny = SearchBox.Text;
                EmptyFromAndToText();

                int PreOffset = -1;
                int Complete = 0;
                string GetKey = "";

                StringComparison ComparisonType = MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

                Func<string, bool> IsTextMatch = (Text) =>
                {
                    if (string.IsNullOrEmpty(Text)) return false;

                    if (FuzzyMatch)
                    {
                        return Text.IndexOf(SearchAny, ComparisonType) >= 0;
                    }
                    else
                    {
                        return Text.Equals(SearchAny, ComparisonType);
                    }
                };

                for (int i = 0; i < TransListView.RealLines.Count; i++)
                {
                    if ((TransListView.RealLines[i].Key != null && TransListView.RealLines[i].Key.Equals(SearchAny, ComparisonType)) ||
                        IsTextMatch(TransListView.RealLines[i].Source) ||
                        IsTextMatch(TransListView.RealLines[i].Translated))
                    {
                        GetKey = TransListView.RealLines[i].Key;

                        if (CurrentSearchData.KeyWords.ContainsKey(SearchAny))
                        {
                            PreOffset = CurrentSearchData.KeyWords[SearchAny];
                        }
                        else
                        {
                            PreOffset = -1;
                            CurrentSearchData.KeyWords.Add(SearchAny, PreOffset);
                        }

                        if (i > PreOffset)
                        {
                            TransListView.Goto(GetKey);
                            CurrentSearchData.KeyWords[SearchAny] = i;
                            Complete = 1;
                            break;
                        }
                    }
                }

                if (PreOffset != -1 && Complete == 0 && CurrentSearchData.KeyWords.Count > 0)
                {
                    CurrentSearchData.KeyWords.Remove(SearchAny);
                    goto NextSearch;
                }
                else
                {
                    Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
                    {
                        SearchBox.Focus();
                    }));
                }
            }
        }

        private void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (sender is TextBox TextBox)
                {
                    var MatchCaseBtn = TextBox.Template.FindName("IsMatchWholeWordBtn", TextBox) as System.Windows.Controls.Primitives.ToggleButton;
                    var FuzzyMatchBtn = TextBox.Template.FindName("IsMatchWildcardBtn", TextBox) as System.Windows.Controls.Primitives.ToggleButton;

                    bool MatchCase = MatchCaseBtn?.IsChecked ?? false;
                    bool FuzzyMatch = FuzzyMatchBtn?.IsChecked ?? true;

                    QuickSearch(MatchCase, FuzzyMatch);
                }
            }
        }

        private void ShowLocalEngineSettingView()
        {
            this._Parent.TranslateConfigView.Owner = this._Parent;
            this._Parent.TranslateConfigView.Init();
            this._Parent.TranslateConfigView.Show();
        }

        private void SyncColumnWidth(object sender, MouseButtonEventArgs e)
        {
            SyncColumnWidth();
        }

        public void SyncColumnWidth()
        {
            var Cols = TransViewHeader.ColumnDefinitions;
            var Snapshot = this.TransListView.VisibleRows;

            for (int i = 0; i < Snapshot.Count; i++)
            {
                Snapshot[i].View.SyncColumnWidth(Cols);
            }
        }

        private void TestAll_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            for (int i = 0; i < TransListView.RealLines.Count; i++)
            {
                TransListView.RealLines[i].Translated = TransListView.RealLines[i].Source + "(" + i.ToString() + ")";

                TranslatorHub.TryGetLink(out P_Dict<string, P_String> LinkRef);
                var Link = LinkRef;
                Link[TransListView.RealLines[i].Key] = new P_String(TransListView.RealLines[i].Translated, P_StringType.System);

                TransListView.RealLines[i].SyncUI(TransListView);
            }
        }

        private void Traditional_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            new TraditionalConvert(this).Show();
        }

        public void CheckCanClearCache(out bool Check)
        {
            if ((CloudTranslationCache.IsChecked == true || UserTranslationCache.IsChecked == true) == false)
            {
                Check = false;
                ClearCacheR.Opacity = 0.5;
                ClearCacheR.Cursor = null;
                ShowDataBaseR.Opacity = 0.5;
                ShowDataBaseR.Cursor = Cursors.Hand;
            }
            else
            {
                Check = true;
                ClearCacheR.Opacity = 1;
                ClearCacheR.Cursor = Cursors.Hand;
                ShowDataBaseR.Opacity = 1;
                ShowDataBaseR.Cursor = Cursors.Hand;
            }
        }

        public bool CacheViewIsShow = false;
        private void ManageCache_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (Mod.State != GameFileState.Load)
            {
                MessageBoxExtend.Show(this._Parent, "Msg", "Only currently open files can have their cache cleared.", ApplicationLayer.PreviewDialogSeverity.Information);
                return;
            }

            CheckCanClearCache(out bool Check);

            ClearCacheView.Visibility = Visibility.Visible;
            Mask.Visibility = Visibility.Visible;
            CacheViewIsShow = true;
        }


        private void FindNpc_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            NPCFinder NNPCFinder = new NPCFinder(Mod);
            NNPCFinder.Owner = _Parent;
            NNPCFinder.Show();
        }

        private void SpeakFromStr(object sender, MouseButtonEventArgs e)
        {
            SpeechHelper.TryPlaySound(EngineDispatcher.GetFrom(), FromStr.Text);
        }

        private void SpeakToStr(object sender, MouseButtonEventArgs e)
        {
            SpeechHelper.TryPlaySound(EngineDispatcher.GetTo(), ToStr.Text);
        }
        private void UPSelecter_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            TransListView?.UP();
        }

        private void DownSelecter_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            TransListView?.Down();
        }

        private void ClearToStr(object sender, MouseButtonEventArgs e)
        {
            ToStr.Text = string.Empty;
        }

        private void CloneFromStr(object sender, MouseButtonEventArgs e)
        {
            if (ToStr.Text.Length == 0)
            {
                ToStr.Text = FromStr.Text;
            }
        }

        private void NextAuto_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            NextAuto();
        }

        public void RestorePreviousHistory()
        {
            var SelectIDs = GetSelectRecordHistoryKey();

            if (SelectIDs == null) return;

            if (SelectIDs.Count > 0)
            {
                List<int> PreviousIDs = HistoryDBCache.GetPreviousIDs(NIM_Engine.GetFileUniqueKey(), SelectIDs[0]);

                if (PreviousIDs.Count == 0) return;

                //Points to the current node.
                HistoryDBCache.SelectID(NIM_Engine.GetFileUniqueKey(), PreviousIDs[0]);

                RestoreRecordHistory(PreviousIDs, false);
                //must redirect to the affected line; otherwise, the user won't know where they've been rolled back to.
                var Current = HistoryDBCache.IDToHistoryItem(NIM_Engine.GetFileUniqueKey(), PreviousIDs[0]);
                if (Current != null)
                {
                    if (!this.TransListView.IsKeyInViewport(Current.Key))
                    {
                        this.TransListView.Goto(Current.Key);
                    }
                }
            }
        }

        public void RestoreNextHistory()
        {
            var SelectIDs = GetSelectRecordHistoryKey();

            if (SelectIDs == null) return;

            if (SelectIDs.Count > 0)
            {
                List<int> NextIDs = HistoryDBCache.GetNextIDs(NIM_Engine.GetFileUniqueKey(), SelectIDs[0]);

                if (NextIDs.Count == 0) return;

                HistoryDBCache.SelectID(NIM_Engine.GetFileUniqueKey(), NextIDs[0]);

                RestoreRecordHistory(NextIDs, true);

                var Current = HistoryDBCache.IDToHistoryItem(NIM_Engine.GetFileUniqueKey(), NextIDs[0]);
                if (Current != null)
                {
                    if (!this.TransListView.IsKeyInViewport(Current.Key))
                    {
                        this.TransListView.Goto(Current.Key);
                    }
                }
            }
        }

        WordCompletionManager CompletionManager = null;
        public void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Tab)
            {
                if (CompletionManager != null && CompletionManager.IsCompletionActive)
                {
                    return;
                }

                if (TransView.IsHitTestVisible == true)
                {
                    e.Handled = true;

                    if (NextAutoEnable == 0)
                    {
                        TransListView?.Down();
                    }
                    else
                    {
                        NextAuto();
                    }
                }

                return;
            }
            if (e.Key == Key.F2)
            {
                e.Handled = true;

                if (NIMApp.SelfSetting.ViewMode == "Normal")
                {
                    ApplyTranslatedText();
                    ReSetHistoryPointer();
                    MultiWindowController.HistoryWin?.RefreshData();
                }

                return;
            }
            if (e.Key == Key.F1)
            {
                e.Handled = true;

                if (NIMApp.SelfSetting.ViewMode == "Normal")
                {
                    if (!NIM_Engine.CheckAvailableNodes())
                    {
                        MessageBoxExtend.Show(this._Parent, "Msg", "Please enable at least one translation platform node.", PreviewDialogSeverity.Warning);
                        return;
                    }

                    TranslateCurrent();
                    ReSetHistoryPointer();
                    MultiWindowController.HistoryWin?.RefreshData();
                }

                return;
            }

            if (e.Key == Key.Up && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                RestorePreviousHistory();
                return;
            }

            if (e.Key == Key.Down && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                RestoreNextHistory();
                return;
            }
        }

        public List<int> GetSelectRecordHistoryKey()
        {
            int FileUniqueKey = NIM_Engine.GetFileUniqueKey();

            var IDs = HistoryDBCache.GetSelectIDs(FileUniqueKey);

            if (IDs.Count == 0)
            {
                var ID = HistoryDBCache.GetLastID(FileUniqueKey);
                if (ID <= 0)
                {
                    return null;
                }
                else
                {
                    IDs.Add(ID);
                }
            }

            return IDs;
        }

        public void RestoreRecordHistory(List<int> GetIDs, bool IsNext)
        {
            if (GetIDs.Count > 0)
            {
                List<string> UPDateKeys = new List<string>();
                for (int i = 0; i < GetIDs.Count; i++)
                {
                    var GetHistoryItem = HistoryDBCache.IDToHistoryItem(NIM_Engine.GetFileUniqueKey(), GetIDs[i]);

                    var Row = this.TransListView.KeyToFakeGrid(GetHistoryItem.Key);

                    Row.SyncData(this.Mod, out bool IsCloud);

                    if (IsCloud)
                    {
                        CloudDBCache.DeleteCache(GetHistoryItem.FileUniqueKey, GetHistoryItem.Key, EngineDispatcher.GetTo());
                    }
                    else
                    {
                        LocalDBCache.DeleteCache(GetHistoryItem.FileUniqueKey, GetHistoryItem.Key, EngineDispatcher.GetTo());
                    }

                    TranslatorHub.TryGetLink(out P_Dict<string, P_String> Link);

                    string NewText = "";

                    NewText = GetHistoryItem.CurrentText;
                    Link[GetHistoryItem.Key] = new P_String(GetHistoryItem.CurrentText, P_StringType.System, GetHistoryItem.RangeID);

                    Row.Translated = NewText;

                    UPDateKeys.Add(GetHistoryItem.Key);
                }

                for (int i = 0; i < this.TransListView.Rows; i++)
                {
                    if (UPDateKeys.Contains(this.TransListView.RealLines[i].Key))
                    {
                        this.TransListView.RealLines[i].SyncData(this.Mod, out bool IsCloud);
                        this.TransListView.RealLines[i].SyncUI(this.TransListView);
                    }
                }

                MultiWindowController.HistoryWin?.RefreshData();
            }
        }

        public void CanEditTransView(bool Check)
        {
            this.Dispatcher.Invoke(new Action(() =>
            {
                TransView.IsHitTestVisible = Check;
            }));
        }

        public void ShowClearToStrButton(bool Enable)
        {
            UIHelper.ShowButton(ClearToStrButton, Enable);
        }

        private void CancelTranslatedText(object sender, MouseButtonEventArgs e)
        {
            EmptyFromAndToText();

            UIHelper.ShowButton(CancelBtn, false);
            UIHelper.ShowButton(ApplyBtn, false);

            ShowClearToStrButton(false);
        }

        public void ApplyTranslatedText()
        {
            if (TransListView != null)
            {
                if (LastSetKey.Trim().Length > 0)
                {
                    var GetGrid = TransListView.KeyToFakeGrid(LastSetKey);

                    if (GetGrid != null)
                    {
                        GetGrid.SyncData(Mod, out bool IsCloud);

                        GetGrid.Translated = ToStr.Text;

                        TranslatorHub.TryGetLink(out P_Dict<string, P_String> Link);

                        try
                        {
                            var To = EngineDispatcher.GetTo();
                            if (CloudDBCache.FindCache(NIM_Engine.GetFileUniqueKey(), GetGrid.Key, To).Equals(GetGrid.Translated))
                            {
                                LocalDBCache.DeleteCache(NIM_Engine.GetFileUniqueKey(), GetGrid.Key, To);

                                Link[GetGrid.Key] = new P_String(GetGrid.Translated, P_StringType.User);


                            }
                            else
                            {
                                Link[GetGrid.Key] = new P_String(GetGrid.Translated, P_StringType.User);
                            }
                        }
                        catch { }

                        GetGrid.SyncUI(TransListView);
                        //DeFine.ExtendWin.SetOriginal(GetGrid.SourceText, DeFine.WorkingWin.GlobalEspReader.StringsReader.QueryData(GetGrid.Key));
                    }

                    UIHelper.ShowButton(ApplyBtn, false);
                }
            }
        }

        private void ApplyTranslatedText(object sender, MouseButtonEventArgs e)
        {
            ApplyTranslatedText();
            ReSetHistoryPointer();
            MultiWindowController.HistoryWin?.RefreshData();
        }

        private void Translate_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!NIM_Engine.CheckAvailableNodes())
            {
                MessageBoxExtend.Show(this._Parent, "Msg", "Please enable at least one translation platform node.", ApplicationLayer.PreviewDialogSeverity.Information);
                return;
            }

            TranslateCurrent();
            ReSetHistoryPointer();
            MultiWindowController.HistoryWin?.RefreshData();
        }


        public object TranslateLocker = new object();
        public Thread TranslateTrd = null;
        private CancellationTokenSource TranslateCTS = null;

        public bool SingleTrans = false;
        public void TranslateCurrent()
        {
            Mod.SetProtectedPatterns();

            lock (TranslateLocker)
            {
                if (TransListView == null)
                {
                    return;
                }

                if (!P_Convert.ObjToStr(TranslateBtnFont.Content).Equals("Translate"))
                {
                    TranslateCTS?.Cancel();
                    TranslateCTS = null;

                    InteractiveView.CloseAll();

                    ResetTranslateState();
                    return;
                }

                FakeGrid QueryGrid = TransListView.KeyToFakeGrid(LastSetKey);

                if (QueryGrid == null || TranslateCTS != null || TranslatorHub.IsNull())
                {
                    return;
                }

                QueryGrid.SyncData(Mod, out bool IsCloud);

                if (QueryGrid.Translated.Length > 0)
                {
                    CloudDBCache.DeleteCache(NIM_Engine.GetFileUniqueKey(), QueryGrid.Key, EngineDispatcher.GetTo());
                }

                string Emotion = "";

                if (Mod.Type == GameFileType.ESP)
                {
                    Emotion = Mod.EspReader.QueryEmotion(Mod.EspReader.Records[QueryGrid.Key]);
                }

                BaseUnit SetUnit = new BaseUnit(NIM_Engine.GetFileUniqueKey(), QueryGrid.Key, QueryGrid.Type, QueryGrid.Source, QueryGrid.Translated, Emotion, 100);
                SetUnit.Translated = string.Empty;

                var Cts = new CancellationTokenSource();
                TranslateCTS = Cts;

                SingleTrans = true;
                CanEditTransView(false);
                TranslateBtnFont.Content = "Translating..." + "(Click to cancel)";
                ThreadInFo.Visibility = Visibility.Visible;

                EngineDispatcher.TranslateAsync(new UnitGroup(SetUnit), (IsSuccess, Result) =>
                {
                    bool IsCurrent = TranslateCTS == Cts;
                    Cts.Dispose();

                    if (!IsCurrent)
                    {
                        return;
                    }

                    TranslateCTS = null;

                    if (IsSuccess)
                    {
                        ToStr.Text = Result.GetFirst().Translated;
                    }

                    ResetTranslateState();
                }, Cts.Token);
            }
        }

        private void ResetTranslateState()
        {
            SingleTrans = false;
            CanEditTransView(true);
            TranslateBtnFont.Content = "Translate";
            ThreadInFo.Visibility = Visibility.Collapsed;
        }

        public void NextAuto()
        {
            var Lines = TransListView?.RealLines;
            if (Lines == null) return;

            int StartIndex = 0;
            if (LastUntranslatedKey != null)
            {
                int LastIndex = Lines.FindIndex(l => l.Key == LastUntranslatedKey);
                if (LastIndex >= 0)
                    StartIndex = LastIndex + 1;
            }

            int Total = Lines.Count;
            for (int Offset = 0; Offset < Total; Offset++)
            {
                int i = (StartIndex + Offset) % Total;

                var GetLine = Lines[i];
                Lines[i].SyncData(Mod, out bool IsCloud);

                if ((GetLine.Source + GetLine.RealSource).Trim().Length > 0)
                {
                    if (P_Language.Detect(GetLine.Source, LanguageDetectMode.Line).Name != EngineDispatcher.GetTo().Name)
                    {
                        if (GetLine.Translated.Length == 0 && (new TranslationPreprocessor().IsOnlySymbolsAndSpaces(GetLine.Source + GetLine.RealSource)) == false)
                        {
                            if (Lines[i].Score > 0)
                            {
                                LastUntranslatedKey = Lines[i].Key;
                                TransListView.Goto(Lines[i].Key);
                                return;
                            }
                        }
                    }
                }
            }

            LastUntranslatedKey = null;
        }


        private bool _IsUpdating = false;
        private void TransTargetType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_IsUpdating) return;

            string GetSelectValue = P_Convert.ObjToStr((sender as ComboBox).SelectedValue);

            if (GetSelectValue.Trim().Length > 0)
            {
                SelectSig(GetSelectValue);
            }
        }

        public void SelectSig(string Sig, Action Callback = null)
        {
            this.Dispatcher.Invoke(new Action(() =>
            {
                _IsUpdating = true;

                TypeSelector.SelectedValue = Sig;

                this.CurrentSig = Sig;

                if (Callback != null)
                {
                    OnDataReloadCompleted = new Action(() =>
                    {
                        this.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Render, Callback);
                    });
                }
                else
                {
                    OnDataReloadCompleted = null;
                }

                ReloadData();

                _IsUpdating = false;
            }));
        }

        public void EnableNormalModel()
        {
            NIMApp.SelfSetting.ViewMode = "Normal";
            NormalModel.Style = (Style)this.FindResource("ModelSelected");
            QuickModel.Style = (Style)this.FindResource("ModelUnSelected");

            NormalModelBlock.Visibility = Visibility.Visible;
            QuickModelBlock.Visibility = Visibility.Collapsed;

            ReloadData(true, true);

            double AutoHeight = NIMApp.SelfSetting.WritingAreaHeight;

            if (AutoHeight < 100)
            {
                AutoHeight = 300;
            }
            WritingArea.Height = new GridLength(AutoHeight, GridUnitType.Pixel);
            SplictLine.Height = new GridLength(3.5, GridUnitType.Pixel);
        }

        public void EnableQuickModel()
        {
            NIMApp.SelfSetting.ViewMode = "Quick";
            NormalModel.Style = (Style)this.FindResource("ModelUnSelected");
            QuickModel.Style = (Style)this.FindResource("ModelSelected");

            NormalModelBlock.Visibility = Visibility.Collapsed;
            QuickModelBlock.Visibility = Visibility.Visible;

            ReloadData(true, true);

            WritingArea.Height = new GridLength(0, GridUnitType.Pixel);
            SplictLine.Height = new GridLength(0, GridUnitType.Pixel);
        }

        private void NormalModel_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            EnableNormalModel();
        }
        private void QuickModel_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            EnableQuickModel();
        }

        private void ToStr_TextChanged(object sender, EventArgs e)
        {
            if (ToStr.Text.Length > 0)
            {
                ShowClearToStrButton(true);
                UIHelper.ShowButton(ApplyBtn, true);
            }
            else
            {
                ShowClearToStrButton(false);
            }

            UIHelper.ShowButton(ApplyBtn, true);
        }

        private void ShowDataBaseR_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            bool? GetCloudTranslationCache = CloudTranslationCache.IsChecked;
            bool? GetUserTranslationCache = UserTranslationCache.IsChecked;

            var To = EngineDispatcher.GetTo().Code;
            int Key = NIM_Engine.GetFileUniqueKey();
            if (GetCloudTranslationCache == true)
            {
                var CloudTrans = new DataBaseView();
                CloudTrans.Show();
                CloudTrans.QueryFirst($"Select * From CloudTranslation Where [FileUniqueKey] = {Key} And [To] = '{To}' Limit 100000");
            }

            if (GetUserTranslationCache == true)
            {
                var UserTranslation = new DataBaseView();
                UserTranslation.Show();
                UserTranslation.QueryFirst($"Select * From LocalTranslation Where [FileUniqueKey] = {Key} And [To] = '{To}' Limit 100000");
            }
        }

        public void UPDateUI()
        {
            Application.Current.Dispatcher.Invoke(new Action(() =>
            {
                EmptyFromAndToText();

                //Mod.P_Translator.GetLink().Clear();???

                if (TransListView != null)
                {
                    if (TransListView.Rows > 0)
                    {
                        TransListView.QuickRefresh(Mod);
                    }
                }
            }));
        }

        public Thread ClearCacheTrd = null;
        private void ClearCacheR_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            CheckCanClearCache(out bool Check);
            if (Check)
            {
                if (MessageBoxExtend.Show(this._Parent, "Waring", "Are you sure you want to clear the database records? Doing so will lose all translated content. (Note: Under no circumstances should you click this button arbitrarily.)", PreviewDialogSeverity.Warning) == false)
                {
                    return;
                }

                if (TransListView != null)
                {
                    if (TransListView.Rows > 0)
                    {
                        if (P_Convert.ObjToStr(ClearCacheRButton.Content).Equals("Clear Cache"))
                        {
                            if (ClearCacheTrd == null)
                            {
                                bool? GetCloudTranslationCache = CloudTranslationCache.IsChecked;
                                bool? GetUserTranslationCache = UserTranslationCache.IsChecked;

                                ClearCacheTrd = new Thread(() =>
                                {
                                    try
                                    {
                                        ClearCacheRButton.Dispatcher.Invoke(new Action(() =>
                                        {
                                            ClearCacheRButton.Content = "Clearing Cache...";
                                        }));

                                        Mod.CancelTranslationWork();

                                        int CallFuncCount = 0;
                                        if (GetCloudTranslationCache == true)
                                        {
                                            if (CloudDBCache.ClearCloudCache(NIM_Engine.GetFileUniqueKey()))
                                            {
                                                TranslatorHub.Execute(TranslatorCommand.Close);
                                                TranslatorHub.CreateInstance();

                                                NIM_Engine.LocalDB?.Vacuum();
                                                CallFuncCount++;
                                            }
                                        }
                                        if (GetUserTranslationCache == true)
                                        {
                                            LocalDBCache.ClearLocalCache(NIM_Engine.GetFileUniqueKey());
                                            {
                                                NIM_Engine.LocalDB?.Vacuum();
                                                CallFuncCount++;
                                            }

                                            ToStr.Dispatcher.Invoke(new Action(() =>
                                            {
                                                ToStr.Text = "";
                                            }));
                                        }

                                        UPDateUI();
                                    }
                                    catch
                                    {

                                    }

                                    ClearCacheRButton.Dispatcher.Invoke(new Action(() =>
                                    {
                                        ClearCacheRButton.Content = "Clear Cache";
                                    }));

                                    ClearCacheTrd = null;
                                });

                                ClearCacheTrd.Start();
                            }
                        }
                    }
                }
            }
        }

        private void UserTranslationCache_Click(object sender, RoutedEventArgs e)
        {
            if (UserTranslationCache.IsChecked == true)
            {
                NIMApp.SelfSetting.CanClearUserInputTranslationCache = true;
            }
            else
            {
                NIMApp.SelfSetting.CanClearUserInputTranslationCache = false;
            }

            CheckCanClearCache(out bool Check);
        }

        private void CloudTranslationCache_Click(object sender, RoutedEventArgs e)
        {
            if (CloudTranslationCache.IsChecked == true)
            {
                NIMApp.SelfSetting.CanClearCloudTranslationCache = true;
            }
            else
            {
                NIMApp.SelfSetting.CanClearCloudTranslationCache = false;
            }

            CheckCanClearCache(out bool Check);
        }

        private void ClearCacheViewClose_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            ClearCacheView.Visibility = Visibility.Collapsed;
            Mask.Visibility = Visibility.Collapsed;
            CacheViewIsShow = false;
        }

        public int GlobalTransCount = 0;
        public void GetGlobalTransCount()
        {
            if (Mod.Type == GameFileType.ESP)
            {
                if (P_Convert.ObjToStr(TypeSelector.SelectedValue).Equals("ALL"))
                {
                    if (TransListView != null)
                        GlobalTransCount = TransListView.RealLines.Count;
                }
            }
            else
            {
                if (TransListView != null)
                    GlobalTransCount = TransListView.RealLines.Count;
            }
        }

        public void SyncTranslationStatus()
        {
            this.Dispatcher.Invoke(delegate ()
            {
                this.CalcStatistics();
            });
        }
        public void CalcStatistics()
        {
            //try
            //{
            //    int ModifyCount = 0;

            //    bool FromCore = false;
            //    var GetBatchCore = Mod?.P_Translator?.GetAggregationTranslator();
            //    if (GetBatchCore != null)
            //    {
            //        if (GetBatchCore.Container != null && GetBatchCore.State == TranslationRunState.Running && !SingleTrans)
            //        {
            //            ModifyCount = (GetBatchCore.BaseTranslatedCount + GetBatchCore.TranslatedCount);

            //            if (ModifyCount > this.TransListView.RealLines.Count)
            //            {
            //                ModifyCount = this.TransListView.RealLines.Count;
            //            }

            //            FromCore = true;
            //        }

            //    }

            //    if (!FromCore)
            //    {
            //        ModifyCount = NIM_Engine.CalcTranslatedCount(0,NIMApp.SelfSetting.TargetLanguage);
            //    }

            //    this.Dispatcher.Invoke(new Action(() =>
            //    {
            //        if (Mod != null)
            //            if (Mod.P_Translator.GetAggregationTranslator() != null)
            //            {
            //                var BatchCore = Mod.P_Translator.GetAggregationTranslator();
            //                if (ModifyCount > 0 && BatchCore.State == TranslationRunState.Running)
            //                {
            //                    PrimaryBar.Start();
            //                }
            //                else
            //                {
            //                    PrimaryBar.Stop();
            //                }

            //                if ((BatchCore.State == TranslationRunState.Running) || SingleTrans)
            //                {
            //                    int Current = BatchCore.GetWorkingThreadCount();

            //                    if (SingleTrans)
            //                    {
            //                        ThreadInFo.Content = string.Format("Thread(Current:{0},Max:{1})", Current + 1, NIMApp.EngineSetting.MaxThreadCount + 1);
            //                    }
            //                    else
            //                    {
            //                        ThreadInFo.Content = string.Format("Thread(Current:{0},Max:{1})", Current, NIMApp.EngineSetting.MaxThreadCount);
            //                    }
            //                }
            //                else
            //                if (BatchCore.State == TranslationRunState.Paused)
            //                {
            //                    ThreadInFo.Content = string.Format("Thread(Current:0,Max:{0})", NIMApp.EngineSetting.MaxThreadCount);
            //                }
            //            }
            //            else
            //            {
            //                if (SingleTrans)
            //                {
            //                    ThreadInFo.Content = string.Format("Thread(Current:{0},Max:{1})", 1, NIMApp.EngineSetting.MaxThreadCount + 1);
            //                }
            //            }

            //        if (TransListView != null)
            //        {
            //            GetGlobalTransCount();

            //            if (ReadTrdWorkState)
            //            {
            //                if (Mod.StateControlCode == StateControl.Cancel || Mod.StateControlCode == StateControl.Null)
            //                {
            //                    PrimaryBar.Title = string.Format("Loading({0}/{1})", ModifyCount, GlobalTransCount);
            //                }

            //                TypeSelector.Opacity = 0.5;
            //                TypeSelector.IsEnabled = false;

            //                ViewModel.Opacity = 0.5;
            //                ViewModel.IsHitTestVisible = false;
            //            }
            //            else
            //            {
            //                if (Mod.StateControlCode == StateControl.Cancel || Mod.StateControlCode == StateControl.Null)
            //                {
            //                    PrimaryBar.Title = string.Format("STRINGS({0}/{1})", ModifyCount, GlobalTransCount);
            //                }

            //                TypeSelector.Opacity = 1;
            //                TypeSelector.IsEnabled = true;

            //                ViewModel.Opacity = 1;
            //                ViewModel.IsHitTestVisible = true;
            //            }

            //            PrimaryBar.SetProgress(ModifyCount, GlobalTransCount);
            //        }
            //    }));
            //}
            //catch { }
        }

        public void CancelBatchTranslation()
        {
            try
            {
                Mod.StateControlCode = StateControl.Cancel;
                //Mod.SyncTransState(
                //new Action(() =>
                //{
                //    Application.Current.Dispatcher.Invoke(new Action(() =>
                //    {
                //        this.SyncTransStateUI();
                //    }));
                //})
                //, false);
            }
            catch
            {
            }
        }

        public volatile bool CanExitSyncTrd = false;
        public Thread SyncTrd = null;
        public void DisposeAny()
        {
            CanExitSyncTrd = true;
            SyncTrd?.Abort();
            SyncTrd = null;

            GlobalTransCount = 0;

            CancelBatchTranslation();

            EmptyFromAndToText();

            TranslatorHub.Execute(TranslatorCommand.Close);

            CurrentSearchData = new SearchData();

            this.Dispatcher.Invoke(new Action(() =>
            {
                try
                {
                    SearchBox.Text = string.Empty;

                    TransListView?.Clear();

                    Mod.Close();

                    TypeSelector.Items.Clear();
                    Mod.OriginalDictionaryReader.Close();

                    FromStringsFile.Visibility = Visibility.Collapsed;

                    PrimaryBar.Stop();
                    PrimaryBar.SetProgress(0);
                }
                catch { }
            }));

            new Thread(() =>
            {
                Thread.Sleep(500);

                this.Dispatcher.Invoke(new Action(() =>
                {
                    TransListView.Clear();
                }));

                GlobalTransCount = 0;
            }).Start();

            Mod.CancelTranslationWork();

            TranslatorHub.TryGetLink(out P_Dict<string, P_String> Link);
            Link?.Clear();

            MultiWindowController.CloseHistoryWin();
        }

        private void Mask_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (CacheViewIsShow)
            {
                ClearCacheView.Visibility = Visibility.Collapsed;
                Mask.Visibility = Visibility.Collapsed;
                CacheViewIsShow = false;
            }
        }

        public bool Saving = false;
        private static object GlobalSaveLock = new object();
        private void SaveFile_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (Saving) return;

            SaveFileBtn.Opacity = 0.2;
            SaveFileBtn.IsHitTestVisible = false;

            new Thread(() =>
            {
                Saving = true;
                lock (GlobalSaveLock)
                {
                    try
                    {
                        this.Mod.Save();
                    }
                    catch (Exception Ex)
                    {
                        MessageBoxExtend.Show(this._Parent, "Error Saving File", Ex.Message, PreviewDialogSeverity.Error);
                    }
                }

                SaveFileBtn.Dispatcher.Invoke(new Action(() =>
                {
                    SaveFileBtn.IsHitTestVisible = true;
                    SaveFileBtn.Opacity = 1;
                }));

                Saving = false;
            }).Start();
        }

        private void ShowHistory(object sender, MouseButtonEventArgs e)
        {
            ShowHistory();
        }

        public void ShowHistory()
        {
            MultiWindowController.OpenHistoryWin();
        }


    }
}