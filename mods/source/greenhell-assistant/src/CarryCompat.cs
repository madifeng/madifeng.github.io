using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace GreenHellAssistant {
    public sealed partial class Plugin {
        MethodInfo getHand;
        object[] rightArgs;
        int bambooPeak,ropePeak;
        string handStatus="等待肩扛物资",ropeStatus="等待读取背包";
        string ropeShape="等待背包内绳子";
        string lastRopeSearch="未尝试放入绳子";

        void BindHand(){
            var type=Game.T("Player");
            if(type==null)return;
            // GetCurrentItem also has a parameterless overload. Select only an actual hand enum.
            foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)){
                if(method.Name!="GetCurrentItem"||method.ContainsGenericParameters)continue;
                var parameters=method.GetParameters();
                if(parameters.Length!=1)continue;
                var hand=parameters[0].ParameterType;
                if(!hand.IsEnum||hand.Name!="Hand"||!Enum.IsDefined(hand,"Right"))continue;
                getHand=method;rightArgs=new[]{Enum.Parse(hand,"Right")};
                break;
            }
            checks.Add("Player.GetCurrentItem(Hand.Right) "+(getHand!=null?"已匹配":"未匹配"));
        }
        Component RightLoad(){
            var current=Game.Instance("Player") as Component;
            if(!current||getHand==null)return null;
            var value=getHand.Invoke(current,rightArgs) as Component;
            return value&&Game.T("HeavyObject")?.IsInstanceOfType(value)==true?value:null;
        }
        // The action prompt may check the held bundle before asking it for another slot.
        static void BeforeHeavyAction(){
            if(!Enabled(Feature.Haul)||Active.multiplier.Value<=1||Active.resizing)return;
            Active.Safe("检查肩扛物资",()=>Active.CheckHand());
        }
        Component CheckHand(){
            var held=RightLoad();
            if(!held)return null;
            Expand(held);
            InspectLoad(held);
            return held;
        }
        static void AfterAttach(object __instance){
            if(Enabled(Feature.Haul)&&__instance is Component owner&&owner)
                Active.Safe("记录肩扛",()=>Active.InspectLoad(owner));
        }
        void InspectLoad(Component owner){
            if(!(Game.Read(owner,"m_Attached") is IDictionary attached)||
               !(Game.Read(owner,"m_DummiesToAttach") is IList anchors)){
                handStatus="未识别挂点或绑定列表";return;
            }
            string id=SessionRecord.Token(Game.ItemName(owner));
            int actual=1;
            foreach(var item in attached.Values)if(item is Component c&&c)actual++;
            if(id=="Bamboo_Log"||id=="Bamboo_Long_Stick")bambooPeak=Math.Max(bambooPeak,actual);
            handStatus=id+" "+actual+" 件，挂点总容量 "+(anchors.Count+1);
        }
        // Only offer our own unoccupied anchors if the native lookup returned no slot.
        // Item identity, interaction permission and attachment still run in the game.
        static void AfterFreeSlot(object __instance,ref Transform __result){
            if(__result||!Enabled(Feature.Haul)||Active.multiplier.Value<=1||
               !(__instance is Component t)||!t)return;
            try{
                if(!Active.extra.TryGetValue(t.GetInstanceID(),out var x)||!x.Shoulder||
                   !ReferenceEquals(x.Owner,t)||!ReferenceEquals(x.Slots,Game.Read(t,x.Field))||
                   !(Game.Read(t,"m_Attached") is IDictionary used))return;
                int goal=CarryRules.Capacity(x.Original,Active.multiplier.Value,true);
                if(used.Count<x.Original||used.Count>=goal)return;
                for(int i=0;i<x.Added.Count&&i+x.Original<goal;i++){
                    var anchor=x.Added[i];
                    if(!anchor||anchor.childCount!=0||used.Contains(anchor)||!x.Slots.Contains(x.Value(anchor)))continue;
                    __result=anchor;return;
                }
            }catch(Exception e){Active.handStatus="查找扩展挂点失败 · "+e.GetType().Name;}
        }
        static bool IsRope(string kind)=>string.Equals(kind,"Rope",StringComparison.OrdinalIgnoreCase);
        // Close the generic method over ItemSlot at registration so Harmony gets the exact
        // return type without a compile-time reference to the game assembly.
        static void AfterSearch<T>(object __instance,object __0,ref T __result) where T:class{
            var p=Active;
            if(!Enabled(Feature.Materials)||p.materialScale.Value<=1||p.resizing)return;
            try{
                if(!IsRope(Game.ItemName(__0)))return;
                if(__result!=null){p.lastRopeSearch="原版已找到空位";return;}
                p.lastRopeSearch="原版未找到空位";
                if(!(__instance is Component bag)||!bag)return;
                var pocket=Game.Str(Game.Read(__0,"m_Info"),"m_BackpackPocket");
                if(pocket!="Right"&&pocket!="Top")return;
                var list=Game.Read(bag,pocket=="Right"?"m_RightSlots":"m_TopSlots") as IList;
                foreach(var row in p.rows){
                    if(!ReferenceEquals(row.Owner,bag)||!ReferenceEquals(row.Slots,list)||!IsRope(row.Kind))continue;
                    int limit=Math.Min(row.Added.Count,row.Original*(Rules.Scale(p.materialScale.Value)-1));
                    for(int i=0;i<limit;i++){
                        var slot=row.Added[i];
                        if(!slot||!(slot is T result)||!list.Contains(slot)||Game.Bool(slot,"m_Blocked")||
                           !CarryRules.RopeOnly(slot)||CarryRules.Occupied(slot))continue;
                        // Never skip native item compatibility or insert an item ourselves.
                        if(!(Game.Call(slot,"CanInsertItem",__0) is true))continue;
                        __result=result;p.lastRopeSearch="找到可用的扩展格";return;
                    }
                }
            }catch(Exception e){p.lastRopeSearch="检查空位失败 · "+e.GetType().Name;}
        }

        // Unity may leave runtime lists empty after cloning. Transfer only the accepted
        // identifiers into independent collections. Never copy a live item or a weapon holder.
        static bool CopyFilter(Component original,Component target,string field){
            var value=Game.Read(original,field);
            if(value==null)return true;
            if(value is Array array)return Game.Write(target,field,array.Clone());
            if(value is IList list){
                var dest=Game.Read(target,field) as IList;
                if(dest==null||ReferenceEquals(list,dest)||dest.IsReadOnly||dest.IsFixedSize){
                    dest=Activator.CreateInstance(value.GetType()) as IList;
                    if(dest==null||!Game.Write(target,field,dest))return false;
                }
                dest.Clear();
                foreach(var entry in list)dest.Add(entry);
                return true;
            }
            return value is string||value.GetType().IsEnum?Game.Write(target,field,value):false;
        }
        static bool CopyFilters(Component original,Component target){
            foreach(string field in new[]{"m_ItemID","m_ItemType","m_ItemIDList","m_ItemTypeList"})
                if(!CopyFilter(original,target,field))return false;
            return true;
        }
        Component NewMaterialSlot(Component template,Component basis,string kind,int n,int groupSize){
            GameObject go=null;
            try{
                Component slot;
                if(template){
                    slot=UnityEngine.Object.Instantiate(template,basis.transform.parent,false);
                    go=slot.gameObject;
                }else{
                    // A full rope pocket has no empty template. Build a bare, inactive slot
                    // rather than instantiating a GameObject with an item below it.
                    if(!IsRope(kind)||!CarryRules.RopeOnly(basis))return null;
                    go=new GameObject("GHA_Wood_Rope_"+n);
                    go.SetActive(false);
                    go.layer=basis.gameObject.layer;
                    go.transform.SetParent(basis.transform.parent,false);
                    go.transform.localScale=basis.transform.localScale;
                    slot=go.AddComponent(Game.T("ItemSlot"));
                }
                slot.name="GHA_Wood_"+kind+"_"+n;
                slot.transform.localPosition=basis.transform.localPosition+Vector3.up*(.003f*(1+n/groupSize));
                slot.transform.localRotation=basis.transform.localRotation;
                if(!Game.Write(slot,"m_BackpackSlot",true))return null;
                Game.Write(slot,"m_Blocked",false);
                foreach(var key in new[]{"m_Camera","m_Crafting","m_AdjustRotation"}){
                    var field=Game.Read(basis,key);
                    if(field!=null)Game.Write(slot,key,field);
                }
                if(!CopyFilters(basis,slot))return null;
                if(!template)go.SetActive(true);
                // Awake can rebuild serialized restrictions, so validate after activation.
                if(!CarryRules.SameMaterialFilter(basis,slot)||CarryRules.Occupied(slot)||Game.Bool(slot,"m_Blocked"))return null;
                go=null;return slot;
            }finally{if(go)Destroy(go);}
        }
        void ObserveBeforeSave(){
            if(On(Feature.Haul)&&multiplier.Value>1){
                var held=RightLoad();
                if(held)InspectLoad(held);
            }
            if(On(Feature.Materials)&&materialScale.Value>1){
                var bag=Game.Instance("InventoryBackpack") as Component;
                if(bag)InspectRopes(bag);
            }
        }
        void InspectRopes(Component owner){
            int carried=0;
            bool known=Game.Read(owner,"m_Items") is IList;
            if(Game.Read(owner,"m_Items") is IList current){
                foreach(object item in current){
                    if(!IsRope(Game.ItemName(item)))continue;
                    if(++carried!=1)continue;
                    var slot=Game.Read(item,"m_CurrentSlot")??Game.Read(item,"m_InventorySlot");
                    string pocket=SessionRecord.Token(Game.Str(Game.Read(item,"m_Info"),"m_BackpackPocket"));
                    ropeShape=pocket+" / "+(slot==null?"未识别槽":SessionRecord.Token(slot.GetType().Name)+
                        (CarryRules.RopeOnly(slot)?" 专用":" 限制未匹配")+
                        (Game.Bool(slot,"m_Blocked")?" 已锁定":""));
                }
                ropePeak=Math.Max(ropePeak,carried);
            }
            int slots=0;
            foreach(var ext in extra.Values)
                if(!ext.Shoulder&&ext.Owner&&IsRope(ext.Kind))slots+=ext.Slots.Count;
            foreach(var row in rows)
                if(ReferenceEquals(row.Owner,owner)&&IsRope(row.Kind))slots+=row.Original+row.Added.Count;
            string count=known?carried+" 根":"数量未知";
            ropeStatus=count+" · "+(slots==0?"未识别绳子专用格":"识别格位 "+slots);
        }
    }
}
