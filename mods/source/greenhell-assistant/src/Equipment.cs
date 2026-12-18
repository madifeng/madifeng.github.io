using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace GreenHellAssistant {
    public sealed partial class Plugin {
        object[] leftArgs;
        int hitsProtected,decayChecks;
        string gearNote="";
        bool gearBound,decayBound;
        const BindingFlags TuningFlags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        bool TuneHook(MethodInfo original,string before,string after=null,string end=null){
            if(original==null||original.IsAbstract||original.IsStatic||original.ContainsGenericParameters)return false;
            HarmonyMethod Handler(string name)=>name==null?null:new HarmonyMethod(typeof(Plugin).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static));
            try{
                harmony.Patch(original,prefix:Handler(before),postfix:Handler(after),finalizer:Handler(end));
                return true;
            }catch(Exception e){checks.Add(original.Name+" · "+e.GetType().Name);return false;}
        }
        void RegisterGear(){
            var hand=getHand?.GetParameters()[0].ParameterType;
            if(hand!=null&&hand.IsEnum&&Enum.IsDefined(hand,"Left"))leftArgs=new[]{Enum.Parse(hand,"Left")};
            var item=Game.T("Item");
            var damage=Game.T("DamageInfo");
            var take=damage==null?null:item?.GetMethod("TakeDamage",TuningFlags|BindingFlags.DeclaredOnly,null,new[]{damage},null);
            gearBound=take!=null&&(take.ReturnType==typeof(bool)||take.ReturnType==typeof(void))&&TuneHook(take,nameof(GearDamage));
            var decay=item?.GetMethod("CanLoseHealth",TuningFlags|BindingFlags.DeclaredOnly,null,Type.EmptyTypes,null);
            decayBound=decay?.ReturnType==typeof(bool)&&TuneHook(decay,null,nameof(GearDecay));
            checks.Add("装备 Item.TakeDamage "+(gearBound?"已挂接":"未匹配")+" / CanLoseHealth "+(decayBound?"已挂接":"未匹配"));
        }
        bool Worn(object item){
            if(!player||item==null)return false;
            if(Game.Call(Game.Read(item,"m_Info"),"IsArmor") is true)
                return WearRules.IsGear(item,null,null,null,Game.Read(Game.Instance("PlayerArmorModule"),"m_LimbMap") as IDictionary);
            var equipped=Game.Read(Game.Instance("InventoryBackpack"),"m_EquippedItem");
            object right=null,left=null;
            if(!ReferenceEquals(equipped,item)&&getHand!=null){
                right=getHand.Invoke(player,rightArgs);
                if(leftArgs!=null&&!ReferenceEquals(right,item))left=getHand.Invoke(player,leftArgs);
            }
            return WearRules.IsGear(item,equipped,right,left,null);
        }
        static bool GearDamage(object __instance,object __0){
            if(!Enabled(Feature.Durability))return true;
            try{
                if(WearRules.Loss(__0)&&Active.Worn(__instance)){
                    Active.hitsProtected++;
                    return false;
                }
            }catch(Exception e){Active.gearNote=e.GetType().Name;}
            return true;
        }
        static void GearDecay(object __instance,ref bool __result){
            if(!__result||!Enabled(Feature.Durability))return;
            try{
                if(Active.Worn(__instance)){__result=false;Active.decayChecks++;}
            }catch(Exception e){Active.gearNote=e.GetType().Name;}
        }
        string WearStatus()=>"装备耐久 · "+(!On(Feature.Durability)?"关闭":gearBound?"命中接口已挂接":"命中接口未匹配")+
            " · 本次拦截 "+hitsProtected+" 次，持续损耗检查 "+decayChecks+" 次"+(gearNote.Length==0?"":" · "+gearNote);
    }
}
