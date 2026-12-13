using System;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using NIM.EngineApi;
using NIM.UIManagement;
using NIMEngine;
using NIMEngine.ADO;
using NIMEngine.Engine.Translate;
using NIMEngine.Memory;
using NIMEngine.Platform;

namespace NIM
{
    /// <summary>
    /// Interaction logic for TraditionalConvert.xaml
    /// </summary>
    public partial class TraditionalConvert : Window
    {
        private TranslateView _Owner;
        public TraditionalConvert(TranslateView Owner)
        {
            InitializeComponent();
            this._Owner = Owner;
        }
     
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            this.Owner = _Owner._Parent;
        }

        public Thread ConvertTrd = null;
        private void ConvertCurrent_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            string GetOriginal = _Owner.FromStr.Text;
            ConvertTrd = new Thread(() =>
            {
                string Result = NIM_Engine.InvokePluginMethod("SimplifiedToTraditionalByReq", new object[2] { GetOriginal, ProxyHub.CurrentProxy });

                if (!string.IsNullOrEmpty(Result))
                {
                    _Owner.Dispatcher.Invoke(new Action(() => {
                        _Owner.ToStr.Text = Result;
                    }));
                }

                ConvertTrd = null;
            });
            ConvertTrd.Start();
        }

        private void ConvertAll_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            ConvertTrd = new Thread(() =>
            {
                int Total = 0;


                for (int i = 0; i < _Owner.TransListView.RealLines.Count; i++)
                {
                    if (_Owner.TransListView.RealLines[i].Score <= 0)
                    {
                        continue;
                    }

                    string Source = _Owner.TransListView.RealLines[i].Source;

                    bool IsCloud = false;
                    _Owner.TransListView.RealLines[i].SyncData(this._Owner.Mod, ref IsCloud);

                    if (_Owner.TransListView.RealLines[i].Translated.Length == 0)
                    {
                        Total++;
                    }
                }

                int Current = 0;
                for (int i = 0; i < _Owner.TransListView.RealLines.Count; i++)
                {
                    if (_Owner.TransListView.RealLines[i].Score <= 0)
                    {
                        continue;
                    }

                    string Source = _Owner.TransListView.RealLines[i].Source;

                    bool IsCloud = false;
                    _Owner.TransListView.RealLines[i].SyncData(this._Owner.Mod,ref IsCloud);

                    if (_Owner.TransListView.RealLines[i].Translated.Length == 0)
                    {
                        Current++;

                        var Result = NIM_Engine.InvokePluginMethod("SimplifiedToTraditionalByReq", new object[2] { Source, ProxyHub.CurrentProxy });

                        if (!string.IsNullOrEmpty(Result))
                        {
                            _Owner.TransListView.RealLines[i].Translated = Result;
                        }

                        var Key = _Owner.TransListView.RealLines[i].Key;

                        TranslatorHub.TryGetLink(out P_Dict<string, P_String> Link);

                        Link[Key] = new P_String(Result,P_StringType.System);

                        ConvertAllBtn.Dispatcher.Invoke(new Action(() => {
                            _Owner.TransListView.RealLines[i].SyncData(_Owner.Mod, ref IsCloud);
                        }));

                        CloudDBCache.AddCache(NIM_Engine.GetFileUniqueKey(), Key, EngineDispatcher.GetTo(), Source, Result, "繁化姬");

                        ConvertAllBtn.Dispatcher.Invoke(new Action(() => {
                            _Owner.TransListView.RealLines[i].SyncUI(_Owner.TransListView);
                        }));
                    } 

                    ConvertAllBtn.Dispatcher.Invoke(new Action(() => {
                        ConvertAllBtn.Content = string.Format("Converting ({0}/{1})", Current, Total);
                    }));
                }

                ConvertAllBtn.Dispatcher.Invoke(new Action(() => {
                    ConvertAllBtn.Content = "All to Traditional";
                }));

                ConvertTrd = null;
            });
            ConvertTrd.Start();
        }
    }
}
