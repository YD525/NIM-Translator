using NIM.UIManage;
using NIM.UIManagement;
using System;
using System.Collections.Generic;
using System.Threading;
using NIMEngine.Events;
using NIMEngine.P_Delegate;
using NIMEngine.Unit;
using NIMEngine.Platform;
using static NIMEngine.Platform.HumanTranslationApi;
using System.Windows;
using NIM.ApplicationLayer;
using NIMEngine.Engine.Translate;
using NIMEngine.Language;
using NIMEngine.Memory;
using NIMEngine.Engine.ADO;
using NIM.SkyrimManagement;
using NIMEngine;
using NIMEngine.ADO;

namespace NIM.EngineApi
{
    public class EngineDispatcher
    {
        #region Async Core

        private sealed class PendingCommand
        {
            public TranslatorCommand Command;
            public List<object> Params;
            public CancellationToken Token;
            public Action<bool, object> Completed;
        }

        private static readonly object QueueLock = new object();

        // One queue per command: the head is running, the rest are waiting.
        // Separate queues mean CancelAsync is never blocked by TranslateAsync / PrepareAsync.
        private static readonly Dictionary<TranslatorCommand, Queue<PendingCommand>> Queues =
            new Dictionary<TranslatorCommand, Queue<PendingCommand>>();

        static EngineDispatcher()
        {
            // The only subscription in the whole app
            TranslatorHub.OnCommandCompleted += OnHubCompleted;
        }

        private static void Send(TranslatorCommand Command, List<object> Params, Action<bool, object> Completed, CancellationToken Token = default(CancellationToken))
        {
            // Called from the UI thread -> callback returns to the UI thread
            SynchronizationContext Context = SynchronizationContext.Current;

            var Item = new PendingCommand
            {
                Command = Command,
                Params = Params,
                Token = Token,
                Completed = (IsSuccess, Data) =>
                {
                    if (Completed == null)
                    {
                        return;
                    }

                    if (Context == null)
                    {
                        Completed(IsSuccess, Data);
                    }
                    else
                    {
                        Context.Post(State => Completed(IsSuccess, Data), null);
                    }
                }
            };

            bool StartNow;

            lock (QueueLock)
            {
                Queue<PendingCommand> Pending;
                if (!Queues.TryGetValue(Command, out Pending))
                {
                    Pending = new Queue<PendingCommand>();
                    Queues[Command] = Pending;
                }

                Pending.Enqueue(Item);
                StartNow = Pending.Count == 1;
            }

            if (StartNow)
            {
                Run(Item);
            }
        }

        private static void Run(PendingCommand Item)
        {
            if (Item.Token.IsCancellationRequested)
            {
                OnHubCompleted(Item.Command, false, null);
                return;
            }

            // Always ends with exactly one OnCommandCompleted, success or not
            TranslatorHub.Execute(Item.Command, Item.Params);
        }

        private static void OnHubCompleted(TranslatorCommand Command, bool IsSuccess, object Data)
        {
            PendingCommand Current;
            PendingCommand Next = null;

            lock (QueueLock)
            {
                Queue<PendingCommand> Pending;
                if (!Queues.TryGetValue(Command, out Pending) || Pending.Count == 0)
                {
                    return;
                }

                Current = Pending.Dequeue();

                if (Pending.Count > 0)
                {
                    Next = Pending.Peek();
                }
            }

            try
            {
                Current.Completed(IsSuccess && !Current.Token.IsCancellationRequested, Data);
            }
            finally
            {
                if (Next != null)
                {
                    Run(Next);
                }
            }
        }

        #endregion

        #region Lang Get Set Api
        public static bool SetFromAndTo(string From, string To)
        {
            bool FromOk = SetFrom(From);
            bool ToOk = SetTo(To);

            return FromOk && ToOk;
        }
        public static bool SetFrom(P_Language From)
        {
            return SetFrom(From.Name);
        }
        public static bool SetTo(P_Language From)
        {
            return SetTo(From.Name);
        }

        public static bool SetFrom(string From)
        {
            return TranslatorHub.Execute(TranslatorCommand.SetFrom, P_Params.Set(From)).IsSuccess;
        }
        public static bool SetTo(string To, int Param = 0)
        {
            // TranslatorHub reads Params[1] as int
            return TranslatorHub.Execute(TranslatorCommand.SetTo, P_Params.Set(To, Param)).IsSuccess;
        }
        public static void GetFromAndTo(out P_Language From, out P_Language To)
        {
            From = GetFrom();
            To = GetTo();
        }
        public static P_Language GetFrom()
        {
            return GetLanguage(TranslatorCommand.GetFrom, "From");
        }
        public static P_Language GetTo()
        {
            return GetLanguage(TranslatorCommand.GetTo, "To");
        }
        private static P_Language GetLanguage(TranslatorCommand Command, string Label)
        {
            var Result = TranslatorHub.Execute(Command);

            if (Result.IsSuccess)
            {
                if (Result.Values[0] != null)
                {
                    return Result.Values[0] as P_Language;
                }

                MessageBoxExtend.Show(
                    NIMApp.WorkWin,
                    "Msg",
                    TranslatorHub.Name() + "->" + Label + " is an unsupported language",
                    PreviewDialogSeverity.Information);
            }

            return P_Language.English;
        }

        #endregion

        #region Link Event

        public static void LinkEvent(LinkAction Action, string Key, P_String Previous, P_String Current)
        {
            var Mod = NIMApp.WorkWin?.ActiveTab?.Mod;
            var FileUniqueKey = NIM_Engine.GetFileUniqueKey();
            var ListView = NIMApp.WorkWin?.ActiveTab?.TransListView;

            if (ListView == null || Mod == null)
            {
                return;
            }

            GetFromAndTo(out P_Language From, out P_Language To);

            if (FileUniqueKey <= 0) return;

            if (Action == LinkAction.Set)
            {
                //History Synchronization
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
                                FakeGrid GetRow = ListView.KeyToFakeGrid(Key);

                                if (GetRow == null)
                                {
                                    return;
                                }

                                GetRow.SyncData(Mod, out bool IsCloud);

                                ID = HistoryDBCache.AddHistory(
                                new HistoryItem(FileUniqueKey, Key, ToCode,
                                GetRow.Translated,
                                0,
                                DateTime.Now,
                                Current.RangeID
                                ));

                                HistoryDBCache.CheckPreviousHistoryItem(ID, FileUniqueKey,
                                    To, Key, GetRow.Translated, out int TargetID);
                                if (TargetID > 0)
                                {
                                    HistoryDBCache.DeleteHistory(FileUniqueKey, TargetID);
                                }
                            }
                            else
                            {
                                if (Previous.String == Current.String) return;

                                //We need to prevent system-translated data from polluting the history. However, we need a way to save the previous record translated by the system.
                                ID = HistoryDBCache.AddHistory(
                                  new HistoryItem(FileUniqueKey, Key, ToCode,
                                  Previous.String,
                                  0,
                                  DateTime.Now,
                                  Previous.RangeID
                                  ));

                                HistoryDBCache.CheckPreviousHistoryItem(ID, FileUniqueKey, To, Key, Previous.String, out int TargetID);
                                if (TargetID > 0)
                                {
                                    HistoryDBCache.DeleteHistory(FileUniqueKey, TargetID);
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
                }
            }

            if (Action == LinkAction.Set)
            {
                //Data Synchronization
                {
                    if (Current != null)
                    {
                        if (Current.Type != (uint)P_StringType.System)
                        {
                            if (Current.String == null || Current.String.Length == 0)
                            {
                                CloudDBCache.DeleteCache(FileUniqueKey, Key, To);
                                LocalDBCache.DeleteCache(FileUniqueKey, Key, To);
                            }
                            else
                            {
                                try
                                {
                                    var GetRow = ListView.KeyToFakeGrid(Key);

                                    if (GetRow == null)
                                    {
                                        return; 
                                    }

                                    var Original = GetRow.RealSource;

                                    if (string.IsNullOrEmpty(Original))
                                    {
                                        Original = ListView.KeyToFakeGrid(Key).Source;
                                    }

                                    int ID = 0;
                                    var CloudQuery = CloudDBCache.FindCacheAndID(FileUniqueKey, Key, To, ref ID);
                                    var LocalQuery = LocalDBCache.FindCache(FileUniqueKey, Key, To);

                                    if (CloudQuery.Equals(LocalQuery))
                                    {
                                        CloudDBCache.DeleteCacheByID(ID);

                                        CloudQuery = string.Empty;
                                    }

                                    if ((LocalQuery == Current.String || CloudQuery == Current.String) == false)
                                    {
                                        LocalDBCache.UpdateLocalTransItem(FileUniqueKey, Key, To, Original, Current.String, 0);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                }
            }
        }
        #endregion

        #region Batch API

        public static bool BatchCheck(TranslatorCommand SubCommand)
        {
            var Result = TranslatorHub.Execute(TranslatorCommand.Batch_CheckControl, SubCommand);
            return Result.IsSuccess && (bool)Result.Values[0];
        }

        public static bool BatchControl(TranslatorCommand SubCommand)
        {
            var Result = TranslatorHub.Execute(TranslatorCommand.Batch_Control, SubCommand);
            return Result.IsSuccess && (bool)Result.Values[0];
        }

        /// <summary>
        /// Completed(true) means prepare succeeded and the batch is ready to start
        /// </summary>
        public static void PrepareAsync(Func<List<string>, string, List<string>> ResolveLinks, Action<bool> Completed)
        {
            Send(TranslatorCommand.PrepareAsync, P_Params.Set(ResolveLinks), (IsSuccess, Data) =>
            {
                Completed?.Invoke(IsSuccess && BatchCheck(TranslatorCommand.Start));
            });
        }

        public static void CancelAsync(Action<bool> Completed = null)
        {
            if (TranslatorHub.IsNull())
            {
                Completed?.Invoke(true);
                return;
            }

            Send(TranslatorCommand.CancelAsync, P_Params.Set(), (IsSuccess, Data) =>
            {
                Completed?.Invoke(IsSuccess);
            });
        }

        #endregion

        #region EngineApi

        //string, object, string, object
        /// <summary>
        /// Protect the translation object being entered by the user from being changed
        /// </summary>
        /// <param name="Item"></param>
        /// <returns></returns>
        public static object BaseUnitStateChanged(string ID, object Item, object State)
        {
            return null;
        }
        public static void Init()
        {
            HumanTranslationApi.WaitHumanInput += new AwaitHumanTranslationHandler((Send) =>
            {
                if (NIMApp.WorkWin == null)
                {
                    return string.Empty;
                }

                InteractiveView NInteractiveView = null;

                Application.Current.Dispatcher.Invoke(new Action(() =>
                {
                    NInteractiveView = new InteractiveView();
                    NInteractiveView.Owner = NIMApp.WorkWin;
                    NInteractiveView.SetSend(Send);
                }));

                while (!NInteractiveView.CanExit)
                {
                    Thread.Sleep(500);
                }

                string Received = NInteractiveView.Received;

                Application.Current.Dispatcher.Invoke(new Action(() =>
                {
                    NInteractiveView.CanClose = true;
                    NInteractiveView.Close();
                }));

                return Received;
            });

            var EngineEvents = EngineEvents<BaseUnit>.GetInstance();

            EngineEvents.SetDataCall += Recv;
            EngineEvents.SetBaseUnitStateChangedCallback += BaseUnitStateChanged;

            RegListener("PreLog", new List<int>() { 2 }, new Action<int, object>((Sign, Any) =>
            {
                if (Sign == 2)
                {
                    if (Any is PreTranslateCall)
                    {
                        PreTranslateCall GetCall = (PreTranslateCall)Any;

                        UIHelper.NodeCallCallback(GetCall.Name, GetCall);
                    }
                }
            }));

            RegListener("MainLog", new List<int>() { 0 }, new Action<int, object>((Sign, Any) =>
            {
                if (Sign == 0)
                {
                    if (Any is string)
                    {
                        LogHelper.SetMainLog((string)Any);
                    }
                }
            }));

            RegListener("InputOutputLog", new List<int>() { 3, 5 }, new Action<int, object>((Sign, Any) =>
            {
                if (Sign == 5 || Sign == 3)
                {
                    long Length = 0;

                    if (Any is AICall)
                    {
                        AICall GetCall = (AICall)Any;

                        UIHelper.NodeCallCallback(GetCall.Name, GetCall);

                        if (GetCall.SendString != null)
                        {
                            Length = GetCall.SendString.Length;
                        }

                        LogHelper.SetInputLog(GetCall.Name + "->\n" + GetCall.SendString);
                        LogHelper.SetOutputLog(GetCall.Name + "->\n" + GetCall.ReceiveString);
                    }
                    if (Any is PlatformCall)
                    {
                        PlatformCall GetCall = (PlatformCall)Any;

                        UIHelper.NodeCallCallback(GetCall.Name, GetCall);

                        if (GetCall.SendString != null)
                        {
                            Length = GetCall.SendString.Length;
                        }

                        LogHelper.SetInputLog(GetCall.Name + "->\n" + GetCall.SendString);
                        LogHelper.SetOutputLog(GetCall.Name + "->\n" + GetCall.ReceiveString);
                    }

                    if (NIMApp.ChartDataRef != null)
                    {
                        NIMApp.ChartDataRef.SetCurrent(Length);
                    }
                }
            }));
        }

        #endregion

        #region Translation API

        public static void TranslateAsync(UnitGroup Item, Action<bool, UnitGroup> Completed, CancellationToken CancellationToken = default(CancellationToken))
        {
            TranslateAsync(Item, GetFrom(), GetTo(), Completed, CancellationToken);
        }
        public static void TranslateAsync(UnitGroup Item, P_Language From, P_Language To, Action<bool, UnitGroup> Completed, CancellationToken CancellationToken = default(CancellationToken))
        {
            TranslatorHub.TryGetLink(out P_Dict<string, P_String> LinkRef);

            var Req = new EngineRequest(
                TranslatorHub.ID(),
                null,
                LinkRef,
                string.Empty,
                Item,
                true,
                From,
                To);

            TranslateAsync(Req, Completed, CancellationToken);
        }
        public static void TranslateAsync(EngineRequest Req, Action<bool, UnitGroup> Completed, CancellationToken CancellationToken = default(CancellationToken))
        {
            // The token goes into Params[1] so the translator itself can stop
            Send(TranslatorCommand.TranslateAsync, P_Params.Set(Req, CancellationToken), (IsSuccess, Data) =>
            {
                var Result = Data as UnitGroup;
                Completed?.Invoke(IsSuccess && Result != null, Result);
            }, CancellationToken);
        }

        #endregion

        #region Listener

        public class RecvListener
        {
            public string Key = "";
            public List<int> ActiveIDs = new List<int>();
            public Action<int, object> Method = null;

            public RecvListener(string Key, List<int> ActiveIDs, Action<int, object> Func)
            {
                this.Key = Key;
                this.ActiveIDs = ActiveIDs;
                this.Method = Func;
            }
        }

        private static ReaderWriterLockSlim ListenersLock = new ReaderWriterLockSlim();
        public static void RemoveListener(string Key)
        {
            ListenersLock.EnterWriteLock();
            try
            {
                for (int i = 0; i < RecvListeners.Count; i++)
                {
                    if (RecvListeners[i].Key.Equals(Key))
                    {
                        RecvListeners.RemoveAt(i);
                        break;
                    }
                }
            }
            finally
            {
                ListenersLock.ExitWriteLock();
            }
        }

        public static void RegListener(string Key, List<int> ActiveIDs, Action<int, object> Action)
        {
            ListenersLock.EnterWriteLock();
            try
            {
                foreach (var Get in RecvListeners)
                {
                    if (Get.Key.Equals(Key))
                    {
                        return;
                    }
                }

                RecvListeners.Add(new RecvListener(Key, ActiveIDs, Action));
            }
            finally
            {
                ListenersLock.ExitWriteLock();
            }
        }

        public static List<RecvListener> RecvListeners = new List<RecvListener>();

        //Null = 0, CacheCall = 1, PreTranslateCall = 2, PlatformCall = 3, AICall = 5
        public static void Recv(int Sign, object Any)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    for (int i = 0; i < RecvListeners.Count; i++)
                    {
                        if (RecvListeners[i].ActiveIDs.Contains(Sign))
                        {
                            RecvListeners[i].Method.Invoke(Sign, Any);
                        }
                    }
                }
                catch { }
            });
        }

        public static void LogCall(string Log)
        {
            if (NIMApp.WorkWin != null)
            {
                NIMApp.WorkWin.Dispatcher.Invoke(new Action(() =>
                {
                    NIMApp.WorkWin.MainLog.Text = Log;
                }));
            }
        }

        #endregion
    }

    public class TranslatorHistoryCache
    {
        public DateTime ChangeTime;
        public string Translated = "";
        public bool IsCloud = false;

        public TranslatorHistoryCache(string Translated, bool IsCloud)
        {
            this.ChangeTime = DateTime.Now;
            this.Translated = Translated;
            this.IsCloud = IsCloud;
        }
    }
    public enum StateControl
    {
        Null = 0, Run = 1, Pause = 2, Cancel = 3
    }
}