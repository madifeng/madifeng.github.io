using System;
using System.Collections;
using UnityEngine;

namespace GreenHellAssistant {
    public sealed partial class Plugin {
        string ropeReceipt="等待放入绳子";
        int ropeRouted;

        // Some inventory paths go directly to InsertItem. Pass a real slot through
        // its original parameter and let the game perform all updates and validation.
        static void BeforeMaterialInsert<T>(object __instance,object __0,ref T __1) where T:class{
            BeforeSearch(__instance,__0);
            if(Active!=null&&__1!=null){
                try{Active.PrepareStack(__instance,__0,__1);}
                catch(Exception){Active.Risk("读档堆叠检查失败");}
            }
            if(__1!=null||!Enabled(Feature.Materials)||Active.materialScale.Value<=1||
               Active.resizing||!(__instance is Component bag)||!bag)return;
            try{
                if(!IsRope(Game.ItemName(__0))||!(Game.Read(bag,"m_Items") is IList items)||items.Contains(__0))return;
                var pocket=Game.Str(Game.Read(__0,"m_Info"),"m_BackpackPocket");
                var list=MaterialSlots(bag,pocket);
                if(list==null)return;
                var candidate=Active.RopeDestination(bag,list,__0,true);
                if(candidate is T slot){
                    __1=slot;Active.ropeRouted++;
                    Active.lastRopeSearch="已提交扩展格";
                }
            }catch(Exception e){Active.lastRopeSearch="提交扩展格失败 · "+e.GetType().Name;}
        }
        static void ObserveInsert(object __instance,object __0){
            if(!Enabled(Feature.Materials)||Active.materialScale.Value<=1||Active.resizing)return;
            Active.Safe("确认绳子入包",()=>{
                if(!IsRope(Game.ItemName(__0))||!(__instance is Component bag)||!bag)return;
                if(Game.Read(bag,"m_Items") is IList items)
                    Active.ropeReceipt=items.Contains(__0)?"已在背包清单中":"未进入背包清单";
                else Active.ropeReceipt="无法读取背包清单";
                Active.InspectRopes(bag);
            });
        }
        static IList MaterialSlots(Component bag,string pocket){
            if(pocket!="Right"&&pocket!="Top")return null;
            return Game.Read(bag,pocket=="Right"?"m_RightSlots":"m_TopSlots") as IList;
        }
        Component RopeDestination(Component bag,IList list,object item,bool requireFull){
            // Never divert items from an available original slot. A lookup postfix
            // runs only after the game's own search has already failed.
            foreach(var row in rows){
                if(!ReferenceEquals(row.Owner,bag)||!ReferenceEquals(row.Slots,list)||!IsRope(row.Kind))continue;
                if(requireFull){
                    int full=0;
                    foreach(var obj in list){
                        if(!(obj is Component original)||!original||row.Added.Contains(original)||
                           !CarryRules.RopeOnly(original))continue;
                        if(!CarryRules.Occupied(original)||Game.Bool(original,"m_Blocked"))return null;
                        full++;
                    }
                    if(full!=row.Original)return null;
                }
                int limit=Math.Min(row.Added.Count,row.Original*(Rules.Scale(materialScale.Value)-1));
                for(int i=0;i<limit;i++){
                    var slot=row.Added[i];
                    if(!slot||!list.Contains(slot)||Game.Bool(slot,"m_Blocked")||
                       !CarryRules.RopeOnly(slot)||CarryRules.Occupied(slot))continue;
                    if(Game.Call(slot,"CanInsertItem",item) is true)return slot;
                }
            }
            // Native stack slots already have a physical position. Reuse it while
            // their attached items are within the configured expansion allowance.
            foreach(var obj in list){
                if(!(obj is Component slot)||!slot||!extra.TryGetValue(slot.GetInstanceID(),out var x)||
                   x.Shoulder||!ReferenceEquals(x.Owner,slot)||!IsRope(x.Kind)||!CarryRules.RopeOnly(slot)||
                   Game.Bool(slot,"m_Blocked")||!(Game.Read(slot,"m_Items") is IList stack))continue;
                int limit=Math.Min(x.Slots.Count,CarryRules.Capacity(x.Original,materialScale.Value,false));
                if(stack.Count>=x.Original&&stack.Count<limit&&Game.Call(slot,"CanInsertItem",item) is true)return slot;
            }
            return null;
        }
    }
}
