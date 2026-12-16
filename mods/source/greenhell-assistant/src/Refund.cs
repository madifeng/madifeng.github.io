using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
namespace GreenHellAssistant {
    public sealed partial class Plugin {
        [ThreadStatic] static object directBuilding;
        bool refundReady;
        void RegisterRefund(){
            MethodInfo hit=Game.Method("Construction","TakeDamage",1),destroy=Game.Method("Construction","DestroyMe",1);
            var building=Game.T("Construction");
            if(hit==null||destroy==null||hit.DeclaringType!=building||destroy.DeclaringType!=building||
                hit.IsStatic||destroy.IsStatic||hit.GetParameters()[0].ParameterType!=Game.T("DamageInfo")||
                destroy.GetParameters()[0].ParameterType!=typeof(bool)||destroy.ReturnType!=typeof(void)){
                checks.Add("拆除全返 未找到已知接口");return;
            }
            HarmonyMethod Tag(string name)=>new HarmonyMethod(typeof(Plugin).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static));
            harmony.Patch(hit,prefix:Tag(nameof(BeginBreak)),finalizer:Tag(nameof(EndBreak)));
            harmony.Patch(destroy,transpiler:Tag(nameof(RefundRolls)));
            checks.Add("拆除全返 "+(refundReady?"已识别原版材料掉落路径":"未匹配掉落路径，保留原版行为"));
        }
        static void BeginBreak(object __instance,object __0,out object __state){
            __state=directBuilding;directBuilding=null;
            if(!Enabled(Feature.Refund)||!Active.player||Active.dead||Game.Bool(__instance,"m_Destroying"))return;
            var who=Game.Read(__0,"m_Damager") as GameObject;
            if(who&&who==Active.player.gameObject)directBuilding=__instance;
        }
        static void EndBreak(object __state){directBuilding=__state;}
        static bool RefundFor(object owner)=>ReferenceEquals(owner,directBuilding)&&Enabled(Feature.Refund);
        static float ReturnRoll(float lo,float hi,object owner)=>RefundFor(owner)?0f:UnityEngine.Random.Range(lo,hi);
        static bool FilterMud(string id,string pattern,object owner){
            if(RefundFor(owner)&&(id=="mud_to_build"||id=="mud_from_water"))return false;
            return id.Contains(pattern);
        }
        // Only edit a unique, recognised refund roll inside Construction.DestroyMe.
        // Owner checks, slot iteration, spawning and replication remain with the game.
        static IEnumerable<CodeInstruction> RefundRolls(IEnumerable<CodeInstruction> instructions){
            var codes=instructions.ToList();
            var roll=typeof(UnityEngine.Random).GetMethod("Range",new[]{typeof(float),typeof(float)});
            var contains=typeof(string).GetMethod("Contains",new[]{typeof(string)});
            bool NumberAt(int i,float v)=>codes[i].opcode==OpCodes.Ldc_R4&&codes[i].operand is float f&&f==v;
            var candidates=new List<int>();
            for(int i=2;i+2<codes.Count;i++){
                if(codes[i].opcode!=OpCodes.Call||!Equals(codes[i].operand,roll)||!NumberAt(i-2,0)||!NumberAt(i-1,1)||!NumberAt(i+1,.5f))continue;
                int start=Math.Max(0,i-70);
                if(!codes.Skip(start).Take(i-start).Any(c=>c.operand is FieldInfo f&&f.Name=="m_Slots"))continue;
                if(!codes.Skip(i+2).Take(80).Any(c=>c.operand is MethodInfo m&&m.Name=="CreateItem"&&m.DeclaringType?.Name=="ItemsManager"))continue;
                candidates.Add(i);
            }
            if(Active!=null)Active.refundReady=false;
            if(candidates.Count!=1)return codes;
            int pick=candidates[0],mud=-1;
            for(int j=Math.Max(1,pick-14);j<pick;j++)
                if(Equals(codes[j].operand,contains)&&codes[j-1].opcode==OpCodes.Ldstr&&(string)codes[j-1].operand=="mud")mud=j;
            void Redirect(int at,string name){
                var target=typeof(Plugin).GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic);
                codes[at].opcode=OpCodes.Ldarg_0;codes[at].operand=null;
                codes.Insert(at+1,new CodeInstruction(OpCodes.Call,target));
            }
            Redirect(pick,nameof(ReturnRoll));
            if(mud>=0)Redirect(mud,nameof(FilterMud));
            if(Active!=null)Active.refundReady=true;
            return codes;
        }
    }
}
