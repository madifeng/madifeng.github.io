using System;
using System.Collections.Generic;
using System.Reflection;
using System.Globalization;
using System.Linq;
namespace GreenHellAssistant
{
    // Resolve only named contracts, keep optional members isolated between game patches.
    internal static class Game
    {
        const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly;
        static readonly Dictionary<string,Type> Types=new Dictionary<string,Type>();
        static readonly Dictionary<Type,Dictionary<string,MemberInfo>> Meta=new Dictionary<Type,Dictionary<string,MemberInfo>>();
        internal static Type T(string name)
        {
            if(!Types.TryGetValue(name,out var t))
            {t=Type.GetType(name+", Assembly-CSharp",false);Types[name]=t;}
            return t;
        }
        static MemberInfo Find(Type type,string key,int argc=-1)
        {
            if(type==null)return null;
            if(!Meta.TryGetValue(type,out var members)) Meta[type]=members=new Dictionary<string,MemberInfo>();
            string signature=argc<0?key:key+"#"+argc;
            if(members.TryGetValue(signature,out var found))return found;
            for(var t=type;t!=null;t=t.BaseType){
                if(argc<0)found=(MemberInfo)t.GetField(key,Flags)??t.GetProperty(key,Flags);
                else found=t.GetMethods(Flags).FirstOrDefault(m=>m.Name==key&&m.GetParameters().Length==argc);
                if(found!=null)break;
            }
            return members[signature]=found;
        }
        internal static string Describe(string type,string key){
            string Kind(Type t)=>t.IsGenericType?t.Name.Split('`')[0]+"<"+string.Join(",",t.GetGenericArguments().Select(a=>a.Name))+">":t.Name;
            var info=Find(T(type),key);
            if(info is FieldInfo f)return "字段 "+Kind(f.FieldType);
            if(info is PropertyInfo p)return "属性 "+Kind(p.PropertyType)+(p.CanWrite?" 可写":" 只读");
            return "未匹配";
        }
        internal static MethodInfo Method(string type,string key,int argc)=>(MethodInfo)Find(T(type),key,argc);
        internal static bool Has(string type,string field)=>Find(T(type),field)!=null;
        internal static object Read(object source,string key)
        {
            if(source==null)return null;
            try{
                var m=Find(source as Type??source.GetType(),key);
                if(m is FieldInfo f)return f.GetValue(f.IsStatic?null:source);
                if(m is PropertyInfo p)return p.GetValue(source is Type?null:source,null);
            }catch(MemberAccessException){}catch(TargetInvocationException){}catch(TargetException){}
            return null;
        }
        internal static string Str(object source,string key)=>Read(source,key)?.ToString()??"";
        internal static bool Bool(object source,string key)=>Read(source,key) is bool b&&b;
        internal static bool Write(object source,string field,object value)
        {
            if(source==null)return false;
            try{
                if(!(Find(source.GetType(),field) is FieldInfo f)||f.IsStatic||f.IsInitOnly)return false;
                if(value!=null&&!f.FieldType.IsInstanceOfType(value))value=Convert.ChangeType(value,f.FieldType,CultureInfo.InvariantCulture);
                f.SetValue(source,value);
                return true;
            }catch(Exception){return false;}
        }
        internal static object Call(object source,string name,params object[] pars)
        {
            if(source==null)return null;
            try{
                var m=Find(source as Type??source.GetType(),name,pars.Length) as MethodInfo;
                return m?.Invoke(m.IsStatic?null:source,pars);
            }catch(Exception){return null;}
        }
        internal static object Instance(string type)=>Call(T(type),"Get")??Read(T(type),"Instance");
        internal static string ItemName(object o){
            string id=Str(Read(o,"m_Info")??Read(o,"m_ItemInfo"),"m_ID");
            return id.Length==0?Call(o,"GetInfoID")?.ToString()??"":id;
        }
        internal static bool Stored(object o)=>Bool(o,"m_InInventory")||Bool(o,"m_InStorage")||Bool(o,"m_InPlayersHand")||Bool(o,"m_OnCraftingTable");
        internal static object GetInfo(object manager,string id)
        {
            var e=T("Enums.ItemID")??T("ItemID");
            if(e==null||!Enum.IsDefined(e,id))return null;
            var m=manager?.GetType().GetMethod("GetInfo",new[]{e});
            return m?.Invoke(manager,new object[]{Enum.Parse(e,id)});
        }
        internal static string Validate(string id,string field)
            => T(id)==null?"无类型":Has(id,field)?"已匹配":"无字段";
    }
    internal sealed class Change
    {
        readonly object subject,original,applied;
        readonly string field;
        Change(object o,string f,object a,object b){subject=o;field=f;original=a;applied=b;}
        public static Change Set(object obj,string field,object value){
            var old=Game.Read(obj,field);
            if(!Game.Write(obj,field,value))return null;
            return new Change(obj,field,old,Game.Read(obj,field));
        }
        public void Undo(){
            if(Equals(Game.Read(subject,field),applied))Game.Write(subject,field,original);
        }
    }
}
