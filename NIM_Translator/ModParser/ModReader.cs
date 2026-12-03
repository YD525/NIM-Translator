using System.Collections.Generic;
using NIMEngine.Game;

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

        public P_ModContent Get()
        {
            if (Readers.ContainsKey(this.Key))
            { 
                return Readers[this.Key];
            }

            return null;
        }
        public int Save(P_ModContent Content)
        {
            NIMEngine.Game.P_ModReader.SaveStarting = new P_ModReader.ModFileSaveStarting((ref string Path) => {
                
            });

            var EffectedCount = NIMEngine.Game.P_ModReader.Save(this.Key, Content);
            
            return EffectedCount;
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
