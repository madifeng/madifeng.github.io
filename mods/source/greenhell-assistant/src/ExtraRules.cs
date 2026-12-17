using System;
using System.Collections.Generic;
namespace GreenHellAssistant {
    // Pure rules for the quick-drop shortcut and vine harvesting. Kept free of Unity
    // types so the offline verification project can exercise them directly.
    internal static class DropRules {
        // Pick the backpack candidate to throw: preferred IDs in configured order first,
        // otherwise the first eligible backpack item.
        public static int Pick(IList<string> preferred,IList<string> backpack){
            if(backpack==null||backpack.Count==0)return -1;
            if(preferred!=null)
                foreach(string want in preferred){
                    if(string.IsNullOrEmpty(want))continue;
                    for(int i=0;i<backpack.Count;i++)
                        if(string.Equals(backpack[i],want,StringComparison.OrdinalIgnoreCase))return i;
                }
            return 0;
        }
        public static string[] Split(string raw){
            if(string.IsNullOrEmpty(raw))return new string[0];
            var list=new List<string>();
            foreach(string part in raw.Split(',')){
                string s=part.Trim();
                if(s.Length>0)list.Add(s);
            }
            return list.ToArray();
        }
    }
    internal static class VineRules {
        public const string Liane="Liane_ToHoldHarvest";
        // Extra copies granted on top of the native harvest; scale is clamped to 1..10.
        public static int Extra(int scale)=>scale<=1?0:Math.Min(scale,10)-1;
        public static bool IsLiane(string name,string id)=>
            string.Equals(name,Liane,StringComparison.OrdinalIgnoreCase)||
            string.Equals(id,Liane,StringComparison.OrdinalIgnoreCase);
        public static bool InRadius(float dx,float dy,float dz,int meters){
            if(meters<=0)return false;
            float limit=meters;
            return dx*dx+dy*dy+dz*dz<=limit*limit;
        }
    }
}