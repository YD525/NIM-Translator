using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows;
using NIM.FileManagement;
using NIM.SkyrimManage;
using NIM.UIManagement;
using NIMEngine.ADO;
using NIMEngine.Engine;
using NIMEngine.Engine.ADO;
using NIMEngine.Events;
using NIMEngine.Memory;
using NIMEngine.Translate;
using NIMEngine.Unit;
using NIM.ApplicationLayer;
using NIMEngine;
using NIM.ModParser;
using NIMEngine.Game;
using NIMEngine.Engine.Translate;
using NIMEngine.Language;
using NIM.EngineApi;

namespace NIM.SkyrimManagement
{
    public enum GameFileType
    {
        Null = 0, ESP = 1, PEX = 2, MCM = 3, XML = 5, JSON = 6, Custom = 7
    }
    public enum GameFileState
    {
        Null = 0, Load = 1, Save = 2
    }
    public class ModFile
    {
        public string Path = "";
        public string FileName = "";
        public GameFileType Type = GameFileType.Null;

        public RamCacheReader RamCacheReader = null;

        public StringsFileReader FromStringsFile = null;
        public StringsFileReader ToStringsFile = null;
        public EspReader EspReader = null;

        public PexReader PexReader = null;
        public MCMReader MCMReader = null;

        public XmlReader XmlReader = null;

        public Plugin_ModReader ModReader = null;

        public Dictionary<string, ManagedDialContext> DialNodeCache = new Dictionary<string, ManagedDialContext>();

        public OriginalDictionaryReader OriginalDictionaryReader = new OriginalDictionaryReader();

        public YDListView ListView = null;

        public TranslateView Win = null;

        public GameFileState State = GameFileState.Null;

        public bool CanRestored = false;
        public ModFile(string Path, bool FromPlugin, string PluginKey = null, P_ModContent Content = null)
        {
            this.CanRestored = false;

            //Although each tag has its own independent translator, there's only one Node selection view on the interface. This means multiple instances use a single configuration file. Furthermore, the current thread count must be calculated by adding up the number of running instances, and so on. I suddenly realized, what about the thread limit in the settings interface? It limits the number of threads for a single instance. Therefore, to be on the safe side, this version will only allow one translation to run simultaneously for now.
            TranslatorHub.CreateInstance();

            if (!EngineDispatcher.SetFromAndTo(NIMApp.SelfSetting.SourceLanguage.Name, NIMApp.SelfSetting.TargetLanguage.Name))
            {
                MessageBoxExtend.Show(NIMApp.WorkWin, "Msg", TranslatorHub.Name() + "->" + "This translator does not support setting the language.", PreviewDialogSeverity.Information);

                return;
            }

            P_Dict<string, P_String> SetLink = null;
            int FileUniqueKey = 0;

            if (System.IO.File.Exists(Path))
            {
                this.Path = Path;
                this.FileName = Path.Substring(Path.LastIndexOf(@"\") + @"\".Length);

                OriginalDictionaryReader.ReadDictionary(this.FileName);

                if (!TranslatorHub.TryGetLink(out P_Dict<string, P_String> LinkRef))
                {
                    MessageBoxExtend.Show(NIMApp.WorkWin, "Msg", TranslatorHub.Name() + "->" + "The current version only supports the default P_Dict<string, P_String> Link. Links implemented by plugins themselves are not supported yet.\n Please switch to a different translator.", PreviewDialogSeverity.Information);

                    return;
                }
                else
                {
                    SetLink = LinkRef;

                    NIM_Engine.ClearLoadFile();
                    NIM_Engine.LoadFile(Path);

                    FileUniqueKey = NIM_Engine.GetFileUniqueKey();

                    if (FromPlugin)
                    {
                        this.Type = GameFileType.Custom;
                        ModReader = new Plugin_ModReader(PluginKey, Content);
                        ModReader.Create(LinkRef);
                    }
                    else
                    if (Path.ToLower().EndsWith(".xml"))
                    {
                        this.Type = GameFileType.XML;
                        XmlReader = new XmlReader();
                        XmlReader.Create(FileUniqueKey, LinkRef);
                    }
                    else
                    if (Path.ToLower().EndsWith(".json"))
                    {
                        this.Type = GameFileType.JSON;
                        RamCacheReader = new RamCacheReader(LinkRef);
                    }
                    else
                    if (Path.ToLower().EndsWith(".pex"))
                    {
                        this.Type = GameFileType.PEX;
                        PexReader = new PexReader();
                        PexReader.Create(FileUniqueKey, LinkRef);
                    }
                    else
                    if (Path.ToLower().EndsWith(".txt"))
                    {
                        this.Type = GameFileType.MCM;
                        MCMReader = new MCMReader();
                        MCMReader.Create(FileUniqueKey, LinkRef);
                    }
                    else
                    if (Path.ToLower().EndsWith(".esp") || Path.ToLower().EndsWith(".esm") || Path.ToLower().EndsWith(".esl"))
                    {
                        this.Type = GameFileType.ESP;
                        EspReader = new EspReader();
                        EspReader.Create(FileUniqueKey, LinkRef);
                    }
                }
            }

            EngineDispatcher.GetFromAndTo(out P_Language From, out P_Language To);

            SetLink.OnValueChanged += new Action<LinkAction, string, P_String, P_String>((Action, Key, Previous, Current) =>
            {
                if (Action == LinkAction.Get || Action == LinkAction.Set)
                {
                    if (Current != null)
                    {
                        if (Current.Type == (int)P_StringType.User)
                        {
                            string ToCode = "";

                            if (To != "")
                            {
                                ToCode = To.Code;
                            }

                            int ID = 0;
                            if (Previous == null)
                            {
                                if (this.ListView != null)
                                {
                                    bool IsCloud = false;
                                    FakeGrid GetRow = this.ListView.KeyToFakeGrid(Key);
                                    if (GetRow != null)
                                    {
                                        GetRow.SyncData(this, ref IsCloud);



                                        ID = HistoryDBCache.AddHistory(
                                        new HistoryItem(FileUniqueKey, Key, ToCode,
                                        GetRow.Translated,
                                        0,
                                        DateTime.Now,
                                        ""
                                        ));

                                        HistoryDBCache.CheckPreviousHistoryItem(ID, FileUniqueKey,
                                            To, Key, GetRow.Translated, out int TargetID);
                                        if (TargetID > 0)
                                        {
                                            HistoryDBCache.DeleteHistory(FileUniqueKey, TargetID);
                                        }
                                    }
                                }
                            }
                            else
                            {
                                //We need to prevent system-translated data from polluting the history. However, we need a way to save the previous record translated by the system.
                                ID = HistoryDBCache.AddHistory(
                                  new HistoryItem(FileUniqueKey, Key, ToCode,
                                  Previous.String,
                                  0,
                                  DateTime.Now,
                                  ""
                                  ));

                                HistoryDBCache.CheckPreviousHistoryItem(ID, FileUniqueKey, To, Key, Previous.String, out int TargetID);
                                if (TargetID > 0)
                                {
                                    HistoryDBCache.DeleteHistory(FileUniqueKey, TargetID);
                                }
                            }

                            ID = HistoryDBCache.AddHistory(
                            new HistoryItem(FileUniqueKey, Key, ToCode,
                            Current.String,
                            0,
                            DateTime.Now,
                            Current.RangeID
                            ));
                        }
                    }
                }
            });

            Prepare();
        }
        public void SetListView(YDListView ListView)
        {
            this.ListView = ListView;
        }

        private string BackupManagePath = "";
        private void Backup()
        {
            List<ZipFileInfo> FileLists = new List<ZipFileInfo>();
            BackupManagePath = BackupManager.AddFile(this.Path, ref FileLists);
        }
        private void RestoreBackup()
        {
            if (File.Exists(BackupManagePath))
            {
                BackupManager.RestoreLatest(BackupManagePath);
            }
        }
        public void LoadStringsFile()
        {
            EngineDispatcher.GetFromAndTo(out P_Language From, out P_Language To);

            FromStringsFile = new StringsFileReader();
            ToStringsFile = new StringsFileReader();

            FromStringsFile.LoadStringsFiles(this.Path, From);
            ToStringsFile.LoadStringsFiles(this.Path, To);
        }

        private object _DataRef = null;
        public Dictionary<string, T> GetRecords<T>()
        {
            return (Dictionary<string, T>)_DataRef;
        }

        public void Load()
        {
            if (File.Exists(this.Path))
            {
                Close();

                this.OriginalDictionaryReader.ReadDictionary(this.FileName);

                switch (this.Type)
                {
                    case GameFileType.XML:
                        {
                            _DataRef = XmlReader.Load(this.Path);
                            State = GameFileState.Load;
                        }
                        break;
                    case GameFileType.JSON:
                        {
                            RamCacheReader.Load(this.Path);
                            State = GameFileState.Load;
                        }
                        break;
                    case GameFileType.ESP:
                        {
                            _DataRef = EspReader.Load(this.Path);
                            LoadStringsFile();
                            State = GameFileState.Load;
                        }
                        break;
                    case GameFileType.PEX:
                        {
                            _DataRef = PexReader.Load(NIMApp.SelfSetting.GenCSharp ? CodeGenStyle.CSharp : CodeGenStyle.Papyrus, NIMApp.SelfSetting.ShowAssembly, this.Path);
                            State = GameFileState.Load;
                        }
                        break;
                    case GameFileType.MCM:
                        {
                            _DataRef = MCMReader.Load(this.Path);
                            State = GameFileState.Load;
                        }
                        break;
                }
            }
        }
        public void Save()
        {
            if (File.Exists(this.Path))
            {
                Backup();

                if (TranslatorHub.TryGetLink(out P_Dict<string, P_String> LinkRef))
                {
                    var Link = LinkRef;

                    if (NIMApp.SelfSetting.UseFullPunctuationJa)
                    {
                        Link.CheckLinks(new Action<string, P_String, bool>((string Key, P_String Value, bool Unique) =>
                        {
                            if (Value.String.Length > 0)
                            {
                                Link[Key] = new P_String(TranslationPreprocessor.ToFullWidthSymbols(Value.String, true), P_StringType.System);
                            }
                        }));
                    }
                    else
                    if (NIMApp.SelfSetting.UseFullPunctuation)
                    {
                        Link.CheckLinks(new Action<string, P_String, bool>((string Key, P_String Value, bool Unique) =>
                        {
                            if (Value.String.Length > 0)
                            {
                                Link[Key] = new P_String(TranslationPreprocessor.ToFullWidthSymbols(Value.String, false), P_StringType.System);
                            }
                        }));
                    }

                    SyncListView(true);

                    switch (this.Type)
                    {
                        case GameFileType.Custom:
                            {
                                if (ModReader.Save() != -1)
                                {

                                }
                            }
                            break;
                        case GameFileType.JSON:
                            {
                                if (!RamCacheReader.Save(this, this.Path))
                                {
                                    RestoreBackup();
                                    MessageBox.Show("Build RamCache Error!");
                                }
                                State = GameFileState.Save;
                            }
                            break;
                        case GameFileType.XML:
                            {
                                int ModifyCount = 0;
                                if (!XmlReader.Save(ref ModifyCount))
                                {
                                    RestoreBackup();
                                    MessageBox.Show("Build Xml Error!");
                                }
                                State = GameFileState.Save;
                            }
                            break;
                        case GameFileType.ESP:
                            {
                                int ModifyCount = 0;
                                if (!EspReader.Save(ref ModifyCount))
                                {
                                    RestoreBackup();
                                    MessageBox.Show("Build Esp Error!");
                                }
                                State = GameFileState.Save;
                            }
                            break;
                        case GameFileType.PEX:
                            {
                                int ModifyCount = 0;
                                if (!PexReader.Save(ref ModifyCount))
                                {
                                    RestoreBackup();
                                    MessageBox.Show("Build Pex Error!");
                                }
                                State = GameFileState.Save;
                            }
                            break;
                        case GameFileType.MCM:
                            {
                                int ModifyCount = 0;
                                if (!MCMReader.Save(ref ModifyCount))
                                {
                                    RestoreBackup();
                                    MessageBox.Show("Build MCM Error!");
                                }
                                State = GameFileState.Save;
                            }
                            break;
                    }

                    if (this.ListView != null)
                    {
                        OriginalDictionaryReader.WriteDictionary(this.ListView);
                    }
                    OriginalDictionaryReader.CreateDictionary();

                    if (this.Win != null)
                    {
                        this.Win.Dispatcher.Invoke(new Action(() =>
                        {
                            this.Win._Parent?.RemoveTab(this.Path);
                            MessageBoxExtend.Show(
                            this.Win._Parent,
                            "Msg",
                            "File saved successfully:\r\n" +
                            this.Path +
                            "\r\n\r\nRollback backup file created:\r\n" +
                            BackupManagePath,
                            PreviewDialogSeverity.Information
                            );
                            this.Win._Parent?.LoadFile(this.Path);
                        }));
                    }
                }
            }
        }
        public void Close()
        {
            DialNodeCache.Clear();
            OriginalDictionaryReader.Close();

            switch (this.Type)
            {
                case GameFileType.Custom:
                    {
                        ModReader.Close();
                    }
                    break;
                case GameFileType.XML:
                    {
                        XmlReader.Close();
                    }
                    break;
                case GameFileType.JSON:
                    {
                        RamCacheReader.Close();
                    }
                    break;
                case GameFileType.ESP:
                    {
                        EspReader.Close();
                    }
                    break;
                case GameFileType.PEX:
                    {
                        this.PexReader.Close();
                    }
                    break;
                case GameFileType.MCM:
                    {
                        MCMReader.Close();
                    }
                    break;
            }
        }

        public void SyncListView(bool CanSetSource)
        {
            if (TranslatorHub.TryGetLink(out P_Dict<string, P_String> LinkRef))
            {
                if (ListView != null)
                {
                    for (int i = 0; i < ListView.Rows; i++)
                    {
                        bool IsCloud = false;

                        ListView.RealLines[i].SyncData(this, ref IsCloud);

                        string GetKey = ListView.RealLines[i].Key;

                        string GetTransText = ListView.RealLines[i].Translated;

                        if (CanSetSource)
                        {
                            if (string.IsNullOrEmpty(GetTransText))
                            {
                                GetTransText = ListView.RealLines[i].Source;
                            }
                        }

                        var Link = LinkRef;
                        Link[GetKey] = new P_String(GetTransText, P_StringType.App);
                    }
                }
            }
        }


        #region Translate Control

        public Thread PreparingTrd = null;

        public StateControl StateControlCode = StateControl.Null;

        public bool PreparingComplete = false;
        public void SetTransBarTittle(string Log)
        {
            if (Win != null)
            {
                Win.Dispatcher.Invoke(new Action(() =>
                {
                    Win.TransProcess.Content = Log;
                }));
            }
        }
        public List<BaseUnit> GetCanUseUnits(ref Dictionary<string, BaseUnit> SetDict)
        {
            EngineDispatcher.GetFromAndTo(out P_Language From, out P_Language To);

            if (!TranslatorHub.TryGetLink(out P_Dict<string, P_String> LinkRef))
            {
                SetDict = null;
                return null;
            }

            List<BaseUnit> BaseUnits = new List<BaseUnit>();

            this.DialNodeCache.Clear();

            for (int i = 0; i < ListView.Rows; i++)
            {
                var Row = ListView.RealLines[i];
                bool IsCloud = false;
                Row.SyncData(this, ref IsCloud);

                bool HasAddAIMemory = false;

                if (!HasAddAIMemory)
                {
                    if (!string.IsNullOrEmpty(Row.Translated))
                    {
                        NIM_Engine.AddAIMemory(From, To, Row.GetSource(), Row.Translated);
                    }
                }

                bool IsEsp = false;
                if (Type == GameFileType.ESP)
                {
                    IsEsp = true;
                }

                if (NIMApp.SelfSetting.AutoUpdateStringsFileToDatabase)
                {
                    if (IsEsp)
                    {
                        if (EspReader.Records.ContainsKey(Row.Key))
                        {
                            var GetRecord = EspReader.Records[Row.Key];

                            if (GetRecord.StringID > 0 && Row.Translated.Length > 0)
                            {
                                string AutoType = Row.Type;

                                if (AutoType == "Papyrus" || AutoType == "MCM")
                                {
                                    AutoType = string.Empty;
                                }
                                else
                                if (AutoType != "NPC_" && AutoType != "WRLD" && AutoType != "CLAS" && AutoType != "ARMO" && AutoType != "AMMO")
                                {
                                    AutoType = string.Empty;
                                }

                                AdvancedDictionaryItem NewItem = new AdvancedDictionaryItem(
                                    string.Empty,//The rule applies to all files.
                                    AutoType,//Automatically determine the type of the current term
                                    Row.GetRealSource(),//Get the source text corresponding to stringsfile id
                                    Row.Translated,//Get the translation content
                                    From,//Get source language
                                    To,//Get target language
                                    1,//Use full-word matching
                                    0,//Case sensitivity is not ignored
                                    string.Empty
                                    );
                                if (!AdvancedDictionary.CheckSame(NewItem))
                                {
                                    AdvancedDictionary.AddItem(NewItem);
                                }
                            }

                        }
                    }
                }

                bool CanSet = true;

                if (Row.Type.Equals("BOOK"))
                {
                    if (Row.Key.EndsWith("DESC") && !NIMApp.SelfSetting.CanTranslateBook)
                    {
                        if (EngineEvents<BaseUnit>.GetInstance().SetDataCall != null)
                        {
                            EngineEvents<BaseUnit>.GetInstance().SetDataCall(0, "Skip Book fields:" + Row.Key);
                        }

                        CanSet = false;
                    }
                }
                else
                if (Row.Score <= 0)
                {
                    if (EngineEvents<BaseUnit>.GetInstance().SetDataCall != null)
                    {
                        EngineEvents<BaseUnit>.GetInstance().SetDataCall(0, "Skip Dangerous fields:" + Row.Key);
                    }

                    CanSet = false;
                }

                if (IsEsp)
                {
                    var GetTrans = this.ToStringsFile?.QueryData(Row.Key);

                    if (GetTrans != null)
                    {
                        //Added to context memory. Helps AI improve accuracy.
                        NIM_Engine.AddAIMemory(From, To, Row.GetSource(), GetTrans.Value);
                        HasAddAIMemory = true;

                        var Link = LinkRef;
                        Link[Row.Key] = new P_String(GetTrans.Value, P_StringType.App);

                        var GetFakeGrid = ListView.KeyToFakeGrid(Row.Key);
                        if (GetFakeGrid != null)
                        {
                            Row.Translated = GetTrans.Value;

                            Row.SyncUI(ListView);
                        }

                        if (EngineEvents<BaseUnit>.GetInstance().SetDataCall != null)
                        {
                            EngineEvents<BaseUnit>.GetInstance().SetDataCall(0, "Skip StringsFile(" + GetTrans.Type.ToString() + ") fields:" + Row.Key);
                        }

                        CanSet = false;
                    }
                    else
                    {
                        if (EspReader.Records.ContainsKey(Row.Key))
                        {
                            if (EspReader.Records[Row.Key].StringID > 0)
                            {
                                if (EngineEvents<BaseUnit>.GetInstance().SetDataCall != null)
                                {
                                    EngineEvents<BaseUnit>.GetInstance().SetDataCall(0, "Skip StringsFile(" + EspReader.Records[Row.Key].String + ") fields:" + Row.Key);
                                }

                                CanSet = false;
                            }
                        }
                    }
                }

                if (CanSet)
                {
                    var Link = LinkRef;
                    if (Link[Row.Key] != null)
                    {
                        CanSet = false;
                    }

                    if (CanSet)
                    {
                        string Emotion = "";

                        if (this.Type == GameFileType.ESP)
                        {
                            var GetRecord = this.EspReader.Records[Row.Key];

                            if (GetRecord.ParentSig == "INFO" || GetRecord.ParentSig == "DIAL")
                            {
                                var LinkData = this.EspReader.GetDialContext(GetRecord);

                                if (LinkData != null)
                                {
                                    this.DialNodeCache[GetRecord.UniqueKey] = LinkData;

                                    foreach (var Get in LinkData.Links)
                                    {
                                        if (Get.RecordOffset == GetRecord.ParentIndex && Get.SubOffset == GetRecord.SubIndex)
                                        {
                                            Emotion = EmotionTypeHelper.FromRaw(Get.EmotionType).ToString();
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                        var Unit = new BaseUnit(NIM_Engine.GetFileUniqueKey(),
                        Row.Key, Row.Type, Row.Source, Row.Translated, Emotion, Row.Score);

                        SetDict[Unit.Key] = Unit;
                        BaseUnits.Add(Unit);
                    }
                }
            }

            return BaseUnits;
        }

        public List<string> HeadKeys = new List<string>();
        private void Prepare()
        {
            if (TranslatorHub.IsDefault())
            {
                Dictionary<string, BaseUnit> UnitsDict = new Dictionary<string, BaseUnit>();
                List<BaseUnit> BaseUnits = GetCanUseUnits(ref UnitsDict);

                if (TranslatorHub.Execute(TranslatorCommand.Init, P_Params.Set(TranslatorHub.Name(), BaseUnits)).IsSuccess)
                {
                    Func<List<string>, string, List<string>> AnalyzeExternalLinks = (Keys, CurrentKey) =>
                    {
                        return MultiWindowController.CheckLinks(this, Keys, CurrentKey, UnitsDict);
                    };

                    ManualResetEventSlim PrepareDone = new ManualResetEventSlim(false);
                    bool PrepareSuccess = false;

                    EngineDispatcher.PrepareAsync(AnalyzeExternalLinks, IsSuccess =>
                    {
                        PrepareSuccess = IsSuccess;
                        PrepareDone.Set();
                    });

                    if (PreparingTrd != null)
                    {
                        try
                        {
                            PreparingTrd.Abort();
                        }
                        catch { }
                        PreparingTrd = null;
                    }

                    PreparingTrd = new Thread(() =>
                    {
                        try
                        {
                            while (Win.DataLoading == true)
                            {
                                Thread.Sleep(1000);
                            }

                            SetTransBarTittle("Preparing Translation Units...");

                            while (!PrepareDone.Wait(1000))
                            {
                                TranslatorHub.TryGetBucketPercent(out double Percent);
                                SetTransBarTittle("Analyzing Words(" + Percent + "%)...");
                            }

                            if (!PrepareSuccess)
                            {
                                SetTransBarTittle("Prepare failed.");
                                this.DialNodeCache.Clear();
                                PreparingTrd = null;
                                return;
                            }

                            TranslatorHub.TryGetBucketHeads(out List<string> Keys);

                            ListView.Parent.Dispatcher.Invoke(new Action(() =>
                            {
                                for (int ir = 0; ir < ListView.VisibleRows.Count; ir++)
                                {
                                    if (Keys.Contains(RowStyleWin.GetKey(ListView.VisibleRows[ir].View)))
                                    {
                                        RowStyleWin.MarkHead(ListView.VisibleRows[ir].View, true);
                                        break;
                                    }
                                }
                            }));

                            TranslatorHub.TryGetBucketHeads(out List<string> HKeys);
                            if (HKeys == null)
                            {
                                HeadKeys = new List<string>();
                            }
                            else
                            {
                                HeadKeys = HKeys;
                            }

                            this.DialNodeCache.Clear();
                            PreparingComplete = true;

                            PreparingTrd = null;
                        }
                        catch
                        {
                            this.DialNodeCache.Clear();
                            PreparingComplete = false;

                            PreparingTrd = null;
                        }
                    });

                    PreparingTrd.Start();
                }
            }
            else
            {
                PreparingComplete = true;
            }
        }

        public bool WaitPauseSign()
        {
            while (StateControlCode == StateControl.Pause)
            {
                Thread.Sleep(1000);
            }

            return true;
        }

        public void SetProtectedPatterns()
        {
            NIMApp.EngineSetting.ProtectedPatterns.Clear();

            foreach (var GetStr in NIMApp.SelfSetting.P_Placeholders.Split(','))
            {
                if (GetStr.Trim().Length > 0)
                {
                    NIMApp.EngineSetting.ProtectedPatterns.Add(GetStr);
                }
            }
        }

        private void UPDate_UnitGroup(P_Dict<string, P_String> LinkRef, BaseUnit Item)
        {

            FakeGrid QueryGrid = ListView.KeyToFakeGrid(Item.Key);

            if (QueryGrid != null)
            {
                if (QueryGrid.Translated.Length == 0)
                {
                    bool IsCloud = false;
                    QueryGrid.SyncData(this, ref IsCloud);
                }
            }

            LinkRef[Item.Key] = new P_String(Item.Translated, P_StringType.System);
        }

        public Thread TranslationTrd = null;
        public void Control_Translator(Action EndAction, bool IsKeep = false)
        {
            if (Win == null)
            {
                return;
            }

            if (StateControlCode == StateControl.Run)
            {
                if (!EngineDispatcher.BatchCheck(TranslatorCommand.Start) && PreparingComplete)
                {
                    EndAction.Invoke();
                    return;
                }

                if (!TranslatorHub.TryGetLink(out P_Dict<string, P_String> LinkRef))
                {
                    MessageBoxExtend.Show(NIMApp.WorkWin, "Msg", TranslatorHub.Name() + "->" + "The current version only supports the default P_Dict<string, P_String> Link. Links implemented by plugins themselves are not supported yet.\n Please switch to a different translator.", PreviewDialogSeverity.Information);

                    EndAction.Invoke();
                    return;
                }
                else
                {
                    Win?.UPDateUI();

                    if (NIMApp.EngineSetting.AutoSetThreadLimit)
                    {
                        NIM_Engine.SyncTrdCount();
                    }

                    if (ListView != null)
                    {
                        EngineDispatcher.GetFromAndTo(out P_Language From, out P_Language To);

                        int ModifyCount = NIM_Engine.CalcTranslatedCount(0, To);
                        int TotalCount = ListView.RealLines.Count;

                        if (TranslationTrd == null)
                        {
                            TranslationTrd = new Thread(() =>
                            {
                                try
                                {
                                    SetProtectedPatterns();

                                    SetTransBarTittle("Preparing Consistency...");

                                    for (int i = 0; i < ListView.Rows; i++)
                                    {
                                        var Row = ListView.RealLines[i];
                                        bool IsCloud = false;
                                        Row.SyncData(this, ref IsCloud);

                                        if (!string.IsNullOrEmpty(Row.Translated))
                                        {
                                            NIM_Engine.AddAIMemory(From, To, Row.GetSource(), Row.Translated);
                                        }
                                    }

                                    SetTransBarTittle(string.Format("STRINGS({0}/{1})", ModifyCount, TotalCount));

                                    Thread.Sleep(1000);

                                    WaitPauseSign();

                                    bool IsEnd = false;

                                    DateTime StartTime = DateTime.Now;

                                    while (!IsEnd)
                                    {
                                        try
                                        {
                                            if (StateControlCode == StateControl.Cancel)
                                            {
                                                return;
                                            }

                                            WaitPauseSign();

                                            var Result = TranslatorHub.Execute(TranslatorCommand.Batch_DequeueTranslated);

                                            if (Result.IsSuccess)
                                            {
                                                try
                                                {
                                                    if ((bool)Result.Values[0])
                                                    {
                                                        ModifyCount++;

                                                        var Unit = (BaseUnit)Result.Values[1];
                                                        UPDate_UnitGroup(LinkRef, Unit);
                                                        IsEnd = true;

                                                        continue;
                                                    }
                                                    else
                                                    {
                                                        ModifyCount++;

                                                        var Unit = (BaseUnit)Result.Values[1];
                                                        UPDate_UnitGroup(LinkRef, Unit);
                                                    }
                                                }
                                                catch { }
                                            }
                                            else
                                            {
                                                Thread.Sleep(10);
                                            }
                                        }
                                        catch
                                        {
                                            Thread.Sleep(10);
                                        }
                                    }

                                }
                                catch { }

                                EndAction.Invoke();

                                this.Win.Dispatcher.Invoke(new Action(() =>
                                {
                                    this.ListView?.HotReload();
                                }));

                                TranslationTrd = null;
                            });

                            TranslationTrd.Start();
                        }

                    }
                }
            }
            else
            if (StateControlCode == StateControl.Pause)
            {
                if (EngineDispatcher.BatchCheck(TranslatorCommand.Pause))
                {
                    if (TranslatorHub.Execute(TranslatorCommand.Batch_Control, TranslatorCommand.Pause).IsSuccess)
                    {
                        EndAction.Invoke();
                    }
                }
            }
            else
            if (StateControlCode == StateControl.Cancel || StateControlCode == StateControl.Null)
            {
                CancelTranslationWork(EndAction);
            }
        }

        public void CancelTranslationWork(Action EndAction = null)
        {
            // Capture now, so a late callback can never abort a newer thread
            Thread Worker = TranslationTrd;

            EngineDispatcher.CancelAsync(IsSuccess =>
            {
                if (IsSuccess && Worker != null)
                {
                    try
                    {
                        Worker.Abort();
                    }
                    catch { }

                    if (TranslationTrd == Worker)
                    {
                        TranslationTrd = null;
                    }
                }

                EndAction?.Invoke();
            });
        }

        #endregion
    }
}