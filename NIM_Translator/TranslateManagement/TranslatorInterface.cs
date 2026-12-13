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

namespace NIM.TranslateManage
{
    public class TranslatorInterface
    {
        public static bool SetFromAndTo(string From, string To)
        {
            int SuccessCount = 0;
            if (TranslatorHub.Execute(TranslatorCommand.SetFrom, P_Params.Set(From)).IsSuccess)
            {
                SuccessCount++;
            }
            if (TranslatorHub.Execute(TranslatorCommand.SetTo, P_Params.Set(To)).IsSuccess)
            {
                SuccessCount++;
            }
            if (SuccessCount == 2)
            {
                return true;
            }
            return false;
        }

        public static void GetFromAndTo(out P_Language From,out P_Language To)
        {
            From = P_Language.English;
            To = P_Language.English;

            var TryGetFrom = TranslatorHub.Execute(TranslatorCommand.GetFrom);
            if (TryGetFrom.IsSuccess)
            {
                if (TryGetFrom.Values[0] != null)
                {
                    From = TryGetFrom.Values[0] as P_Language;
                }
                else
                {
                    MessageBoxExtend.Show(NIMApp.WorkWin, "Msg", TranslatorHub.GetCurrentName() + "->" + "From is an unsupported language", PreviewDialogSeverity.Information);
                }
            }

            var TryGetTo = TranslatorHub.Execute(TranslatorCommand.GetTo);
            if (TryGetTo.IsSuccess)
            {
                if (TryGetTo.Values[0] != null)
                {
                    To = TryGetTo.Values[0] as P_Language;
                }
                else
                {
                    MessageBoxExtend.Show(NIMApp.WorkWin, "Msg", TranslatorHub.GetCurrentName() + "->" + "To is an unsupported language", PreviewDialogSeverity.Information);
                }
            }
        }
        public static P_Language GetFrom()
        {
            var TryGetFrom = TranslatorHub.Execute(TranslatorCommand.GetFrom);

            if (TryGetFrom.IsSuccess)
            {
                if (TryGetFrom.Values[0] != null)
                {
                    return TryGetFrom.Values[0] as P_Language;
                }
                else
                {
                    MessageBoxExtend.Show(
                        NIMApp.WorkWin,
                        "Msg",
                        TranslatorHub.GetCurrentName() + "->" + "From is an unsupported language",
                        PreviewDialogSeverity.Information);
                }
            }

            return P_Language.English;
        }
        public static P_Language GetTo()
        {
            var TryGetTo = TranslatorHub.Execute(TranslatorCommand.GetTo);

            if (TryGetTo.IsSuccess)
            {
                if (TryGetTo.Values[0] != null)
                {
                    return TryGetTo.Values[0] as P_Language;
                }
                else
                {
                    MessageBoxExtend.Show(
                        NIMApp.WorkWin,
                        "Msg",
                        TranslatorHub.GetCurrentName() + "->" + "To is an unsupported language",
                        PreviewDialogSeverity.Information);
                }
            }

            return P_Language.English;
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

                        UIHelper.NodeCallCallback(GetCall.Name,GetCall);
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