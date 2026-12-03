using System.Collections.Generic;
using NIMEngine.Game;
using NIMEngine.Memory;

namespace NIM.ModParser
{
    public class Plugin_ModReader
    {
        public static Dictionary<string, P_ModContent> Readers = new Dictionary<string, P_ModContent>();

        public string Key = "";

        public Plugin_ModReader(string Key, P_ModContent Content)
        { 
            this.Key = Key;
            if (!Readers.ContainsKey(Key))
            {
                Readers.Add(Key, Content); 
            }
        }

        private P_Dict<string, P_String> _LinkRef = null;
        public void Create(P_Dict<string, P_String> Link)
        {
            this._LinkRef = Link;
        }

        public P_ModContent Get()
        {
            if (Readers.ContainsKey(this.Key))
            { 
                return Readers[this.Key];
            }

            return null;
        }
        public int Save()
        {
            if (Readers.ContainsKey(this.Key))
            {
                int Modify = 0;

                foreach(var GetKey in Readers[Key].Lines.Keys)
                {
                    var Link = _LinkRef[GetKey];

                    if (Link != null)
                    {
                        Readers[Key].Lines[GetKey].Data = Link.String;
                        Modify++;
                    }
                }

                if (Modify != 0)
                {
                    NIMEngine.Game.P_ModReader.SaveStarting = new P_ModReader.ModFileSaveStarting((ref string Path) => {

                    });

                    var EffectedCount = NIMEngine.Game.P_ModReader.Save(this.Key, Readers[this.Key]);

                    return EffectedCount;
                }
            }

            return -1;
        }

        public void Close()
        {
            if (Readers.ContainsKey(this.Key))
            {
                Readers.Remove(this.Key);
            }
        }
    }
}
