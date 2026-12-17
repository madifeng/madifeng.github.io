using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;
namespace GreenHellAssistant {
    // 快捷丢包：按配置键（默认 Q）把背包里的物品沿准星方向放到瞄准点。
    // 复用游戏原生的移出背包与掉落接口，不自行改写背包权重或物理状态。
    public sealed partial class Plugin {
        ConfigEntry<KeyCode> dropKey;
        ConfigEntry<string> dropItem;
        object dropFocused;
        string lastDrop="无";

        internal static MethodInfo Exact(Type type,string name,params Type[] args){
            if(type==null)return null;
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
            for(var t=type;t!=null;t=t.BaseType){
                var m=t.GetMethod(name,flags,null,args,null);
                if(m!=null)return m;
            }
            return null;
        }
        void RegisterExtras(){
            checks.Add("丢包 "+Game.Validate("Inventory3DManager","m_DropDistance"));
        }
        void RememberDropTarget(){
            var inv=Game.Instance("Inventory3DManager") as Component;
            if(inv==null||!(Game.Call(inv,"IsActive") is bool active&&active))return;
            var bag=Game.Instance("InventoryBackpack") as Component;
            if(bag==null||!(Game.Read(bag,"m_Items") is IList items))return;
            object focused=Game.Read(inv,"m_FocusedItem");
            if(focused is Component c&&c!=null&&items.Contains(focused)&&DropEligible(focused,bag))dropFocused=focused;
        }
        bool DropEligible(object item,Component bag){
            if(!(item is Component c)||c==null)return false;
            if(!Game.Bool(item,"m_InInventory")||Game.Bool(item,"m_InPlayersHand")||Game.Bool(item,"m_InStorage"))return false;
            if(!(Game.Read(item,"m_CurrentSlot") is Component slot)||slot==null)return false;
            if(ReferenceEquals(Game.Read(bag,"m_EquippedItem"),item)||ReferenceEquals(Game.Read(bag,"m_EquippedItemSlot"),slot))return false;
            if(Game.Read(bag,"m_LeftSlots") is IList left&&left.Contains(slot))return false;
            return true;
        }
        object PickDropItem(Component bag,Component inv){
            if(!(Game.Read(bag,"m_Items") is IList items))return null;
            bool active=inv!=null&&Game.Call(inv,"IsActive") is bool on&&on;
            object focused=active?Game.Read(inv,"m_FocusedItem"):null;
            // 1. 背包界面里鼠标正指着的物品。
            if(focused!=null&&items.Contains(focused)&&DropEligible(focused,bag)){dropFocused=focused;return focused;}
            // 2. 上次在背包界面指向的物品（关闭背包后继续丢同一种）。
            if(dropFocused is Component d&&d!=null&&items.Contains(dropFocused)&&DropEligible(dropFocused,bag))return dropFocused;
            dropFocused=null;
            // 3. 配置的优先物品 ID，否则背包第一件可丢物品。
            var live=new List<object>();var names=new List<string>();
            foreach(object o in items){
                if(!DropEligible(o,bag))continue;
                live.Add(o);names.Add(Game.ItemName(o));
            }
            int index=DropRules.Pick(DropRules.Split(dropItem.Value),names);
            return index<0?null:live[index];
        }
        void DropFromBackpack(){
            if(player==null||dead)return;
            var inv=Game.Instance("Inventory3DManager") as Component;
            var bag=Game.Instance("InventoryBackpack") as Component;
            var itemType=Game.T("Item");
            if(inv==null||bag==null||itemType==null){Flash("未找到背包接口");return;}
            var drop=Exact(inv.GetType(),"DropItem",itemType);
            if(drop==null){Flash("未匹配丢出接口");return;}
            object carried=Game.Read(inv,"m_CarriedItem");
            if(carried is Component cc&&cc!=null){
                // 正在背包界面拖着的物品：沿用原版松手丢出的调用顺序。
                string held=ItemLabel(carried);
                drop.Invoke(inv,new object[]{carried});
                Game.Call(inv,"PlayDropSound");
                Game.Call(inv,"SetCarriedItem",null,true);
                lastDrop=held;Flash("丢出 "+held);
                return;
            }
            object item=PickDropItem(bag,inv);
            if(item==null){Flash("背包里没有可丢的物品");return;}
            var remove=Exact(bag.GetType(),"RemoveItem",itemType,typeof(bool));
            if(remove==null){Flash("未匹配移出背包接口");return;}
            string name=ItemLabel(item);
            // 与原版拖拽一致：先移出背包并刷新，再交给掉落逻辑计算落点。
            remove.Invoke(bag,new object[]{item,false});
            drop.Invoke(inv,new object[]{item});
            Game.Call(inv,"PlayDropSound");
            if(ReferenceEquals(dropFocused,item))dropFocused=null;
            lastDrop=name;Flash("丢出 "+name);
        }
        static string ItemLabel(object item){
            string raw=Game.ItemName(item);
            if(string.IsNullOrEmpty(raw))return "物品";
            string token=SessionRecord.Token(raw);
            return token=="unknown"?"物品":token;
        }
    }
}