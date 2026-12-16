using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace GreenHellAssistant {
    public sealed partial class Plugin {
        bool bagOpen,sortPending,sorting,moving;
        float campRefresh,sortAfter;
        string campMessage="";
        const float campRange=15f;
        MethodInfo sorter,rackTake;
        sealed class Site {
            internal Pocket pack;
            internal List<Pocket> chests=new List<Pocket>();
            internal List<Component> stands=new List<Component>();
            internal Stock have=new Stock(),boxes=new Stock(),racks=new Stock(),required=new Stock();
            internal int builds;
        }
        Site camp;
        void RegisterCamp(){
            sorter=Game.Method("InventoryBackpack","SortItemsBySize",0);
            rackTake=Game.Method("Stand","AddItemToBackpack",0);
            if(rackTake!=null&&rackTake.IsStatic)rackTake=null;
            Hook("HUDBackpack","OnShow",0,typeof(void),null,nameof(BagShown));
            Hook("HUDBackpack","OnHide",0,typeof(void),null,nameof(BagHidden));
            checks.Add("背包整理 "+(sorter!=null?"已匹配":"未匹配"));
            checks.Add("箱子 "+(Game.Method("Storage","InsertItem",6)!=null&&Game.Method("Storage","RemoveItem",2)!=null?"已找到存取入口":"未匹配"));
            checks.Add("货架 "+(rackTake==null?"仅清点和定位":"已找到取材入口"));
            checks.Add("蓝图 "+Game.Validate("ConstructionGhost","m_Steps"));
        }
        static void BagShown(){
            if(Active==null)return;
            Active.bagOpen=true;
            if(!Active.sorting&&!Active.moving&&Enabled(Feature.Sort)){Active.sortPending=true;Active.sortAfter=Time.unscaledTime+.16f;}
        }
        static void BagHidden(){if(Active!=null){Active.bagOpen=false;Active.sortPending=false;}}
        void ClearCamp(){
            camp=null;campMessage="";campRefresh=0;sortPending=bagOpen=false;
        }
        bool BusyHands(){
            return !player||dead||Game.Call(player,"IsDead") is true||
                Game.Read(Game.Instance("Inventory3DManager"),"m_CarriedItem") is UnityEngine.Object obj&&obj;
        }
        void SortPack(){
            if(!On(Feature.Sort)||sorting||moving||BusyHands())return;
            var bp=Game.Instance("InventoryBackpack");
            if(sorter==null||bp==null){Notice("找不到原版整理接口");return;}
            try{
                sorting=true;sorter.Invoke(bp,null);
                if(page==7)Notice("已调用原版按大小整理");
            }catch{Notice("整理未成功，建议在背包打开时再试");}
            finally{sorting=false;}
        }
        void UpdateCamp(){
            if(sortPending&&Time.unscaledTime>=sortAfter){
                sortPending=false;
                if(bagOpen&&page==0)SortPack();
            }
            if(page==7&&Time.unscaledTime>=campRefresh){
                campRefresh=Time.unscaledTime+2f;
                camp=ScanSite();
            }
        }
        void Notice(string msg){
            campMessage=msg;campRefresh=0;
            if(page==0)Flash(msg);
        }
        static object[] Contents(Pocket p)=>p?.List==null?Array.Empty<object>():p.List.Cast<object>()
              .Where(i=>i is Component c&&c).ToArray();
        static bool Eligible(object item,bool intoBox){
            var info=Game.Read(item,"m_Info");
            if(info==null||Game.Bool(item,"m_OnCraftingTable")||Game.Bool(item,"m_InPlayersHand")||
               Game.Bool(item,"m_Equipped")||Game.Bool(info,"m_QuestItem")||Game.Bool(info,"m_DestroyOnDrop"))return false;
            if(intoBox&&(!Game.Bool(info,"m_CanBePlacedInStorage")||Game.Read(info,"m_CanBeRemovedFromInventory") is false))return false;
            if(!intoBox&&Game.Read(info,"m_CanBeAddedToInventory") is false)return false;
            return true;
        }
        IEnumerable<Component> Nearby(string name,object source){
            var t=Game.T(name);
            if(t==null||!player)return Enumerable.Empty<Component>();
            var data=source as IEnumerable??UnityEngine.Object.FindObjectsOfType(t);
            var pos=player.transform.position;
            return data.Cast<object>().OfType<Component>().Where(c=>c&&c.gameObject.activeInHierarchy&&t.IsInstanceOfType(c)
                &&(c.transform.position-pos).sqrMagnitude<=campRange*campRange).Distinct().OrderBy(c=>(c.transform.position-pos).sqrMagnitude);
        }
        string RackId(Component st)=>Game.Call(st,"GetStoredItemId")?.ToString()??"";
        int RackCount(Component st)=>Game.Call(st,"GetNumitems") is int n?Math.Max(0,n):0;
        Site ScanSite(bool build=true){
            var item=Game.T("Item");
            var site=new Site{pack=new Pocket(Game.Instance("InventoryBackpack"),true,item)};
            foreach(var i in Contents(site.pack))site.have.Add(Game.ItemName(i));
            foreach(var box in Nearby("Storage",Game.Read(Game.T("Storage"),"s_AllStorages"))){
                if(Game.Bool(box,"m_Destroying")||Game.Bool(box,"m_Locked")||Game.Bool(box,"m_InUse"))continue;
                var p=new Pocket(box,false,item);
                if(p.List==null)continue;
                site.chests.Add(p);
                foreach(var i in Contents(p))site.boxes.Add(Game.ItemName(i));
            }
            if(!build||(!On(Feature.Bill)&&!On(Feature.Supply)))return site;
            foreach(var rack in Nearby("Stand",null)){
                if(!Game.Bool(rack,"m_CanRemove"))continue;
                int n=RackCount(rack);
                if(n==0)continue;
                site.stands.Add(rack);site.racks.Add(RackId(rack),n);
            }
            foreach(var ghost in Nearby("ConstructionGhost",Game.Call(Game.Instance("ConstructionGhostManager"),"GetAll"))){
                if(Game.Str(ghost,"m_State")!="Building"||Game.Bool(ghost,"m_Challenge")||Game.Call(ghost,"IsReady") is true)continue;
                site.builds++;site.required.AddGhost(ghost);
            }
            return site;
        }
        static string Material(string id){
            if(Rules.ById.TryGetValue(id,out var e))return e.Name;
            return id=="mud_to_build"?"泥砖":id;
        }
        bool StartMove(Feature f) {
            if(!On(f)||moving||sorting)return false;
            if(BusyHands()||Game.Call(player,"IsLookingAtMap") is true){Notice("请放下正在拖动的物品或关闭原版地图");return false;}
            moving=true;return true;
        }
        void Rescue(object i){
            if(i is Component c&&c&&!Game.Stored(i))Game.Call(player,"DropItem",i);
        }
        void StashItems(){
            if(!StartMove(Feature.Stash))return;
            try{
                var s=ScanSite(false);
                if(s.chests.Count==0){Notice("15 米内未找到可用储物箱");return;}
                if(!s.pack.Ready||!s.chests.Any(c=>c.Ready)){Notice("存取接口未匹配，背包未改动");return;}
                int total=0,blocked=0;
                foreach(var i in Contents(s.pack)){
                    string id=Game.ItemName(i);
                    if(!s.have.CanDeposit(id,s.boxes,keepStock.Value)||!Eligible(i,true))continue;
                    foreach(var dest in s.chests.Where(p=>p.Ready&&Contents(p).Any(o=>Game.ItemName(o)==id))){
                        var result=s.pack.Move(i,dest,Rescue);
                        if(result==MoveResult.Uncertain){Notice("入箱中止，请检查背包、箱子及脚下物品");return;}
                        if(result==MoveResult.Moved){total++;s.have.Counts[id]--;break;}
                        if(result==MoveResult.Returned)blocked++;
                    }
                }
                Notice("已入箱 "+total+" 件，背包每种至少留 "+keepStock.Value+" 件"+(blocked>0?" · 有箱子未接收":""));
            }finally{moving=false;}
        }
        // Refresh after the player clicks. Never use stale quantities from the preview.
        void Fetch(string id){
            if(!StartMove(Feature.Supply))return;
            try{
                var s=ScanSite();
                if(!s.pack.Ready){Notice("背包接口未匹配，未取材");return;}
                int toTake=Math.Max(0,s.required[id]-s.have[id]),taken=0;
                if(toTake==0){Notice("当前已不缺 "+Material(id));return;}
                foreach(var box in s.chests){
                    if(!box.Ready||taken>=toTake)continue;
                    foreach(var it in Contents(box)){
                        if(taken>=toTake)break;
                        if(Game.ItemName(it)!=id||!Eligible(it,false))continue;
                        var outcome=box.Move(it,s.pack,Rescue);
                        if(outcome==MoveResult.Moved)taken++;
                        if(outcome==MoveResult.Returned){Notice("已取 "+taken+" 件，背包未接收的物品已放回");return;}
                        if(outcome==MoveResult.Uncertain){Notice("取材中止，请检查背包、原箱及脚下物品");return;}
                    }
                }
                if(rackTake!=null&&!Rules.Cargo(id)){
                    foreach(var rack in s.stands){
                        if(!rack||RackId(rack)!=id||taken>=toTake)continue;
                        int left=RackCount(rack);
                        while(left>0&&taken<toTake){
                            if(!rack||!Game.Bool(rack,"m_CanRemove")||RackId(rack)!=id)break;
                            int before=Contents(s.pack).Count(i=>Game.ItemName(i)==id);
                            try{rackTake.Invoke(rack,null);}catch{Notice("货架取材中止，请检查背包和货架");return;}
                            int stored=RackCount(rack);
                            if(stored!=left-1||Contents(s.pack).Count(i=>Game.ItemName(i)==id)!=before+1){
                                Notice("货架数量未确认，停止取材。请检查背包和脚下");return;
                            }
                            left=stored;taken++;
                        }
                    }
                }
                Notice(Material(id)+" 已取 "+taken+" / "+toTake+"，请在蓝图处提交"+(taken<toTake?" · 其余请查看货架或背包空间":""));
            }finally{moving=false;}
        }
    }
}
