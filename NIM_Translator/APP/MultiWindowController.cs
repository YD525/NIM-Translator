using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;
using NIM.ModParser;
using NIM.SkyrimManagement;
using NIMEngine;
using NIMEngine.Unit;

namespace NIM.UI
{
    public class MultiWindowController
    {
        public static RecordTracking TrackingWin = null;
        public static HistoryWindow HistoryWin = null;
        public static CodeView CodeWin = null;

        private static Color? _ThemeColor = null;
        private static Color? _HighlightColor = null;

        public static void SetThemeColor(Color? ThemeColor, Color? HighlightColor)
        {
            MultiWindowController._ThemeColor = ThemeColor;
            MultiWindowController._HighlightColor = HighlightColor;

            if (HistoryWin != null)
            {
                if (ThemeColor != null && HighlightColor != null)
                    HistoryWin.SetThemeColor((Color)ThemeColor, (Color)HighlightColor);
            }
            if (TrackingWin != null)
            {
                if (ThemeColor != null && HighlightColor != null)
                    TrackingWin.SetThemeColor((Color)ThemeColor, (Color)HighlightColor);
            }
        }

        public static void HideHistoryWin()
        {
            if (HistoryWin != null)
            {
                HistoryWin.Hide();
            }
        }

        public static void OpenHistoryWin()
        {
            if (HistoryWin == null)
            {
                HistoryWin = new HistoryWindow(NIM_Engine.GetFileUniqueKey());
                HistoryWin.Show();

                if (_ThemeColor != null && _HighlightColor != null)
                {
                    HistoryWin.SetThemeColor((Color)_ThemeColor,(Color)_HighlightColor);
                }

                HistoryWin.UpdateFollowPosition();
            }
            else
            {
                HistoryWin.Show();

                if (_ThemeColor != null && _HighlightColor != null)
                {
                    HistoryWin.SetThemeColor((Color)_ThemeColor, (Color)_HighlightColor);
                }

                HistoryWin.UpdateFollowPosition();
                HistoryWin.RefreshData();
            }
        }

        public static void CloseHistoryWin()
        {
            if (HistoryWin != null)
            {
                HistoryWin.Close();
                HistoryWin = null;
            }
        }

        private static void CloseCodeWin()
        {
            if (CodeWin != null)
            {
                CodeWin.Close();
                CodeWin = null;
            }
        }

        private static void OpenCodeWin(ModFile Mod, NIMGui Win)
        {
            if (CodeWin == null)
            {
                CodeWin = new CodeView(Mod, Win);

                CodeWin.Show();
            }
            else
            {
                CodeWin.ModRef = Mod;
                CodeWin.Owner = Win;
            }
        }

        private static void CloseTrackingWin()
        {
            if (TrackingWin != null)
            {
                TrackingWin.Close(); 
                TrackingWin = null;
            }
        }

        private static void OpenTrackingWin(ModFile Mod, NIMGui Win)
        {
            if (TrackingWin == null)
            {
                TrackingWin = new RecordTracking(Mod, Win);   
                TrackingWin.Show();

                if (_ThemeColor != null && _HighlightColor != null)
                {
                    TrackingWin.SetThemeColor((Color)_ThemeColor, (Color)_HighlightColor);
                }
                //TrackingWin.SetThemeColor(Colors.Orange,Colors.Yellow);//Test
            }
            else
            {
                TrackingWin.ModRef = Mod;

                if (_ThemeColor != null && _HighlightColor != null)
                {
                    TrackingWin.SetThemeColor((Color)_ThemeColor, (Color)_HighlightColor);
                }
            }
        }


        public static List<string> CheckLinks(ModFile Mod, List<string> Keys, string CurrentKey, Dictionary<string, BaseUnit> Data)
        {
            try
            {
                var Unit = Data[CurrentKey];

                if (Unit.Type == "INFO" || Unit.Type == "DIAL" || Unit.Type == "BOOK")
                {
                    if (Mod.Type != GameFileType.ESP) return null;

                    RecordItem GetRecord = null;

                    if (Mod.EspReader.Records.ContainsKey(CurrentKey))
                    {
                        GetRecord = Mod.EspReader.Records[CurrentKey];
                    }

                    List<string> FindKeys = new List<string>();

                    if (GetRecord != null)
                    {
                        List<BaseUnit> Links = new List<BaseUnit>();

                        if (GetRecord.ParentSig == "INFO" || GetRecord.ParentSig == "DIAL")
                        {
                            ManagedDialContext DialogueLink = null;

                            if (Mod.DialNodeCache.ContainsKey(GetRecord.UniqueKey))
                            {
                                DialogueLink = Mod.DialNodeCache[GetRecord.UniqueKey];
                            }

                            List<ManagedDialNode> TempLinks = new List<ManagedDialNode>();

                            if (DialogueLink != null)
                            {
                                if (DialogueLink.Head != null) TempLinks.Add(DialogueLink.Head);
                                if (DialogueLink.Links != null) TempLinks.AddRange(DialogueLink.Links);
                            }

                            if (TempLinks.Count > 0)
                            {
                                foreach (var GetLink in TempLinks)
                                {
                                    if (GetLink.RecordOffset >= 0)
                                    {
                                        var GetLinkRecord = Mod.EspReader.GetRecordItemByOffsets(false, GetLink.RecordOffset, GetLink.SubOffset);
                                        if (GetLinkRecord != null)
                                            FindKeys.Add(GetLinkRecord.UniqueKey);
                                    }
                                }
                            }
                        }
                        else
                        if (GetRecord.ParentSig == "BOOK")
                        {
                            var GetBookInFo = Mod.EspReader.GetBookInFo(GetRecord);
                            if (GetBookInFo != null)
                            {
                                RecordItem Tittle = null;
                                RecordItem Content = null;

                                if (GetBookInFo.TittleSubOffset != -1)
                                    Tittle = Mod.EspReader.GetRecordItemByOffsets(false, GetBookInFo.RecordOffset, GetBookInFo.TittleSubOffset);

                                if (GetBookInFo.ContentSubOffset != -1)
                                    Content = Mod.EspReader.GetRecordItemByOffsets(false, GetBookInFo.RecordOffset, GetBookInFo.ContentSubOffset);

                                List<RecordItem> BookLinks = new List<RecordItem>();

                                if (Tittle != null) BookLinks.Add(Tittle);
                                if (Content != null) BookLinks.Add(Content);

                                foreach (var GetLink in BookLinks)
                                {
                                    FindKeys.Add(GetLink.UniqueKey);
                                }
                            }
                        }
                    }

                    if (FindKeys.Count > 0)
                        return FindKeys;
                }

                return null;
            }
            catch
            {
                return null;
            }
        }
        public static string LastSetAttachKey = "";

        public static object AttachLock = new object();

        private static CancellationTokenSource _DebounceTokenSource;

        private static long _TrackSign = 0;
        public static void TrackSelection(string SelectKey, NIMGui CurrentWin, ModFile Mod)
        {
            if (SelectKey == null || SelectKey == string.Empty)
            {
                return;
            }
            string AttachKey = SelectKey + "_" + Mod.FileName;

            if (LastSetAttachKey != AttachKey)
            {
                LastSetAttachKey = AttachKey;

                long Sign = Interlocked.Increment(ref _TrackSign);

                CancellationToken Token;
                lock (AttachLock)
                {
                    _DebounceTokenSource?.Cancel();
                    _DebounceTokenSource = new CancellationTokenSource();
                    Token = _DebounceTokenSource.Token;
                }

                Task.Delay(200, Token).ContinueWith(T =>
                {
                    if (T.IsCanceled) return;
                    if (Token.IsCancellationRequested) return;
                    if (Sign != Interlocked.Read(ref _TrackSign)) return;

                    RecordItem GetRecord = null;
                    if (Mod.Type == GameFileType.ESP && Mod.EspReader.Records.ContainsKey(SelectKey))
                    {
                        GetRecord = Mod.EspReader.Records[SelectKey];
                    }

                    List<RecordItem> Records = null;
                    List<RecordItem> BookLinks = null;
                    List<ManagedDialNode> TempLinks = null;

                    if (GetRecord != null)
                    {
                        if (GetRecord.ParentSig == "INFO" || GetRecord.ParentSig == "DIAL")
                        {
                            var DialogueLink = Mod.EspReader.GetDialContext(GetRecord);
                            TempLinks = new List<ManagedDialNode>();
                            if (DialogueLink != null)
                            {
                                if (DialogueLink.Head != null) TempLinks.Add(DialogueLink.Head);
                                if (DialogueLink.Links != null) TempLinks.AddRange(DialogueLink.Links);
                            }
                        }
                        else if (GetRecord.ParentSig == "BOOK")
                        {
                            var GetBookInFo = Mod.EspReader.GetBookInFo(GetRecord);
                            if (GetBookInFo != null)
                            {
                                RecordItem Tittle = null;
                                RecordItem Content = null;

                                if (GetBookInFo.TittleSubOffset != -1)
                                {
                                    Tittle = Mod.EspReader.GetRecordItemByOffsets(false, GetBookInFo.RecordOffset, GetBookInFo.TittleSubOffset);
                                }

                                if (GetBookInFo.ContentSubOffset != -1)
                                {
                                    Content = Mod.EspReader.GetRecordItemByOffsets(false, GetBookInFo.RecordOffset, GetBookInFo.ContentSubOffset);
                                }

                                BookLinks = new List<RecordItem>();
                                if (Tittle != null) BookLinks.Add(Tittle);
                                if (Content != null) BookLinks.Add(Content);
                            }
                        }

                        Records = new List<RecordItem> { GetRecord };
                        string Keyword = GetRecord.String;

                        //An empty keyword matches every line, so skip it; stop once enough are found.
                        for (int i = 0; !string.IsNullOrWhiteSpace(Keyword) && Records.Count < 100 && i < Mod.ListView.RealLines.Count; i++)
                        {
                            if (Token.IsCancellationRequested) break;
                            if (Sign != Interlocked.Read(ref _TrackSign)) break;

                            var Line = Mod.ListView.RealLines[i];
                            if (Line.Key == SelectKey) continue;
                            if (Line.RealSource.Length < Keyword.Length && Line.Source.Length < Keyword.Length) continue;

                            if (Line.RealSource.Contains(Keyword) || Line.Source.Contains(Keyword))
                            {
                                Records.Add(Mod.EspReader.Records[Line.Key]);
                            }
                        }
                    }

                    if (Token.IsCancellationRequested) return;
                    if (Sign != Interlocked.Read(ref _TrackSign)) return;

                    CurrentWin.UI(() =>
                    {
                        if (Token.IsCancellationRequested) return;
                        if (Sign != Interlocked.Read(ref _TrackSign)) return;

                        TrackingWin?.ClearRecords();

                        switch (Mod.Type)
                        {
                            case GameFileType.ESP:
                                {
                                    CloseCodeWin();
                                    OpenTrackingWin(Mod, CurrentWin);

                                    try
                                    {
                                        if (GetRecord != null)
                                        {
                                            if (Mod.EspReader.GameCharacters.ContainsKey(SelectKey))
                                            {
                                                if (Mod.EspReader.GameCharacters[SelectKey].Count > 0)
                                                    TrackingWin.LoadNpcRecord(GetRecord,
                                                        Mod.EspReader.GameCharacters[SelectKey][0].Name,
                                                        Mod.EspReader.GameCharacters[SelectKey][0].Gender.ToString());
                                            }
                                            else
                                            {
                                                TrackingWin.ClearNpc();
                                            }

                                            if (GetRecord.ParentSig == "INFO" || GetRecord.ParentSig == "DIAL")
                                            {
                                                if (TempLinks != null && TempLinks.Count > 0)
                                                {
                                                    TrackingWin.LoadDialogueRecords(SelectKey, Mod, TempLinks, Token);
                                                }
                                                else
                                                {
                                                    TrackingWin.ClearDialogue();
                                                }
                                            }
                                            else if (GetRecord.ParentSig == "BOOK")
                                            {
                                                if (BookLinks != null && BookLinks.Count > 0)
                                                {
                                                    TrackingWin.LoadBookRecords(SelectKey, Mod, BookLinks, Token);
                                                }
                                                else
                                                {
                                                    TrackingWin.ClearDialogue();
                                                }
                                            }

                                            if (Records != null && Records.Count > 1)
                                            {
                                                TrackingWin.LoadRelatedTextRecords(SelectKey, Records, Token);
                                            }
                                            else
                                            {
                                                TrackingWin.ClearRelatedText();
                                            }

                                            TrackingWin.UpdateAllSectionHeights();
                                            CurrentWin.Dispatcher.BeginInvoke(new Action(() =>
                                            {
                                                if (CurrentWin.IsLoaded)
                                                    CurrentWin.Focus();
                                            }), DispatcherPriority.Input);
                                        }
                                    }
                                    catch { }
                                    break;
                                }
                            case GameFileType.PEX:
                                {
                                    CloseTrackingWin();
                                    OpenCodeWin(Mod, CurrentWin);

                                    var GetGrid = Mod.ListView.KeyToFakeGrid(SelectKey);
                                    string Text = GetGrid.RealSource;
                                    if (Mod.PexReader.PexLinks.ContainsKey(SelectKey) && Text == "")
                                        Text = GetGrid.Source;

                                    if (CodeWin.TextEditor.Text != Mod.PexReader.Code)
                                        CodeWin.TextEditor.Text = Mod.PexReader.Code;

                                    _ = CodeWin.SelectLineFromIDEAsync(Mod.PexReader.PexLinks[SelectKey], Text);

                                    CurrentWin.Dispatcher.BeginInvoke(new Action(() =>
                                    {
                                        if (CurrentWin.IsLoaded)
                                            CurrentWin.Focus();
                                    }), DispatcherPriority.Input);
                                    break;
                                }
                        }
                    });
                }, TaskScheduler.Default);
            }
        }

        public static void CloseMod(ModFile Mod)
        {
            if (TrackingWin != null)
            {
                if (TrackingWin.ModRef.Path == Mod.Path)
                {
                    TrackingWin.ModRef = null;
                    TrackingWin.Close();

                    TrackingWin = null;
                }
            }
            if (CodeWin != null)
            {
                if (CodeWin.ModRef.Path == Mod.Path)
                {
                    CodeWin.ModRef = null;
                    CodeWin.Close();

                    CodeWin = null;
                }
            }
        }

        public static void HideAll()
        {
            if (TrackingWin != null)
            {
                TrackingWin.Hide();
            }
            if (CodeWin != null)
            {
                CodeWin.Hide();
            }
        }

        public static void ShowAll()
        {
            if (TrackingWin != null)
            {
                TrackingWin.Show();
            }
            if (CodeWin != null)
            {
                CodeWin.Show();
            }
        }
    }
}