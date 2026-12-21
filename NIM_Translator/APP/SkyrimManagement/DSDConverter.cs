using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NIM.ApplicationLayer;
using NIM.EngineApi;
using NIMEngine;
using NIMEngine.ADO;
using NIMEngine.Engine.Translate;
using NIMEngine.Memory;

namespace NIM.SkyrimManagement
{
    public class DSDItem
    {
        public string editor_id { get; set; } = "";
        public string form_id { get; set; } = "";

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? index { get; set; } = null;//Oh no, I just suddenly thought of a problem.
        public string type { get; set; } = "";
        public string original { get; set; } = "";
        public string @string { get; set; } = "";

        public string GetUniqueKey()
        {
            return string.Join("#",
                editor_id ?? "",
                form_id ?? "",
                index.HasValue ? index.Value.ToString() : "null",
                type ?? ""
            );
        }
    }
    public class DSDFile
    {
        public List<DSDItem> DSDItems = new List<DSDItem>();
    }
    public class DSDConverter
    {
        public static string Version = "1.2";
 
        public static DSDFile RecordsToDSDFile(ModFile Mod)
        {
            if (Mod.EspReader == null)
            {
                return null;
            }

            var EspInstance = Mod.EspReader;

            if (TranslatorHub.TryGetLink(out P_Dict<string, P_String> LinkRef))
            {
                DSDFile NewDSDFile = new DSDFile();
                List<DSDItem> DSDItems = new List<DSDItem>();

                for (int i = 0; i < EspInstance.Records.Count; i++)
                {
                    string GetKey = EspInstance.Records.ElementAt(i).Key;
                    var Record = EspInstance.Records[GetKey];

                    var Link = LinkRef;

                    string GetTransData = null;

                    GetTransData = Link[Record.UniqueKey]?.String;

                    if (GetTransData != null)
                    {
                        if (GetTransData.Length > 0 && GetTransData != Record.String)
                        {
                            var FakeGrid = Mod.ListView.KeyToFakeGrid(GetKey);
                            var Source = FakeGrid.GetSource();
                            if (string.IsNullOrEmpty(Source))
                            {
                                Source = Record.String;
                            }

                            DSDItem NDSDItem = new DSDItem();
                            NDSDItem.editor_id = Record.EditorID;
                            NDSDItem.form_id = Record.FormID;
                            NDSDItem.type = Record.ParentSig + " " + Record.ChildSig;
                            NDSDItem.original = Source;
                            NDSDItem.@string = GetTransData;
                            NDSDItem.index = Record.DSDIndex;
                            DSDItems.Add(NDSDItem);
                        }
                    }
                }

                NewDSDFile.DSDItems = DSDItems;

                return NewDSDFile;
            }
            else
            {
                MessageBoxExtend.Show(NIMApp.WorkWin, "Msg", TranslatorHub.Name() + "->" + "The current version only supports the default P_Dict<string, P_String> Link. Links implemented by plugins themselves are not supported yet.\n Please switch to a different translator.", PreviewDialogSeverity.Information);
                return null;
            }
        }

        public static Dictionary<string, string> GetDSDKeysMap(ModFile Mod)
        {
            if (Mod.EspReader == null)
            {
                return null;
            }

            var EspInstance = Mod.EspReader;

            Dictionary<string, string> Map = new Dictionary<string, string>();

            for (int i = 0; i < EspInstance.Records.Count; i++)
            {
                string GetKey = EspInstance.Records.ElementAt(i).Key;
                var Record = EspInstance.Records[GetKey];

                DSDItem NDSDItem = new DSDItem();
                NDSDItem.editor_id = Record.EditorID;
                NDSDItem.form_id = Record.FormID;
                NDSDItem.type = Record.ParentSig + " " + Record.ChildSig;
                NDSDItem.index = Record.DSDIndex;

                Map[NDSDItem.GetUniqueKey()] = GetKey;
            }

            return Map;
        }

        public static int DSDFileToRecords(string Json, Dictionary<string, string> Map, ModFile Mod)
        {
            if (Mod.EspReader == null)
            {
                return -1;
            }

            var EspInstance = Mod.EspReader;

            int GetFileUniqueKey = NIM_Engine.GetFileUniqueKey();

            if (TranslatorHub.TryGetLink(out P_Dict<string, P_String> LinkRef) && GetFileUniqueKey > 0)
            {
                DSDFile File = JsonConvert.DeserializeObject<DSDFile>(Json);

                if (File == null || File.DSDItems == null)
                    return 0;

                int Count = 0;

                foreach (DSDItem Item in File.DSDItems)
                {
                    if (Map.TryGetValue(Item.GetUniqueKey(), out string RecordKey))
                    {
                        var Record = EspInstance.Records[RecordKey];

                        if (!string.IsNullOrWhiteSpace(Item.@string))
                        {
                            string AutoOriginal = "";

                            var FakeGrid = Mod.ListView.KeyToFakeGrid(RecordKey);
                            var Source = FakeGrid.GetSource();

                            if (string.IsNullOrEmpty(Source))
                            {
                                Source = Record.String;
                            }

                            AutoOriginal = Source;

                            if (!string.IsNullOrWhiteSpace(Item.original))
                            {
                                AutoOriginal = Item.original;
                            }

                            LinkRef[RecordKey] = new P_String(Item.@string,P_StringType.System);

                            if (CloudDBCache.AddCache(GetFileUniqueKey, RecordKey, EngineDispatcher.GetTo(), AutoOriginal, Item.@string, "DSD"))
                            {
                                FakeGrid.Source = AutoOriginal;
                                FakeGrid.Translated = Item.@string;

                                FakeGrid.SyncUI(Mod.ListView);

                                Count++;
                            }
                        }
                    }
                }

                return Count;
            }

            return -1;
        }
    }
}
