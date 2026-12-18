using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NIM.ApplicationLayer;
using NIM.ModParser;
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
    }
    public class DSDFile
    {
        public List<DSDItem> DSDItems = new List<DSDItem>();
    }
    public class DSDConverter
    {
        public static string Version = "1.1";
 
        public static DSDFile RecordsToDSDFile(ModFile Mod,EspReader EspInstance)
        {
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
                            DSDItem NDSDItem = new DSDItem();
                            NDSDItem.editor_id = Record.EditorID;
                            NDSDItem.form_id = Record.FormID;
                            NDSDItem.type = Record.ParentSig + " " + Record.ChildSig;
                            NDSDItem.original = Record.String;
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
    }
}
