using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GreenHellAssistant {
    public sealed partial class Plugin {
        int recoveredNames,loadAlerts,stackRepairs,handRepairs;
        string reloadStatus="尚未遇到扩展格读档请求";
        static bool NativeLoad()=>Game.Str(Game.T("SaveGame"),"m_State")=="Load";

        void Risk(string reason){
            loadAlerts++;
            reloadStatus=reason;
            Flash("存档风险 · "+reason+"，请勿覆盖原档");
        }
        // A saved name is the game's request for an existing destination. This is
        // independent of the multiplier for NEW pickups. Never invent item records.
        static void BeforeLoad(object __instance,object __0){
            var p=Active;
            if(p==null||!(__0 is string name)||!name.StartsWith("GHA_Wood_",StringComparison.Ordinal))return;
            try{
                if(!(__instance is Component bag)||!bag||p.resizing||
                   !CarryRules.SavedSlot(name,out var kind,out int index)){
                    p.Risk("未识别扩展格");return;
                }
                // Preserve configured capacity when enabled, even before the first Update.
                AfterBackpack(bag);
                if(!p.ResolveSavedSlot(bag,name,kind,index)){
                    p.Risk("未能重建材料格");return;
                }
                p.recoveredNames++;
                p.reloadStatus="已找到读档格位，仍需核对物资";
            }catch(Exception){p.Risk("检查扩展格失败");}
        }
        static void AfterNamedLoad<T>(string __0,ref T __result) where T:class{
            if(Active==null||__0==null||!__0.StartsWith("GHA_Wood_",StringComparison.Ordinal))return;
            try{
                if(!(__result is Component slot)||!slot||slot.name!=__0)
                    Active.Risk("原版查询未返回扩展格");
            }catch(Exception){Active.Risk("无法核对读档目标");}
        }
        bool ResolveSavedSlot(Component bag,string name,string kind,int index){
            IList target=null;
            List<Component> originals=null;
            // Older hook signatures don't always specify the pocket. If two match,
            // decline to guess, and never touch the weapon pocket.
            foreach(var key in new[]{"m_RightSlots","m_TopSlots"}){
                if(!(Game.Read(bag,key) is IList slots))continue;
                var group=new List<Component>();
                foreach(var o in slots){
                    if(!(o is Component slot)||!slot)continue;
                    if(slot.name==name){
                        if(CarryRules.MaterialKind(slot)!=kind||Game.Bool(slot,"m_Blocked"))return false;
                        return rows.Any(r=>ReferenceEquals(r.Owner,bag)&&ReferenceEquals(r.Slots,slots)&&
                            r.Kind==kind&&index<r.Added.Count&&ReferenceEquals(r.Added[index],slot));
                    }
                    if(slot.name.StartsWith("GHA_Wood_",StringComparison.Ordinal)||slot.GetType()!=Game.T("ItemSlot")||
                       ReferenceEquals(slot,Game.Read(bag,"m_EquippedItemSlot"))||
                       !Game.Bool(slot,"m_BackpackSlot")||Game.Read(slot,"m_StackDummies") is IList||
                       CarryRules.MaterialKind(slot)!=kind)continue;
                    group.Add(slot);
                }
                if(group.Count==0)continue;
                if(originals!=null)return false;
                originals=group;target=slots;
            }
            if(originals==null||originals.Count>48||index>=originals.Count*(Rules.MaxBoost-1))return false;
            resizing=true;
            try{
                GrowRow(bag,target,kind,originals,index);
                return rows.Any(r=>ReferenceEquals(r.Owner,bag)&&ReferenceEquals(r.Slots,target)&&r.Kind==kind&&
                    index<r.Added.Count&&r.Added[index]&&r.Added[index].name==name&&target.Contains(r.Added[index]));
            }finally{resizing=false;}
        }
        // The game can also provide a stack object instead of a saved slot name.
        // Prepare only the next position of a verified stack during native Load.
        void PrepareStack(object owner,object item,object destination){
            if(resizing||!(destination is Component slot)||!slot||!(owner is Component bag)||!bag||
               !NativeLoad()||Game.Bool(slot,"m_Blocked")||
               !(Game.Read(slot,"m_StackDummies") is IList anchors)||anchors.Count==0||
               !(Game.Read(slot,"m_Items") is IList stack)||stack.Count!=anchors.Count||stack.Contains(item))return;
            string id=Game.ItemName(item),kind=CarryRules.MaterialKind(slot);
            if(kind==""||!Rules.PackMaterial(id)||!CarryRules.Accepts(slot,id))return;
            var root=Game.Read(slot,"m_ItemParent") as Component;
            if(root){
                if(!Game.Bool(root,"m_InInventory")||Game.Bool(root,"m_InStorage")||
                   !(Game.Read(bag,"m_Items") is IList members)||!members.Contains(root)||
                   !ReferenceEquals(Game.Read(root,"m_InventorySlot"),slot))return;
            }else if(!(MaterialSlots(bag,Game.Str(Game.Read(item,"m_Info"),"m_BackpackPocket"))?.Contains(slot)??false))return;
            int count=stack.Count;
            EnsureSlots(slot,false,kind,root,count+1);
            if((Game.Read(slot,"m_StackDummies") as IList)?.Count>count)stackRepairs++;
            else Risk("材料堆叠位置不足");
        }
        bool PrepareHand(Component t){
            if(!NativeLoad()||!ReferenceEquals(t,RightLoad())||
               !(Game.Read(t,"m_Attached") is IDictionary used)||
               !(Game.Read(t,"m_DummiesToAttach") is IList anchors)||used.Count<anchors.Count)return false;
            int count=anchors.Count;
            EnsureSlots(t,true,SessionRecord.Token(Game.ItemName(t)),null,count+1);
            if((Game.Read(t,"m_DummiesToAttach") as IList)?.Count>count)handRepairs++;
            else Risk("肩扛位置不足");
            return true;
        }
        // Presence of an extra reference matters even if the displayed count
        // has gone back below the native limit.
        bool ExtendedInUse(){
            foreach(var row in rows)if(row.Owner)
                foreach(var slot in row.Added)if(slot&&BusySlot(slot))return true;
            foreach(var x in extra.Values){
                if(!x.Owner||x.Added.Count==0)continue;
                if(!x.Shoulder){
                    if(!(Game.Read(x.Owner,"m_Items") is IList items)||items.Count>x.Original)return true;
                }else{
                    if(!(Game.Read(x.Owner,"m_Attached") is IDictionary used))return true;
                    foreach(var t in x.Added)if(t&&(used.Contains(t)||t.childCount>0))return true;
                }
            }
            return false;
        }
        static bool BusySlot(Component slot)=>CarryRules.Occupied(slot)||
            slot.transform.childCount>0&&slot.GetComponentsInChildren(Game.T("Item"),true).Length>0;
        string LoadReport(){
            return "存读档检查 · "+reloadStatus+" · 风险 "+loadAlerts+
              "\n按名找到 "+recoveredNames+" 次 · 堆叠补位 "+stackRepairs+" 次 · 肩扛补位 "+handRepairs+" 次"+
              (ExtendedInUse()?"\n仍占用扩展位置，请先卸下重物并移出整类材料。":"\n格位检查不代表物资已完整保存。");
        }
    }
}
