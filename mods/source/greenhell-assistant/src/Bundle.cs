using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace GreenHellAssistant {
    public sealed partial class Plugin {
        int woodPeak, restoredBamboo, bambooOffers;
        string lastBamboo="未观察到竹材";
        string lastWood="未观察到木材";

        void HookWantedItem(Type playerType,Type hand){
            var itemType=Game.T("Item");
            if(itemType==null)return;
            var method=playerType.GetMethod("SetWantedItem",
                BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public,null,
                new[]{hand,itemType,typeof(bool)},null);
            if(method==null){checks.Add("Player.SetWantedItem(Hand,Item,Boolean) 未匹配");return;}
            var hook=typeof(Plugin).GetMethod(nameof(PrepareBamboo),BindingFlags.Static|BindingFlags.NonPublic);
            harmony.Patch(method,prefix:new HarmonyMethod(hook.MakeGenericMethod(hand)));
            checks.Add("Player.SetWantedItem(Hand,Item,Boolean) 已挂接");
        }
        static void PrepareBamboo<T>(object __instance,T __0,object __1) where T:struct{
            if(!Enabled(Feature.Haul)||Active.multiplier.Value<=1||Active.resizing)return;
            Active.Safe("接取竹材",()=>{
                var p=Active;
                if(p.rightArgs==null||!Equals(__0,p.rightArgs[0])||
                   !ReferenceEquals(__instance,Game.Instance("Player")))return;
                string wanted=Game.ItemName(__1);
                if(!CarryRules.Bamboo(wanted))return;
                var held=p.RightLoad();
                if(held&&CarryRules.SameBamboo(Game.ItemName(held),wanted))Expand(held);
            });
        }
        // Keep normal action eligibility and the native AttachHeavyObject transaction.
        // Only the held bamboo bundle may use an extra slot after the original ones fill.
        static void AfterCanAttach(object __instance,ref bool __result){
            if(__result||!Enabled(Feature.Haul)||Active.multiplier.Value<=1||
               !(__instance is Component owner)||!owner)return;
            try{
                if(!CarryRules.Bamboo(Game.ItemName(owner))||!ReferenceEquals(owner,Active.RightLoad()))return;
                if(!Active.extra.TryGetValue(owner.GetInstanceID(),out var extension)||extension.Original<=0||
                   !(Game.Read(owner,"m_Attached") is IDictionary attached))return;
                for(int i=0;i<extension.Original;i++){
                    var anchor=Anchor(extension.Slots[i]);
                    if(!anchor||!attached.Contains(anchor))return;
                }
                Transform free=null;
                AfterFreeSlot(owner,ref free);
                if(!free)return;
                __result=true;Active.bambooOffers++;
            }catch(Exception e){Active.lastBamboo="检查挂点失败 · "+e.GetType().Name;}
        }
        // A game object can rebuild its native attachment collection while changing hands.
        // Reuse only our original extensions, never infer a larger baseline from an expanded list.
        bool RefreshBamboo(Extension x,int scale){
            var current=Game.Read(x.Owner,x.Field) as IList;
            if(current==null||current.IsReadOnly||current.Count<x.Original)return false;
            int added=x.Added.Count;
            if(current.Count==x.Original+added){
                for(int i=0;i<added;i++)
                    if(!x.Added[i]||!ReferenceEquals(current[x.Original+i],x.Value(x.Added[i])))return false;
                x.Slots=current;
            }else{
                if(current.Count!=x.Original||x.Original==0||!(Game.Read(x.Owner,"m_Attached") is IDictionary used))return false;
                // An object with live attachments must never have its occupied transforms destroyed.
                for(int i=0;i<added;i++){
                    var a=x.Added[i];
                    if(a&&(a.childCount!=0||used.Contains(a)||current.Contains(x.Value(a))))return false;
                }
                for(int i=0;i<current.Count;i++)if(!Anchor(current[i]))return false;
                foreach(var a in x.Added)if(a)Destroy(a.gameObject);
                if(x.Counter>=0&&Game.Read(x.Owner,"m_NumObjectsToAttach") is int prior&&prior==x.Counter+added)
                    Game.Write(x.Owner,"m_NumObjectsToAttach",x.Counter);
                x.Added.Clear();x.Slots=current;restoredBamboo++;
            }
            // Repair only the exact native value when it reverted independently of the list.
            if(scale>1&&x.Counter>=0&&x.Added.Count>0&&
               Game.Read(x.Owner,"m_NumObjectsToAttach") is int counter&&counter==x.Counter)
                Game.Write(x.Owner,"m_NumObjectsToAttach",x.Counter+x.Added.Count);
            return true;
        }
    }
}
