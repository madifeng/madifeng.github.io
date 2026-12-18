using System;
using System.Collections;
namespace GreenHellAssistant {
    internal static class WearRules {
        static readonly string[] Kinds={"IsWeapon","IsTool","IsAxe","IsKnife","IsMachete","IsBow","IsFishingRod"};
        internal static bool IsGear(object item,object equipped,object right,object left,IDictionary limbs){
            var info=Game.Read(item,"m_Info");
            if(info==null||Game.Bool(item,"m_IsTree")||Game.Bool(item,"m_InStorage")||Game.Bool(item,"m_OnCraftingTable"))return false;
            if(!(Game.Read(info,"m_Health") is float health)||!(health>0)||float.IsInfinity(health))return false;
            if(Game.Call(info,"IsArmor") is true){
                if(limbs!=null)foreach(object slot in limbs.Values)
                    if(ReferenceEquals(Game.Read(slot,"m_AttachedArmor"),item))return true;
                return false;
            }
            if(!ReferenceEquals(item,equipped)&&!ReferenceEquals(item,right)&&!ReferenceEquals(item,left))return false;
            if(Game.Call(info,"IsFood") is true||Game.Call(info,"IsTorch") is true||Game.Call(info,"IsHeavyObject") is true)return false;
            foreach(string check in Kinds)if(Game.Call(info,check) is true)return true;
            return false;
        }
        internal static bool Loss(object hit)=>Game.Read(hit,"m_Damage") is float n&&n>0&&!float.IsInfinity(n);
    }
    internal static class VisibilityRules {
        // 0 = exploration, 1 = construction. Read the hour as an input only.
        internal static float Strength(int mode,float hour,bool? night){
            if(mode==1)return 1f;
            if(mode!=0)return 0f;
            if(!(hour>=0f&&hour<=24f))return night==true?1f:0f;
            float t=Math.Max(0f,Math.Min(1f,(Math.Abs(hour-12f)-5.5f)*.5f));
            return t*t*(3f-2f*t);
        }
        internal static float Fill(bool build,float factor,float sunlight){
            float goal=build?1.05f:.48f;
            return Math.Max(0f,goal-Math.Max(0f,sunlight))*factor;
        }
    }
}
