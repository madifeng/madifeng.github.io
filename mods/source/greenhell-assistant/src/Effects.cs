using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
namespace GreenHellAssistant
{
    public sealed partial class Plugin
    {
        void Hook(string type,string method,int args,Type result,string before,string after=null){
            var member=Game.Method(type,method,args);
            if(member==null||result!=null&&member.ReturnType!=result||member.IsStatic||member.DeclaringType!=Game.T(type)){checks.Add(type+"."+method+" 未匹配");return;}
            try{
                HarmonyMethod Tag(string name)=>name==null?null:new HarmonyMethod(typeof(Plugin).GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic));
                harmony.Patch(member,Tag(before),Tag(after));
                checks.Add(type+"."+method+" 已挂接");
            }catch(Exception e){checks.Add(method+" 不可用 · "+e.GetType().Name);Logger.LogWarning(method+": "+e.Message);}
        }
        void Register(){
            Hook("DeathController","OnEnable",0,typeof(void),nameof(Died));
            Hook("DeathController","DropInventory",0,typeof(void),nameof(KeepBag));
            Hook("Food","Spoil",0,typeof(void),nameof(CheckFresh));
            Hook("ConstructionGhost","CanBePlaced",0,typeof(bool),null,nameof(Relax));
        }
        static bool Enabled(Feature f)=>Active!=null&&Active.isActiveAndEnabled&&Active.On(f);
        static bool KeepBag()=>!Enabled(Feature.Keep);
        static void Died(){if(Enabled(Feature.Death))Active.Safe("死亡标记",Active.MarkDeath);}
        static bool CheckFresh(object __instance)=>!(Enabled(Feature.Fresh)&&InFoodScope(__instance));
        static bool InFoodScope(object item)=>Game.Bool(item,"m_InInventory")||Game.Bool(item,"m_InStorage")||Game.Bool(item,"m_InPlayersHand");
        static void Relax(object __instance,ref bool __result){
            if(__result||!Enabled(Feature.Build))return;
            var c=__instance as Component;
            if(!c||!Active.player||Vector3.Distance(c.transform.position,Active.player.transform.position)>15f)return;
            string why=Game.Str(c,"m_ProhibitionType").ToLowerInvariant();
            if(why.Contains("collision")||why.Contains("overlap")||why.Contains("occupied")||why.Contains("water")||why.Contains("support")||why.Contains("player"))return;
            if(Physics.Raycast(c.transform.position+Vector3.up*1.8f,Vector3.down,5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))__result=true;
        }
        object bag; Change weight;int lastCap;
        void Weight(){
            object next=Game.Instance("InventoryBackpack");
            if(!On(Feature.Weight)||bag!=next||lastCap!=capacity.Value)UndoWeight();
            if(!On(Feature.Weight)||next==null||weight!=null||Game.Read(next,"m_MaxWeight")==null)return;
            bag=next;lastCap=capacity.Value;weight=Change.Set(next,"m_MaxWeight",lastCap);
            Game.Call(next,"CalculateCurrentWeight");
        }
        void UndoWeight(){weight?.Undo();weight=null;if(bag!=null)Game.Call(bag,"CalculateCurrentWeight");bag=null;}
        readonly List<Change> changes=new List<Change>();
        object book;
        void UndoRecipes(){for(int i=changes.Count-1;i>=0;i--)changes[i].Undo();changes.Clear();book=null;}
        void ApplyRecipes(){
            object next=Game.Instance("ItemsManager");
            if(book!=null&&book!=next)UndoRecipes();
            if(!On(Feature.Craft)||next==null||next==book)return;
            foreach(var row in Rules.Recipes){
                var info=Game.GetInfo(next,row[0]);
                if(info==null||!(Game.Read(info,"m_Craftable") is bool))continue;
                var parts=new Dictionary<int,int>();
                for(int i=1;i<row.Length;i+=2){
                    var ingredient=Game.GetInfo(next,row[i]);var id=Game.Read(ingredient,"m_ID");
                    if(id!=null)parts[Convert.ToInt32(id)]=int.Parse(row[i+1]);
                }
                if(parts.Count!=(row.Length-1)/2)continue;
                var c=Change.Set(info,"m_Components",parts);if(c==null)continue;
                var d=Change.Set(info,"m_Craftable",true);
                if(d==null){c.Undo();continue;}
                changes.Add(c);changes.Add(d);
            }
            if(changes.Count>0)book=next;
        }
        bool timeKnown;
        double prevTime;
        double FreshClock(){
            var cycle=Game.Read(Game.Read(Game.Instance("MainLevel"),"m_TODSky"),"Cycle");
            object time=Game.Read(cycle,"GameTime");
            if(!On(Feature.Fresh)||time==null){timeKnown=false;return 0;}
            double now=Convert.ToDouble(time),dt=timeKnown?now-prevTime:0;
            timeKnown=true;prevTime=now;return Math.Max(0,dt);
        }
        static void Freeze(object o,double dt){
            if(dt<=0||!InFoodScope(o))return;
            var info=Game.Read(o,"m_FInfo");
            if(info==null||Game.Str(info,"m_State").IndexOf("Spoil",StringComparison.OrdinalIgnoreCase)>=0)return;
            bool triggered=Game.Bool(info,"m_SpoilOnlyIfTriggered");
            var owner=triggered?o:info;var key=triggered?"m_FirstTriggerTime":"m_CreationTime";
            var val=Game.Read(owner,key);
            if((val is double||val is float)&&Convert.ToDouble(val)>=0)Game.Write(owner,key,Convert.ToDouble(val)+dt);
        }
        bool adjusted;
        float ambient0,reflect0;Color color0;UnityEngine.Light sun;float sunBase;
        void RestoreLight(){
            if(!adjusted)return;
            RenderSettings.ambientIntensity=ambient0;RenderSettings.reflectionIntensity=reflect0;
            RenderSettings.ambientLight=color0;
            if(sun)sun.intensity=sunBase;
            adjusted=false;
        }
        void Light(){
            if(!On(Feature.Color)){RestoreLight();return;}
            if(sun!=RenderSettings.sun)RestoreLight();
            if(!adjusted){
                sun=RenderSettings.sun;if(sun)sunBase=sun.intensity;
                ambient0=RenderSettings.ambientIntensity;reflect0=RenderSettings.reflectionIntensity;
                color0=RenderSettings.ambientLight;adjusted=true;
            }
            float gain=brightness.Value*.01f;
            RenderSettings.ambientIntensity=ambient0*gain;
            RenderSettings.reflectionIntensity=reflect0*contrast.Value*.01f;
            Color tint=Color.LerpUnclamped(Color.white*color0.grayscale,color0,saturation.Value*.01f)*gain;
            tint.a=color0.a;RenderSettings.ambientLight=tint;
            if(sun)sun.intensity=sunBase*gain*contrast.Value*.01f;
        }
    }
}
