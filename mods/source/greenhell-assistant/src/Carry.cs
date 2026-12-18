using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace GreenHellAssistant {
    public sealed partial class Plugin {
        int fellHits;
        string lastFell="尚未命中可伐树木",lastLoad="尚未拿起适用重物";
        bool resizing;
        readonly Dictionary<int,Extension> extra=new Dictionary<int,Extension>();
        readonly List<Row> rows=new List<Row>();
        class Extension {
            internal Component Owner,Root;
            internal IList Slots;
            internal string Field,Kind;
            internal int Original,Counter;
            internal bool Shoulder,AsObject;
            internal readonly List<Transform> Added=new List<Transform>();
            internal object Value(Transform t)=>AsObject?(object)t.gameObject:t;
        }
        class Row {
            internal Component Owner;internal IList Slots;internal string Kind;internal int Original;
            // A high index requested by an old save may leave holes below it.
            internal readonly List<Component> Added=new List<Component>();
            internal int AddedCount=>Added.Count(slot=>slot);
        }
        void RegisterHarvest(){
            // Select by the first declared argument, never by parameter count alone.
            void Patch(string type,string method,string argument,string prefix,string after=null,bool final=false){
                var owner=Game.T(type);var arg=argument==null?null:argument=="System.String"?typeof(string):Game.T(argument);
                var candidates=owner?.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.DeclaredOnly)
                    .Where(m=>m.Name==method&&!m.IsAbstract&&!m.ContainsGenericParameters&&
                      (argument==null?m.GetParameters().Length==0:arg!=null&&m.GetParameters().Length>=1&&m.GetParameters()[0].ParameterType==arg)).ToArray();
                if(candidates==null||candidates.Length==0){checks.Add(type+"."+method+" 未匹配");return;}
                HarmonyMethod H(string n)=>n==null?null:new HarmonyMethod(typeof(Plugin).GetMethod(n,BindingFlags.NonPublic|BindingFlags.Static));
                foreach(var m in candidates){
                    try{
                        string post=after;
                        if(post==nameof(AfterFreeSlot)&&m.ReturnType!=typeof(Transform))post=null;
                        if(post==nameof(AfterCanAttach)&&m.ReturnType!=typeof(bool))post=null;
                        HarmonyMethod postfix=null;
                        if(post==nameof(AfterSearch)||post==nameof(AfterNamedLoad)){
                            if(m.ReturnType==Game.T("ItemSlot")){
                                var hook=typeof(Plugin).GetMethod(post,BindingFlags.NonPublic|BindingFlags.Static);
                                postfix=new HarmonyMethod(hook.MakeGenericMethod(m.ReturnType));
                            }
                        }else if(!final)postfix=H(post);
                        var prefixHook=H(prefix);
                        var args=m.GetParameters();
                        bool route=post==nameof(ObserveInsert)&&args.Length>=2&&args[1].ParameterType==Game.T("ItemSlot");
                        if(route){
                            var insert=typeof(Plugin).GetMethod(nameof(BeforeMaterialInsert),BindingFlags.NonPublic|BindingFlags.Static);
                            prefixHook=new HarmonyMethod(insert.MakeGenericMethod(args[1].ParameterType));
                        }
                        try{harmony.Patch(m,prefix:prefixHook,postfix:postfix,finalizer:final?H(after):null);}
                        catch(Exception) when(route||post==nameof(AfterCanAttach)||post==nameof(AfterNamedLoad)){
                            harmony.Patch(m,prefix:H(prefix));
                            checks.Add(type+"."+method+" 仅保留扩容前置检查");
                        }
                        checks.Add(type+"."+method+"("+string.Join(",",m.GetParameters().Select(p=>p.ParameterType.Name))+") 已挂接");
                    }catch(Exception e){checks.Add(type+"."+method+" "+e.GetType().Name);}
                }
            }
            Patch("InventoryBackpack","GetSlotByName","System.String",nameof(BeforeLoad),nameof(AfterNamedLoad));
            Patch("Item","TakeDamage","DamageInfo",nameof(Tree),nameof(TreeDone),true);
            Patch("DestroyableObject","TakeDamage","DamageInfo",nameof(Tree),nameof(TreeDone),true);
            if(Game.T("DestroyableFallingObject")?.GetMethods().Any(m=>m.Name=="TakeDamage"&&m.DeclaringType==Game.T("DestroyableFallingObject"))==true)
                Patch("DestroyableFallingObject","TakeDamage","DamageInfo",nameof(Tree),nameof(TreeDone),true);
            Safe("右手接口",BindHand);
            Patch("HeavyObject","OnItemAttachedToHand",null,null,nameof(Expand));
            Patch("HeavyObject","CanExecuteActions",null,nameof(BeforeHeavyAction));
            Patch("HeavyObject","CanAttach",null,nameof(Expand),nameof(AfterCanAttach));
            Patch("HeavyObject","FindFreeSlot",null,nameof(Expand),nameof(AfterFreeSlot));
            Patch("HeavyObject","AttachHeavyObject","HeavyObject",nameof(Expand),nameof(AfterAttach));
            Patch("InventoryBackpack","InsertItem","Item",nameof(BeforeSearch),nameof(ObserveInsert));
            Patch("InventoryBackpack","FindFreeSlot","Item",nameof(BeforeSearch),nameof(AfterSearch));
            Patch("InventoryBackpack","Start",null,null,nameof(AfterBackpack));
        }
        static void Tree(object __instance,object __0,out TreeHit __state){
            __state=null;
            if(!Enabled(Feature.Fell)||__0==null)return;
            try{
                __state=TreeHit.Begin(__instance,__0);
                if(__state!=null){
                    Active.fellHits++;
                    Active.lastFell=SessionRecord.Token(Game.ItemName(Game.Read(__instance,"m_Item")??__instance))+" · "+SessionRecord.Token(__instance.GetType().Name);
                }
            }catch(Exception e){Active.lastFell="未应用 · "+e.GetType().Name;}
        }
        static void TreeDone(TreeHit __state){
            try{__state?.Restore();}catch(Exception e){if(Active!=null)Active.Logger.LogWarning("恢复砍伐伤害 "+e.GetType().Name);}
        }
        static void Expand(object __instance){
            if(Active==null||!(__instance is Component t)||!t||Active.resizing)return;
            if(!Enabled(Feature.Haul)||Active.multiplier.Value<=1){
                Active.Safe("读档肩扛",()=>Active.PrepareHand(t));
                return;
            }
            // Only HeavyObject methods call this handler. Keep the native same-item and pickup checks.
            Active.Safe("扩展搬运",()=>{
                var id=Game.ItemName(t);
                Active.EnsureSlots(t,true,SessionRecord.Token(id));
                Active.PrepareHand(t);
            });
        }
        static void BeforeSearch(object __instance,object __0){
            if(!Enabled(Feature.Materials)||Active.materialScale.Value<=1)return;
            Active.Safe("材料入包",()=>{
                if(Rules.PackMaterial(Game.ItemName(__0)))AfterBackpack(__instance);
            });
        }
        static void AfterBackpack(object __instance){
            if(Enabled(Feature.Materials)&&__instance is Component owner&&owner)
                Active.Safe("背包材料",()=>Active.ScanMaterials(owner));
        }
        static Transform Anchor(object o)=>o is GameObject go&&go?go.transform:o as Transform;
        // A shoulder bundle counts the item already held. A backpack stack counts only its slots.
        void EnsureSlots(Component t,bool shoulder,string kind,Component root=null,int loadCount=0){
            int scale=loadCount>0?Rules.MaxBoost:shoulder?multiplier.Value:materialScale.Value;
            if(!t||scale<=1)return;
            int id=t.GetInstanceID();
            if(!extra.TryGetValue(id,out var x)){
                string field=shoulder?"m_DummiesToAttach":"m_StackDummies";
                var list=Game.Read(t,field) as IList;
                if(list==null||list.Count>64||list.IsReadOnly||list.IsFixedSize&&!(list is Array))return;
                if(list.Count==0){
                    // Single-load HeavyObjects have no example anchor. Require the game's native attachment
                    // map and tag before creating a local child. Never infer these from arbitrary items.
                    if(!shoulder||!(list is IList<Transform>)||!(Game.Read(t,"m_Attached") is IDictionary attached)
                       ||attached.Count!=0||!(Game.Read(t,"m_NumObjectsToAttach") is int count)||count!=0||
                       string.IsNullOrEmpty(Game.Str(t,"m_AttachTag"))||!Game.Bool(t,"m_InPlayersHand"))return;
                }else if(!Anchor(list[0]))return;
                x=new Extension{Owner=t,Root=root,Slots=list,Field=field,Kind=kind,Original=list.Count,
                    Counter=Game.Read(t,"m_NumObjectsToAttach") is int n?n:-1,Shoulder=shoulder,AsObject=list.Count>0&&list[0] is GameObject};
                extra.Add(id,x);
            }
            if(!ReferenceEquals(x.Owner,t))return;
            Resize(x,scale,loadCount);
        }
        void Resize(Extension x,int scale,int loadCount=0){
            int goal=CarryRules.Capacity(x.Original,scale,x.Shoulder);
            if(loadCount>0)goal=Math.Min(goal,loadCount);
            if(goal<x.Slots.Count&&NativeLoad())return;
            if(x.Shoulder&&CarryRules.Bamboo(x.Kind)&&!RefreshBamboo(x,scale))return;
            if(!ReferenceEquals(Game.Read(x.Owner,x.Field),x.Slots)||x.Slots.Count!=x.Original+x.Added.Count)return;
            if(x.Slots.Count==goal)return;
            if(!x.Shoulder){
                if(!(Game.Read(x.Owner,"m_Items") is IList items))return;
                goal=Math.Max(goal,Math.Min(x.Slots.Count,items.Count));
            }
            // If the game uses an array, replace it only after all new anchors are ready.
            bool array=x.Slots is Array;
            IList target=array?new ArrayList(x.Slots):x.Slots;
            int start=x.Added.Count;
            try{
                for(int i=target.Count;i<goal;i++){
                    Transform basis=x.Original==0?x.Owner.transform:Anchor(target[i%x.Original]);
                    if(!basis)throw new InvalidOperationException("no base anchor");
                    Transform holder=new GameObject("GHA_Slot_"+i).transform;
                    x.Added.Add(holder);
                    if(x.Original==0){
                        holder.SetParent(basis,false);
                        holder.localPosition=Vector3.up*(.08f*(i+1));
                        holder.gameObject.tag=Game.Str(x.Owner,"m_AttachTag");
                    }else{
                        holder.SetParent(basis.parent,false);
                        holder.localPosition=!x.Shoulder&&IsRope(x.Kind)?basis.localPosition:
                            basis.localPosition+Vector3.up*((x.Shoulder ? .036f : .003f)*(i/x.Original));
                        holder.localRotation=basis.localRotation;
                        holder.localScale=basis.localScale;
                        if(x.Shoulder)holder.gameObject.tag=basis.gameObject.tag;
                    }
                    target.Add(x.Value(holder));
                }
                int remove=0;
                var attached=Game.Read(x.Owner,"m_Attached") as IDictionary;
                while(target.Count>goal&&remove<x.Added.Count){
                    var slot=x.Added[x.Added.Count-1-remove];
                    if(!slot||slot.childCount>0||!ReferenceEquals(target[target.Count-1],x.Value(slot)))break;
                    if(x.Shoulder&&(attached==null||attached.Contains(slot)))break;
                    target.RemoveAt(target.Count-1);remove++;
                }
                if(array&&target.Count!=x.Slots.Count){
                    var next=Array.CreateInstance(x.Slots.GetType().GetElementType(),target.Count);
                    target.CopyTo(next,0);
                    if(!Game.Write(x.Owner,x.Field,next))throw new InvalidOperationException("fixed anchor array");
                    x.Slots=next;
                }
                while(remove-->0){
                    int last=x.Added.Count-1;
                    Destroy(x.Added[last].gameObject);x.Added.RemoveAt(last);
                }
            }catch{
                while(x.Added.Count>start){
                    int last=x.Added.Count-1;var a=x.Added[last];
                    if(!array)x.Slots.Remove(x.Value(a));
                    Destroy(a.gameObject);x.Added.RemoveAt(last);
                }
                throw;
            }
            int root=x.Shoulder?1:0;
            if(loadCount==0&&x.Slots.Count==goal)session.Capacity(x.Shoulder,x.Kind,x.Original+root,x.Slots.Count+root,scale);
            if(x.Shoulder){
                if(x.Counter>=0)Game.Write(x.Owner,"m_NumObjectsToAttach",x.Counter+x.Added.Count);
                if(x.Added.Count>0)lastLoad=x.Kind+" · "+(x.Original+1)+" → "+(x.Slots.Count+1);
            }
        }
        void ScanMaterials(Component owner){
            if(resizing||!owner||materialScale.Value<=1||!On(Feature.Materials))return;
            resizing=true;
            try{
                // Some material stacks are attached to the first item inside the bag.
                if(Game.Read(owner,"m_Items") is IList contents){
                    foreach(var obj in contents){
                        if(!(obj is Component root)||!root||!Game.Bool(root,"m_InInventory")||Game.Bool(root,"m_InStorage"))continue;
                        if(!(Game.Read(root,"m_InventorySlot") is Component slot)||!slot||!Game.Bool(slot,"m_InventoryStackSlot"))continue;
                        string id=Game.ItemName(root);
                        if(!Rules.PackMaterial(id)||!ReferenceEquals(Game.Read(slot,"m_ItemParent"),root))continue;
                        string kind=CarryRules.MaterialKind(slot);
                        if(kind==""||!(Game.Read(slot,"m_Items") is IList stack))continue;
                        if(!stack.Contains(root)&&(!IsRope(id)||!CarryRules.RopeOnly(slot)))continue;
                        EnsureSlots(slot,false,kind,root);
                    }
                }
                // The left pocket contains the weapon and equipped slots. Never touch it.
                foreach(string key in new[]{"m_RightSlots","m_TopSlots"}){
                    if(!(Game.Read(owner,key) is IList slots))continue;
                    var fixedSlots=new Dictionary<string,List<Component>>(StringComparer.OrdinalIgnoreCase);
                    foreach(var obj in slots){
                        if(!(obj is Component slot)||!slot||slot.name.StartsWith("GHA_Wood_",StringComparison.Ordinal))continue;
                        if(ReferenceEquals(slot,Game.Read(owner,"m_EquippedItemSlot")))continue;
                        string kind=CarryRules.MaterialKind(slot);
                        if(kind.Length==0)continue;
                        if(Game.Read(slot,"m_StackDummies") is IList){EnsureSlots(slot,false,kind);continue;}
                        if(!fixedSlots.TryGetValue(kind,out var group))fixedSlots[kind]=group=new List<Component>();
                        group.Add(slot);
                    }
                    foreach(var pair in fixedSlots)GrowRow(owner,slots,pair.Key,pair.Value);
                }
                InspectRopes(owner);
            }finally{resizing=false;}
        }
        void GrowRow(Component owner,IList slots,string kind,List<Component> originals,int requested=-1){
            if(slots.IsReadOnly||slots.IsFixedSize||originals.Count>48)return;
            if(originals.Any(q=>q.GetType()!=Game.T("ItemSlot")||!Game.Bool(q,"m_BackpackSlot")))return;
            var row=rows.FirstOrDefault(r=>ReferenceEquals(r.Slots,slots)&&r.Kind==kind);
            if(row==null){
                row=new Row{Owner=owner,Slots=slots,Kind=kind,Original=originals.Count};
                rows.Add(row);
            }
            int desired=row.Original*(Rules.Scale(materialScale.Value)-1);
            if(row.Original!=originals.Count||!ReferenceEquals(row.Owner,owner))return;
            if(requested>=0)desired=requested+1;
            if(requested<0&&row.Added.Count==desired&&row.AddedCount==desired)return;
            var item=Game.T("Item");
            if(item==null)return;
            // Only an empty, dedicated slot is eligible. Never clone an item, equipped hand or bag.
            var template=originals.FirstOrDefault(q=>q.GetType()==Game.T("ItemSlot")&&Game.Bool(q,"m_BackpackSlot")
                &&!CarryRules.Occupied(q)&&!ReferenceEquals(q,Game.Read(owner,"m_EquippedItemSlot"))
                &&q.GetComponentsInChildren(item,true).Length==0);
            if(!template&&!IsRope(kind)&&requested<0)return;
            if(originals.Any(q=>Game.Bool(q,"m_Blocked")))return;
            for(int i=Math.Max(0,requested);i<desired;i++){
                if(i<row.Added.Count&&row.Added[i])continue;
                var basis=originals[i%row.Original];
                var copy=NewMaterialSlot(template,basis,kind,i,row.Original,requested>=0);
                if(!copy){if(IsRope(kind))lastRopeSearch="扩展格校验失败";return;}
                try{
                    while(row.Added.Count<=i)row.Added.Add(null);
                    slots.Add(copy);row.Added[i]=copy;
                }
                catch{Destroy(copy.gameObject);throw;}
            }
            if(requested<0)session.Capacity(false,kind,row.Original,row.Original+row.AddedCount,materialScale.Value);
        }
        void ReduceSlots(bool force=false){
            if(resizing||NativeLoad())return;
            int shoulderScale=!force&&On(Feature.Haul)?Rules.Scale(multiplier.Value):1;
            int scale=!force&&On(Feature.Materials)?Rules.Scale(materialScale.Value):1;
            Component held=null;
            if(shoulderScale>1)Safe("手持挂点",()=>held=CheckHand());
            foreach(var entry in extra.ToArray()){
                var x=entry.Value;
                if(!x.Owner){extra.Remove(entry.Key);continue;}
                int wanted=x.Shoulder?((ReferenceEquals(held,x.Owner)||Game.Bool(x.Owner,"m_InPlayersHand"))?shoulderScale:1):scale;
                if(!ReferenceEquals(x.Root,null)&&(!x.Root||!Game.Bool(x.Root,"m_InInventory")||
                    Game.Bool(x.Root,"m_InStorage")||!ReferenceEquals(Game.Read(x.Root,"m_InventorySlot"),x.Owner)))wanted=1;
                Resize(x,wanted);
                if(x.Added.Count==0)extra.Remove(entry.Key);
            }
            foreach(var row in rows.ToArray()){
                if(!row.Owner){rows.Remove(row);continue;}
                int desired=row.Original*(scale-1);
                for(int i=row.Added.Count-1;i>=desired;i--){
                    var slot=row.Added[i];
                    if(!slot||BusySlot(slot))continue;
                    row.Slots.Remove(slot);row.Added[i]=null;
                    Destroy(slot.gameObject);
                }
                while(row.Added.Count>0&&!row.Added[row.Added.Count-1])row.Added.RemoveAt(row.Added.Count-1);
                if(row.Added.Count==0)rows.Remove(row);
            }
            if(scale>1)ScanMaterials(Game.Instance("InventoryBackpack") as Component);
        }
        string HarvestSummary(){
            var materials=extra.Values.Where(x=>!x.Shoulder&&x.Owner).Select(x=>x.Kind+" "+x.Original+" → "+x.Slots.Count)
                .Concat(rows.Where(r=>r.Owner&&r.Added.Count>0).Select(r=>r.Kind+" "+r.Original+" → "+(r.Original+r.AddedCount))).ToArray();
            return "一刀伐木 "+(On(Feature.Fell)?"开":"关")+" · 伤害调整 "+fellHits+" 次 · "+lastFell+
                "\n搬运 "+(On(Feature.Haul)?multiplier.Value+" 倍":"关")+" · 最近肩扛 "+lastLoad+
                "\n背包材料 "+(On(Feature.Materials)?materialScale.Value+" 倍":"关")+" · "+
                (materials.Length==0?"未检测到扩展":string.Join("，",materials.Distinct().Take(8)))+
                "\n肩扛观测 "+(On(Feature.Haul)&&multiplier.Value>1?handStatus:"请打开搬运增强并选 2 倍以上")+" · 竹材峰值 "+bambooPeak+
                "\n木材 "+lastWood+" · 峰值 "+woodPeak+"  /  竹材 "+lastBamboo+" · 重建 "+restoredBamboo+" · 补充挂点 "+bambooOffers+
                "\n绳子观测 "+(On(Feature.Materials)&&materialScale.Value>1?ropeStatus+" · "+ropeShape+" · "+lastRopeSearch:"请打开背包材料扩容并选 2 倍以上")+" · 峰值 "+ropePeak+
                "\n绳子入包 "+ropeReceipt+" · 指定扩展格 "+ropeRouted+" 次";
        }
    }
}
