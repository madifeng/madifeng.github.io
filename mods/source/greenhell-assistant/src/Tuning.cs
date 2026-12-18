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
    // Scale only the world clock's two phase durations for the duration of its own update.
    // Never set Unity timeScale, saved time, the hour, or the player's movement speed.
    internal struct ClockStep {
        internal float Day,Night;
        float appliedDay,appliedNight;
        internal bool Applied;
        internal static bool Solo(string visibility,string menu){
            if(string.Equals(menu,"Multiplayer",StringComparison.OrdinalIgnoreCase))return false;
            if(!string.IsNullOrEmpty(visibility))return string.Equals(visibility,"Singleplayer",StringComparison.OrdinalIgnoreCase);
            return string.Equals(menu,"Singleplayer",StringComparison.OrdinalIgnoreCase);
        }
        internal static ClockStep Begin(ref float day,ref float night,int dayPercent,int nightPercent){
            if(dayPercent<25||nightPercent<25||dayPercent>400||nightPercent>400||
               !(day>0)||!(night>0)||float.IsInfinity(day)||float.IsInfinity(night))return default;
            var step=new ClockStep{Day=day,Night=night,appliedDay=day*(dayPercent/100f),appliedNight=night*(nightPercent/100f)};
            if(float.IsInfinity(step.appliedDay)||float.IsInfinity(step.appliedNight)||!(step.appliedDay>0)||!(step.appliedNight>0))return default;
            day=step.appliedDay;night=step.appliedNight;step.Applied=true;
            return step;
        }
        internal void End(ref float day,ref float night){
            if(!Applied)return;
            if(day==appliedDay)day=Day;
            if(night==appliedNight)night=Night;
            Applied=false;
        }
    }
}
