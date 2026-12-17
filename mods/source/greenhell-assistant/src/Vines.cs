using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
namespace GreenHellAssistant {
    // 采绳增强：挂钩原生 ItemHold.Take，采集藤蔓后补发额外绳子，并可按半径收起附近藤蔓。
    // 额外物品沿用原生创建/入包接口；背包放不下时销毁多余物品并停止补发。
    public sealed partial class Plugin {
        ConfigEntry<int> vineYield,vineRadius;
        bool vinesBusy;
        int vineExtraTotal,vineRangeTotal;

        void RegisterVines(){
            try{
                var take=Exact(Game.T("ItemHold"),"Take",typeof(bool));
                if(take==null){checks.Add("ItemHold.Take 未匹配");return;}
                var post=new HarmonyMethod(typeof(Plugin).GetMethod(nameof(VineTaken),BindingFlags.NonPublic|BindingFlags.Static));
                harmony.Patch(take,postfix:post);
                checks.Add("ItemHold.Take(Boolean) 已挂接");
            }catch(Exception e){checks.Add("ItemHold.Take "+e.GetType().Name);}
        }
        static bool IsLiane(object hold){
            var info=Game.Read(hold,"m_Info");
            return VineRules.IsLiane(Game.Str(hold,"m_InfoName"),info!=null?Game.Str(info,"m_ID"):"");
        }
        static void VineTaken(object __instance,bool __result){
            var p=Active;
            if(!__result||p==null||!Enabled(Feature.Vines)||p.vinesBusy)return;
            if(!(__instance is Component hold)||hold==null||!IsLiane(hold))return;
            p.vinesBusy=true;
            try{p.Safe("采绳增强",()=>p.HarvestExtras(hold));}
            finally{p.vinesBusy=false;}
        }
        int GiveExtra(string replace,int extra){
            if(extra<=0||string.IsNullOrEmpty(replace))return 0;
            var manager=Game.Instance("ItemsManager");
            var bag=Game.Instance("InventoryBackpack");
            var itemType=Game.T("Item");var slotType=Game.T("ItemSlot");var groupType=Game.T("InventoryCellsGroup");
            if(manager==null||bag==null||itemType==null||slotType==null||groupType==null)return 0;
            var create=Exact(manager.GetType(),"CreateItem",typeof(string),typeof(bool));
            var insert=Exact(bag.GetType(),"InsertItem",itemType,slotType,groupType,typeof(bool),typeof(bool),typeof(bool),typeof(bool),typeof(bool));
            if(create==null||insert==null)return 0;
            int made=0;
            for(int i=0;i<extra;i++){
                object item;
                try{item=create.Invoke(manager,new object[]{replace,false});}catch(Exception){break;}
                if(!(item is Component piece)||piece==null)break;
                bool ok=false;
                try{ok=Convert.ToInt32(insert.Invoke(bag,new object[]{item,null,null,true,true,true,true,true}))==1;}catch(Exception){ok=false;}
                if(!ok){Destroy(piece.gameObject);break;}
                made++;
            }
            return made;
        }
        List<Component> NearbyVines(Component taken,int meters){
            var result=new List<Component>();
            if(player==null)return result;
            var holds=Game.Read(Game.T("ItemHold"),"s_AllItemHolds") as IEnumerable;
            if(holds==null)return result;
            Vector3 origin=player.transform.position;
            try{
                foreach(object o in holds){
                    if(!(o is Component c)||c==null||ReferenceEquals(c,taken))continue;
                    if(!c.gameObject.activeInHierarchy||!IsLiane(c))continue;
                    Vector3 d=c.transform.position-origin;
                    if(VineRules.InRadius(d.x,d.y,d.z,meters))result.Add(c);
                }
            }catch(Exception){}
            return result;
        }
        void HarvestExtras(Component hold){
            int extra=VineRules.Extra(vineYield.Value);
            int bonus=0,nearby=0;
            if(extra>0)bonus+=GiveExtra(Game.Str(hold,"m_ReplaceInfoName"),extra);
            int meters=vineRadius.Value;
            if(meters>0&&player){
                var list=NearbyVines(hold,meters);
                var take=Exact(Game.T("ItemHold"),"Take",typeof(bool));
                if(take!=null)foreach(var c in list){
                    if(c==null)continue;
                    string replace=Game.Str(c,"m_ReplaceInfoName");
                    bool ok=false;
                    try{ok=take.Invoke(c,new object[]{false}) is bool b&&b;}catch(Exception){ok=false;}
                    if(!ok)continue;
                    nearby++;
                    if(extra>0)bonus+=GiveExtra(replace,extra);
                }
            }
            if(bonus>0||nearby>0){
                vineExtraTotal+=bonus;vineRangeTotal+=nearby;
                if(nearby>0)Flash("范围采绳 "+nearby+" 根"+(bonus>0?" · 额外绳子 +"+bonus:""));
                else if(bonus>0)Flash("采绳 · 额外绳子 +"+bonus);
            }
        }
        string ExtrasSummary(){
            return "快捷丢包 "+(On(Feature.Drop)?dropKey.Value.ToString()+" 键":"关")+" · 最近 "+lastDrop+
                "\n采绳 "+(On(Feature.Vines)?vineYield.Value+" 倍 · 范围 "+vineRadius.Value+" m":"关")+
                " · 额外绳子 "+vineExtraTotal+" · 范围采集 "+vineRangeTotal+" 根";
        }
    }
}