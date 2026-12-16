using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
namespace GreenHellAssistant {
    internal sealed class Stock {
        internal readonly Dictionary<string,int> Counts=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        internal int this[string key]=>Counts.TryGetValue(key,out int n)?n:0;
        internal void Add(string key,int number=1){
            if(!string.IsNullOrWhiteSpace(key)&&key!="None"&&number>0)Counts[key]=checked(this[key]+number);
        }
        internal int Pull(string key,Stock bag,Stock boxes)=>Math.Min(boxes[key],Math.Max(0,this[key]-bag[key]));
        internal int Lacking(string key,Stock bag,Stock boxes)=>Math.Max(0,this[key]-bag[key]-boxes[key]);
        internal bool CanDeposit(string key,Stock boxes,int keep)=>this[key]>Math.Max(0,keep)&&boxes[key]>0;
        internal void AddGhost(object ghost) {
            if(Game.Str(ghost,"m_State")!="Building"||Game.Bool(ghost,"m_Challenge")||Game.Call(ghost,"IsReady") is true)return;
            if(!(Game.Read(ghost,"m_Steps") is IList steps)||!(Game.Read(ghost,"m_CurrentStep") is int step)||step<0)return;
            for(int i=step;i<steps.Count;i++) {
                if(!(Game.Read(steps[i],"m_Slots") is IEnumerable slots))continue;
                foreach(var slot in slots){
                    if(!(Game.Read(slot,"m_Fulfilled") is false))continue;
                    string id=Game.Str(slot,"m_ItemID");
                    Add(id==""||id=="None"?Game.Str(slot,"m_ItemName"):id);
                }
            }
        }
    }
    // Never create a clone to move a physical item. Verify container membership, even if the game threw after insertion.
    internal enum MoveResult { Moved,Skipped,Returned,Uncertain }
    internal sealed class Pocket {
        internal readonly object Owner;
        internal readonly bool Bag;
        readonly MethodInfo remove,insert;
        internal IList List=>Game.Read(Owner,"m_Items") as IList;
        internal bool Ready=>remove!=null&&insert!=null&&List!=null;
        internal Pocket(object owner,bool bag,Type itemType) {
            Owner=owner;Bag=bag;
            if(owner==null||itemType==null)return;
            foreach(var m in owner.GetType().GetMethods(BindingFlags.Instance|BindingFlags.Public)) {
                if(m.Name!="RemoveItem"&&m.Name!="InsertItem")continue;
                var ps=m.GetParameters();
                if(ps.Length<2||ps[0].ParameterType!=itemType)continue;
                if(m.Name=="RemoveItem"&&ps.Length==2&&ps[1].ParameterType==typeof(bool))remove=m;
                if(m.Name=="InsertItem"&&ps.Length==(bag?8:6)&&!ps[1].ParameterType.IsValueType&&!ps[2].ParameterType.IsValueType&&
                  ps.Skip(3).All(p=>p.ParameterType==typeof(bool))&&m.ReturnType.IsEnum)insert=m;
            }
        }
        internal bool Contains(object it)=>List!=null&&List.Contains(it);
        internal bool Insert(object item) {
            if(!Ready||item==null)return false;
            if(!Contains(item))try{
                var args=Bag?new object[]{item,null,null,true,false,false,true,true}:new object[]{item,null,null,false,false,false};
                insert.Invoke(Owner,args);
            }catch(Exception){}
            return Contains(item);
        }
        internal MoveResult Move(object item,Pocket destination,Action<object> rescue) {
            if(item==null||!Ready||destination==null||!destination.Ready||!Contains(item)||destination.Contains(item)||
               !remove.GetParameters()[0].ParameterType.IsInstanceOfType(item))return MoveResult.Skipped;
            bool removed=false;
            try{remove.Invoke(Owner,new object[]{item,false});removed=true;}catch(Exception){}
            if(Contains(item))return MoveResult.Skipped;
            if(destination.Contains(item))return MoveResult.Moved;
            if(removed&&destination.Insert(item))return MoveResult.Moved;
            if(destination.Contains(item))return MoveResult.Moved;
            if(Insert(item))return MoveResult.Returned;
            if(!Contains(item)&&!destination.Contains(item)&&!Game.Stored(item))rescue?.Invoke(item);
            return MoveResult.Uncertain;
        }
    }
}
