using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
namespace GreenHellAssistant {
    // Never change a tree template or force DestroyMe. The game's own hit path
    // picks the cut section, handles effects, and decides whether the hit is legal.
    internal sealed class TreeHit {
        readonly object hit;
        readonly FieldInfo field;
        readonly PropertyInfo property;
        readonly float before,boost;
        bool restored;
        TreeHit(object hit, FieldInfo field,PropertyInfo property,float before,float boost){
            this.hit=hit;this.field=field;this.property=property;this.before=before;this.boost=boost;
        }
        static bool IsTree(object item,object info){
            if(info==null||Game.Bool(info,"m_CantDestroy")||Game.Bool(item,"m_IsFallen")||
               Game.Bool(item,"m_InInventory")||Game.Bool(item,"m_InStorage")||Game.Bool(item,"m_InPlayersHand"))return false;
            var id=Game.Str(info,"m_ID").ToLowerInvariant();
            if(id.StartsWith("building_")||id.Contains("_fallen")||id.EndsWith("_cut")||id.Contains("stump"))return false;
            if(Rules.Cargo(Game.Str(info,"m_ID"))||Rules.Stick(Game.Str(info,"m_ID")))return false;
            if(Game.Bool(item,"m_IsTree"))return true;
            var kind=Game.Str(info,"m_Type").Replace("_","").ToLowerInvariant();
            return kind=="tree"||kind=="bambootree"||kind=="bigtree"||kind=="smalltree"||
                kind=="palmtree"||id.StartsWith("tree_bamboo_")||id.StartsWith("bamboo_tree_");
        }
        static float Hp(object obj){
            object v=Game.Read(obj,"m_Health");
            return v is float n&&n>0&&n<1000000?n:0;
        }
        public static TreeHit Begin(object receiver,object hit){
            if(receiver==null||hit==null||hit.GetType().IsValueType)return null;
            var item=Game.Read(receiver,"m_Item")??receiver;
            var info=Game.Read(item,"m_Info");
            if(!IsTree(item,info))return null;
            if(!(Game.Read(hit,"m_Damage") is float damage)||!(damage>0&&damage<1000000))return null;
            object wood=ReferenceEquals(receiver,item)?Game.Read(item,"m_DestroyableObject"):receiver;
            float hp=Hp(info);
            // CutData on the live trunk can differ from the parent item's health.
            foreach(var source in new[]{wood,info}){
                if(Game.Read(source,"m_CutData") is IEnumerable sections)
                    foreach(object section in sections)hp=Math.Max(hp,Hp(section));
            }
            if(hp<=0||damage>=hp+1)return null;
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
            var type=hit.GetType();
            var f=type.GetField("m_Damage",flags);
            var p=f==null?type.GetProperty("m_Damage",flags):null;
            if(f!=null?(f.IsInitOnly||f.FieldType!=typeof(float)):(p==null||!p.CanWrite||p.PropertyType!=typeof(float)))return null;
            var scope=new TreeHit(hit,f,p,damage,hp+1);
            try{scope.Set(scope.boost);return scope;}catch{scope.Restore();return null;}
        }
        void Set(float value){
            if(field!=null)field.SetValue(hit,value);else property.SetValue(hit,value,null);
        }
        public void Restore(){
            if(restored)return;
            restored=true;
            if(Equals(Game.Read(hit,"m_Damage"),boost))Set(before);
        }
    }

    internal static class CarryRules {
        internal static bool Bamboo(string id){
            switch(id?.Replace("_","").ToLowerInvariant()){
                case "bamboolog":case "bamboolongstick":return true;
                default:return false;
            }
        }
        internal static bool SameBamboo(string held,string next)=>Bamboo(held)&&string.Equals(held,next,StringComparison.OrdinalIgnoreCase);
        public static int Capacity(int slots,int scale,bool rootInHand){
            if(slots<0)return 0;
            return rootInHand?Rules.Capacity(slots,scale):checked(slots*Rules.Scale(scale));
        }
        // Decline mixed-purpose slots so changing the multiplier cannot expand weapons or other items.
        static HashSet<string> Restrictions(object slot){
            var found=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Add(object value){
                var id=value?.ToString()?.Trim();
                if(!string.IsNullOrEmpty(id))found.Add(id);
            }
            foreach(string field in new[]{"m_ItemIDList","m_ItemID","m_ItemTypeList","m_ItemType"}){
                var ids=Game.Read(slot,field);
                if(ids is IEnumerable list&&!(ids is string)){
                    foreach(var id in list)Add(id);
                }else Add(ids);
            }
            return found;
        }
        internal static bool Accepts(object slot,string id)=>Restrictions(slot).Contains(id);
        internal static bool SavedSlot(string name,out string kind,out int index){
            kind="";index=-1;
            const string prefix="GHA_Wood_";
            if(name==null||name.Length>48||!name.StartsWith(prefix,StringComparison.Ordinal))return false;
            int cut=name.LastIndexOf('_');
            if(cut<=prefix.Length||cut==name.Length-1||name.Length-cut>4)return false;
            kind=name.Substring(prefix.Length,cut-prefix.Length);
            if(!Rules.PackMaterial(kind))return false;
            string number=name.Substring(cut+1);
            if(number.Length>1&&number[0]=='0')return false;
            int n=0;
            foreach(char digit in number){
                if(digit<'0'||digit>'9')return false;
                n=n*10+digit-'0';
            }
            if(n>=48*(Rules.MaxBoost-1))return false;
            index=n;return true;
        }
        public static bool SameMaterialFilter(object a,object b){
            var allowed=Restrictions(a);
            return allowed.Count>0&&allowed.SetEquals(Restrictions(b))&&MaterialKind(b)!="";
        }
        public static bool RopeOnly(object slot){
            var ids=Restrictions(slot);
            return ids.Count==1&&ids.Contains("Rope");
        }
        public static string MaterialKind(object slot){
            var found=Restrictions(slot);
            if(found.Contains("Rope")&&found.Count!=1)return "";
            string kind="";
            foreach(string id in found){
                if(!Rules.PackMaterial(id))return "";
                if(kind==""||String.CompareOrdinal(id,kind)<0)kind=id;
            }
            return kind;
        }
        public static bool Occupied(object slot){
            var items=Game.Read(slot,"m_Items") as IList;
            return Game.Read(slot,"m_Item")!=null||(items!=null&&items.Count>0)||Game.Call(slot,"IsOccupied") is true;
        }
    }
}
