using System.Windows.Controls;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Threading;
using System.Collections.Generic;
using System;
using System.Linq;
using NIMEngine.Additional;
using NIMEngine.Common;
using NIM.SkyrimManagement;
using NIMEngine.Engine.Translate;
using NIM.Controls;
using Newtonsoft.Json;

public class FakeGrid
{
    // Height is lazy: starts as a cheap estimate, becomes exact once the row is about to be realized.
    private double _Height = double.NaN;
    private bool _Measured = false;

    [JsonProperty("Height")]
    private double JsonHeight
    {
        get { return _Height; }
        set
        {
            _Height = value;
            _Measured = !double.IsNaN(value);
        }
    }

    public double Height
    {
        get
        {
            if (double.IsNaN(_Height))
            {
                _Height = CustomRow.EstimateHeight(Source);
            }
            return _Height;
        }
        set
        {
            _Height = value;
            _Measured = true;
        }
    }

    public bool IsMeasured { get { return _Measured; } }

    public void InvalidateHeight()
    {
        _Height = double.NaN;
        _Measured = false;
    }

    public string Type { get; set; } = "";
    public string Key { get; set; } = "";
    public string Source { get; set; } = "";

    public string RealSource { get; set; } = "";
    public string Translated { get; set; } = "";

    public double Score { get; set; } = 0;

    public FakeGrid()
    {
    }
    public FakeGrid(string Type, string Key, string Source, string Translated, double Score)
    {
        this.Type = Type;
        this.Key = Key;
        this.Source = Source;
        this.Translated = Translated;
        this.Score = Score;
    }

    // Old signature kept for compatibility: an explicit height counts as already measured.
    public FakeGrid(double Height, string Type, string Key, string Source, string Translated, double Score)
        : this(Type, Key, Source, Translated, Score)
    {
        this.Height = Height;
    }

    public string GetRealSource()
    {
        if (this.RealSource.Length == 0)
        {
            return this.Source;
        }

        return this.RealSource;
    }
    public string GetSource()
    {
        return this.Source;
    }

    public void SyncUI(YDListView ListViewHandle)
    {
        VisibleGrid Row = ListViewHandle.FindVisibleRow(this.Key);
        if (Row == null)
            return;

        ListViewHandle.Parent.Dispatcher.Invoke(new Action(() =>
        {
            Row.View.SetOriginal(this.Source);
            Row.View.SetTranslated(this.Translated);
        }));
    }

    // Applies (or reverts) the original-text dictionary. Returns true if the dictionary overrides this line.
    public bool ApplyDictionary(ModFile Mod)
    {
        bool FromDictionary = false;

        var FindDictionary = Mod.OriginalDictionaryReader.CheckDictionary(this.Key);

        if (FindDictionary != null)
        {
            if (!string.IsNullOrEmpty(FindDictionary.OriginalText))
            {
                if (this.Source != FindDictionary.OriginalText)
                {
                    this.RealSource = this.Source;
                    this.Source = FindDictionary.OriginalText;
                }

                FromDictionary = true;
            }
        }

        if (!FromDictionary)
        {
            if (!string.IsNullOrEmpty(this.RealSource))
            {
                if (this.Source != this.RealSource)
                {
                    this.Source = this.RealSource;
                }
            }
        }

        return FromDictionary;
    }

    public void SyncData(ModFile Mod, out bool IsCloud)
    {
        ApplyDictionary(Mod);

        IsCloud = false;
        var QueryResult = TranslatorHub.DB_QueryData(this.Key, this.Type, this.Source, false);

        if (QueryResult != null)
        {
            this.Translated = QueryResult.TransText;
            IsCloud = QueryResult.FromCloud;
        }
    }

    // Everything a row needs before it is shown. Returns true if the dictionary overrides the source.
    public bool Prepare(ModFile Mod)
    {
        bool FromDictionary = ApplyDictionary(Mod);

        bool QueryAdvanced = this.RealSource.Length > 0 &&
                             this.RealSource != this.Source &&
                             this.Source.Length > 0;

        var QueryResult = TranslatorHub.DB_QueryData(this.Key, this.Type, this.Source, QueryAdvanced);

        if (QueryResult != null && !string.IsNullOrEmpty(QueryResult.TransText))
        {
            this.Translated = QueryResult.TransText;
        }

        return FromDictionary;
    }

    public void SetFontColor(YDListView ListViewHandle, int R, int G, int B)
    {
        VisibleGrid Row = ListViewHandle.FindVisibleRow(this.Key);
        if (Row != null)
        {
            Row.View.SetFontColor(R, G, B);
        }
    }
}

public class VisibleGrid
{
    public FakeGrid Data;
    public CustomRow View;

    public VisibleGrid(FakeGrid Data, CustomRow View)
    {
        this.Data = Data;
        this.View = View;
    }
}

public class YDListView
{
    public Grid Parent = null;
    private ScrollViewer Scroll = null;
    public Canvas MainCanvas;

    public Thread UpdateTrd = null;

    public List<FakeGrid> RealLines = new List<FakeGrid>();

    // NOTE: This list is never mutated in place, it is always replaced
    // by a fresh list, so other threads enumerating the old one stay safe.
    public List<VisibleGrid> VisibleRows = new List<VisibleGrid>();

    public int Rows { get { return GetRows(); } }
    public int BufferRows = 3;
    public bool CanSet = true;

    public int SelectLineID = 0;
    public CustomRow LastSelectRow = null;

    public bool IsSearchBox = false;

    public Thread SelectLineThread = null;
    private CancellationTokenSource CancelSelectLineThread = null;
    private CancellationToken? CancelToken = null;

    // Row top positions: Tops[i] = sum of heights of rows [0, i), Tops[Count] = total height.
    private double[] Tops = new double[1];
    private int TopsCount = 0;
    private volatile bool Disposed = false;

    public delegate void LineSelected(string Key);
    public LineSelected LineSelectedEvent = null;

    public void SetSelectLine(CustomRow Row, bool UPDate)
    {
        if (LastSelectRow != null && !ReferenceEquals(LastSelectRow, Row))
        {
            LastSelectRow.SetSelected(false);
        }

        SelectLineID = P_Convert.ObjToInt(Row.Tag);

        Row.SetSelected(true);

        if (UPDate)
        {
            Row.FocusEditor();
            LineSelectedEvent?.Invoke(Row.Key);
        }

        LastSelectRow = Row;
    }

    private bool IsGridInViewport(CustomRow Row)
    {
        double GridTop = Canvas.GetTop(Row);
        double GridBottom = GridTop + Row.ActualHeight;

        double ViewTop = Scroll.VerticalOffset;
        double ViewBottom = ViewTop + Scroll.ViewportHeight;

        return GridTop >= ViewTop && GridBottom <= ViewBottom;
    }

    public VisibleGrid FindVisibleRow(string Key)
    {
        var Snapshot = VisibleRows;

        for (int i = 0; i < Snapshot.Count; i++)
        {
            if (Snapshot[i].Data.Key.Equals(Key))
            {
                return Snapshot[i];
            }
        }

        return null;
    }

    // ---------------------------------------------------------------
    //  Position helpers
    // ---------------------------------------------------------------

    private void RebuildTops()
    {
        int Count = RealLines.Count;

        if (Tops.Length < Count + 1)
        {
            Tops = new double[Math.Max(Count + 1, Tops.Length * 2)];
        }

        double Acc = 0;
        for (int I = 0; I < Count; I++)
        {
            Tops[I] = Acc;
            Acc += RealLines[I].Height;
        }
        Tops[Count] = Acc;

        TopsCount = Count;
    }

    private double GetOffset(int Index)
    {
        RebuildTops();

        if (Index < 0) Index = 0;
        if (Index > TopsCount) Index = TopsCount;

        return Tops[Index];
    }

    // Row that contains vertical position Y (binary search). Requires TopsCount > 0.
    private int FindRowAt(double Y)
    {
        int Lo = 0;
        int Hi = TopsCount - 1;

        while (Lo < Hi)
        {
            int Mid = (Lo + Hi + 1) >> 1;
            if (Tops[Mid] <= Y)
                Lo = Mid;
            else
                Hi = Mid - 1;
        }

        return Lo;
    }

    private void GetVisibleRange(double ScrollTop, double ViewHeight, out int First, out int Last)
    {
        First = 0;
        Last = -1;

        if (TopsCount == 0)
            return;

        int FirstVisibleRow = FindRowAt(ScrollTop);
        int LastVisibleRow = FindRowAt(ScrollTop + ViewHeight);

        First = Math.Max(0, FirstVisibleRow - BufferRows);
        Last = Math.Min(TopsCount - 1, LastVisibleRow + BufferRows);

        bool IsNearBottom = ScrollTop + ViewHeight >= Tops[TopsCount] - 150;
        if (IsNearBottom)
        {
            Last = TopsCount - 1;
        }
    }

    // Replaces the estimated height of not-yet-measured rows with the real one.
    // Returns true if any height actually changed.
    private bool MeasureRange(int First, int Last)
    {
        bool Changed = false;

        for (int I = First; I <= Last; I++)
        {
            FakeGrid Row = RealLines[I];
            if (Row.IsMeasured)
                continue;

            double Old = Row.Height;
            Row.Height = CustomRow.MeasureHeight(Row.Source);

            if (Math.Abs(Old - Row.Height) > 0.01)
            {
                Changed = true;
            }
        }

        return Changed;
    }

    // Call after the window width / font changed so row heights are measured again.
    public void InvalidateHeights()
    {
        for (int I = 0; I < RealLines.Count; I++)
        {
            RealLines[I].InvalidateHeight();
        }

        HotReload();
    }

    // ---------------------------------------------------------------
    //  Keyboard navigation
    // ---------------------------------------------------------------

    private void RevealSelectedLine()
    {
        var TargetLogicItem = RealLines[SelectLineID];

        CustomRow MatchRow = null;
        foreach (var G in VisibleRows)
        {
            if (G.View.Key.Equals(TargetLogicItem.Key))
            {
                MatchRow = G.View;
                break;
            }
        }

        if (MatchRow != null && IsGridInViewport(MatchRow))
        {
            SetSelectLine(MatchRow, true);
        }
        else
        {
            Scroll.ScrollToVerticalOffset(GetOffset(SelectLineID));

            Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
            {
                UpdateVisibleRows(true);

                foreach (var G in VisibleRows)
                {
                    if (G.View.Key.Equals(TargetLogicItem.Key))
                    {
                        SetSelectLine(G.View, true);
                        break;
                    }
                }
            }));
        }
    }

    public void UP()
    {
        if (RealLines.Count == 0)
            return;

        SelectLineID--;
        if (SelectLineID < 0)
            SelectLineID = RealLines.Count - 1;

        RevealSelectedLine();
    }

    public void Down()
    {
        if (RealLines.Count == 0)
            return;

        SelectLineID++;
        if (SelectLineID >= RealLines.Count)
        {
            SelectLineID = 0;
        }

        RevealSelectedLine();
    }

    private int GetRows()
    {
        return this.RealLines.Count;
    }

    public ModFile FileRef = null;
    public YDListView(ModFile File, Grid Parent)
    {
        this.FileRef = File;
        Style ScrollBarStyle = new Style(typeof(ScrollBar))
        {
            BasedOn = Parent.TryFindResource("DarkScrollBar") as Style ?? (Style)Application.Current.FindResource("for_scrollbar")
        };
        Parent.Resources.Add(typeof(ScrollBar), ScrollBarStyle);

        this.MainCanvas = new Canvas();
        this.MainCanvas.Background = null;
        this.MainCanvas.VerticalAlignment = VerticalAlignment.Top;
        this.MainCanvas.SnapsToDevicePixels = true;
        this.MainCanvas.UseLayoutRounding = true;
        this.MainCanvas.IsItemsHost = false;
        ScrollViewer OneScroll = new ScrollViewer();
        OneScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        OneScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        OneScroll.Content = MainCanvas;
        OneScroll.ScrollChanged += OnScrollChanged;

        this.Scroll = OneScroll;

        Parent.Children.Add(OneScroll);
        this.Parent = Parent;

        UpdateTrd = new Thread(() =>
        {
            while (!Disposed)
            {
                Thread.Sleep(100);

                if (CanSet && CanUpDate)
                {
                    try
                    {
                        // UpdateVisibleRows clears CanUpDate itself before it starts working,
                        // so a scroll event arriving during the update is not lost.
                        this.MainCanvas.Dispatcher.Invoke(new Action(() =>
                        {
                            UpdateVisibleRows();
                        }));
                    }
                    catch
                    {
                        CanUpDate = false;
                    }
                }
            }

        });
        UpdateTrd.IsBackground = true;
        UpdateTrd.Start();
    }

    // Stops the background polling thread. Optional, the thread is a background thread.
    public void Dispose()
    {
        Disposed = true;
    }

    public Canvas GetMainCanvas()
    {
        return this.MainCanvas;
    }

    public void HotReload()
    {
        CanSet = false;

        MainCanvas.Children.Clear();
        VisibleRows = new List<VisibleGrid>();

        MainCanvas.Dispatcher.BeginInvoke(
            DispatcherPriority.Render,
            new Action(() =>
            {
                UpdateVisibleRows(true);
                CanSet = true;
            })
        );
    }

    public void Clear()
    {
        this.SelectLineID = 0;
        this.CanSet = false;
        this.VisibleRows = new List<VisibleGrid>();
        this.LastSelectRow = null;
        this.RealLines.Clear();
        this.TopsCount = 0;
        this.MainCanvas.Children.Clear();
        this.MainCanvas.Height = 0;
        this.Scroll.ScrollToTop();
        GC.Collect();
        this.CanSet = true;
    }

    private volatile bool CanUpDate = false;
    private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        CanUpDate = true;
    }

    public void UpdateVisibleRows(bool ForceUPDate = false)
    {
        if (ForceUPDate)
        {
            CanUpDate = true;
        }

        if (!CanUpDate)
            return;

        CanUpDate = false;

        RebuildTops();

        double ScrollTop = this.Scroll.VerticalOffset;
        double ViewHeight = this.Scroll.ViewportHeight;

        int FirstIndex;
        int LastIndex;
        GetVisibleRange(ScrollTop, ViewHeight, out FirstIndex, out LastIndex);

        // Rows are measured right before their controls are created.
        if (MeasureRange(FirstIndex, LastIndex))
        {
            // Keep the row at the top of the viewport where it is, even if rows above it changed height.
            int Anchor = FindRowAt(ScrollTop);
            double InsideAnchor = ScrollTop - Tops[Anchor];

            RebuildTops();
            MainCanvas.Height = Tops[TopsCount];

            double NewTop = Tops[Anchor] + InsideAnchor;
            if (Math.Abs(NewTop - ScrollTop) > 0.5)
            {
                MainCanvas.UpdateLayout();
                Scroll.ScrollToVerticalOffset(NewTop);
                ScrollTop = NewTop;
            }

            GetVisibleRange(ScrollTop, ViewHeight, out FirstIndex, out LastIndex);
        }
        else
        {
            MainCanvas.Height = Tops[TopsCount];
        }

        for (int I = MainCanvas.Children.Count - 1; I >= 0; I--)
        {
            CustomRow Tr = MainCanvas.Children[I] as CustomRow;
            if (Tr != null && Tr.Tag is int)
            {
                int RowIndex = (int)Tr.Tag;
                if (RowIndex < FirstIndex || RowIndex > LastIndex)
                {
                    Tr.PreviewMouseLeftButtonDown -= MainGrid_PreviewMouseLeftButtonDown;
                    MainCanvas.Children.RemoveAt(I);
                }
            }
        }

        Dictionary<int, CustomRow> Existing = new Dictionary<int, CustomRow>();
        foreach (UIElement Child in MainCanvas.Children)
        {
            CustomRow Gr = Child as CustomRow;
            if (Gr != null && Gr.Tag is int)
            {
                Existing[(int)Gr.Tag] = Gr;
            }
        }

        List<VisibleGrid> NewVisible = new List<VisibleGrid>(Math.Max(0, LastIndex - FirstIndex + 1));

        for (int I = FirstIndex; I <= LastIndex; I++)
        {
            FakeGrid Row = RealLines[I];
            CustomRow View;

            if (Existing.TryGetValue(I, out View))
            {
                double Top = Tops[I];
                if (!(Math.Abs(Canvas.GetTop(View) - Top) < 0.01))
                {
                    Canvas.SetTop(View, Top);
                }
            }
            else
            {
                View = new CustomRow();
                View.Bind(FileRef, Row);
                View.Tag = I;

                double W = this.Parent.ActualWidth - 15;
                if (W > 0)
                {
                    View.Width = W;
                }

                View.PreviewMouseLeftButtonDown += MainGrid_PreviewMouseLeftButtonDown;
                Canvas.SetTop(View, Tops[I]);
                Canvas.SetLeft(View, 0);
                MainCanvas.Children.Add(View);

                if (I.Equals(SelectLineID))
                {
                    SetSelectLine(View, false);
                }
            }

            NewVisible.Add(new VisibleGrid(Row, View));
        }

        VisibleRows = NewVisible;
    }


    public void QuickRefresh(ModFile Mod)
    {
        this.Parent.Dispatcher.BeginInvoke(new Action(() => {
            var Snapshot = this.VisibleRows;

            for (int i = 0; i < Snapshot.Count; i++)
            {
                Snapshot[i].Data.SyncData(Mod, out bool IsCloud);

                Snapshot[i].View.SetOriginal(Snapshot[i].Data.Source);
                Snapshot[i].View.SetTranslated(Snapshot[i].Data.Translated);
            }
        }));
    }

    public object AddLocker = new object();
    public int AddRowR(FakeGrid Item)
    {
        lock (AddLocker)
        {
            if (Item == null) return 0;

            this.RealLines.Add(Item);

            // Estimated height only, UpdateVisibleRows corrects the extent as rows get measured.
            MainCanvas.Height += Item.Height;

            return this.RealLines.Count;
        }
    }

    public object DeleteLocker = new object();
    public void DeleteRow(int Offset)
    {
        lock (DeleteLocker)
        {
            if (Offset < 0 || Offset >= RealLines.Count)
                return;

            var deletedRow = RealLines[Offset];
            double removedHeight = deletedRow.Height;

            RealLines.RemoveAt(Offset);

            CustomRow deletedElement = null;
            for (int i = 0; i < MainCanvas.Children.Count; i++)
            {
                CustomRow Gr = MainCanvas.Children[i] as CustomRow;
                if (Gr != null && Gr.Tag is int && (int)Gr.Tag == Offset)
                {
                    deletedElement = Gr;
                    break;
                }
            }

            if (deletedElement != null)
            {
                deletedElement.PreviewMouseLeftButtonDown -= MainGrid_PreviewMouseLeftButtonDown;
                MainCanvas.Children.Remove(deletedElement);

                if (ReferenceEquals(LastSelectRow, deletedElement))
                {
                    LastSelectRow = null;
                }
            }

            // Shift tags and positions of the rows below the deleted one
            foreach (UIElement child in MainCanvas.Children)
            {
                CustomRow Gr = child as CustomRow;
                if (Gr != null && Gr.Tag is int)
                {
                    int RowTag = (int)Gr.Tag;
                    if (RowTag > Offset)
                    {
                        Gr.Tag = RowTag - 1;
                        Canvas.SetTop(Gr, Canvas.GetTop(Gr) - removedHeight);
                    }
                }
            }

            VisibleRows = VisibleRows.Where(v => v.Data != deletedRow).ToList();

            // Also fixes the canvas height
            UpdateVisibleRows(true);
        }
    }

    private void MainGrid_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        SetSelectLine((CustomRow)sender, true);
    }

    public void ChangeFontColor(int FileUniqueKey, int R, int G, int B)
    {
        var GetLine = this.RealLines[SelectLineID];
        FontColorFinder.SetColor(FileUniqueKey, GetLine.Key, R, G, B);
        GetLine.SetFontColor(this, R, G, B);
    }

    public string GetSelectedKey()
    {
        if (this.RealLines.Count > this.SelectLineID)
        {
            return this.RealLines[this.SelectLineID].Key;
        }

        return string.Empty;
    }

    public FakeGrid GetSelectedGrid()
    {
        if (this.RealLines.Count > this.SelectLineID)
        {
            return this.RealLines[this.SelectLineID];
        }

        return null;
    }

    public void ScrollTo(int SelectID)
    {
        Scroll.ScrollToVerticalOffset(GetOffset(SelectID));

        UpdateVisibleRows(true);
    }

    public bool IsKeyInViewport(string Key)
    {
        VisibleGrid Row = FindVisibleRow(Key);

        if (Row != null)
        {
            return IsGridInViewport(Row.View);
        }

        return false;
    }

    public void SetSelectLineByKey(string Key, bool UPDate)
    {
        Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            VisibleGrid Row = FindVisibleRow(Key);

            if (Row != null)
            {
                SetSelectLine(Row.View, UPDate);
            }
        }));
    }

    public FakeGrid KeyToFakeGrid(string Key)
    {
        for (int i = 0; i < this.RealLines.Count; i++)
        {
            if (this.RealLines[i].Key.Equals(Key))
            {
                return this.RealLines[i];
            }
        }

        return null;
    }

    public int KeyToSelectID(string Key)
    {
        int TempSelectLineID = 0;

        for (int i = 0; i < this.RealLines.Count; i++)
        {
            if (this.RealLines[i].Key.Equals(Key))
            {
                TempSelectLineID = i;
                break;
            }
        }

        return TempSelectLineID;
    }

    public List<FakeGrid> QuickSearch(string Keyword)
    {
        if (string.IsNullOrEmpty(Keyword))
            return new List<FakeGrid>();

        return RealLines
            .Where(Line =>
                (!string.IsNullOrEmpty(Line.Source) &&
                 Line.Source.IndexOf(Keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                ||
                (!string.IsNullOrEmpty(Line.Translated) &&
                 Line.Translated.IndexOf(Keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                ||
                (!string.IsNullOrEmpty(Line.Key) &&
                Line.Key.IndexOf(Keyword, StringComparison.OrdinalIgnoreCase) >= 0)
            )
            .ToList();
    }

    public bool Goto(string Key)
    {
        if (string.IsNullOrEmpty(Key))
            return false;

        int TargetIndex = -1;
        for (int i = 0; i < RealLines.Count; i++)
        {
            if (RealLines[i].Key.Equals(Key))
            {
                TargetIndex = i;
                break;
            }
        }

        if (TargetIndex == -1)
            return false;

        Scroll.ScrollToVerticalOffset(GetOffset(TargetIndex));

        Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
        {
            UpdateVisibleRows(true);

            VisibleGrid Row = FindVisibleRow(Key);
            if (Row != null)
            {
                SetSelectLine(Row.View, true);
            }

            SelectLineID = TargetIndex;
        }));

        return true;
    }
}