using System;
using System.Collections.Generic;
using UnityEngine;
namespace GreenHellAssistant {
    public sealed partial class Plugin {
        IEnumerable<string> KeyLabels(){
            yield return findKey.Value+"  寻找";
            yield return mapKey.Value+"  地图";
            yield return menuKey.Value+"  面板";
            yield return allKey.Value+"  总开关";
            if(On(Feature.Stash))yield return stashKey.Value+"  入箱";
            if(On(Feature.Drop))yield return dropKey.Value+"  丢出";
        }
        int MiniLimit(){
            int fs=Mathf.Clamp(Mathf.RoundToInt(Screen.height/76f),12,18);
            int count=0;foreach(var _ in KeyLabels())count++;
            int lines=On(Feature.Keys)?(folded.Value?1:count):0;
            float top=lines==0?Screen.height*.11f:Screen.height*.225f+lines*(fs+12)+8;
            return (int)Mathf.Min(480f,Screen.height*.74f-top,Screen.width*.36f);
        }
        GUIStyle sideStyle;
        void SmallHud(){

            int fs=Mathf.Clamp(Mathf.RoundToInt(Screen.height/76f),12,18);
            if(sideStyle==null)sideStyle=new GUIStyle(GUI.skin.label){richText=false,wordWrap=false,alignment=TextAnchor.MiddleCenter,clipping=TextClipping.Clip};
            sideStyle.fontSize=fs;
            void Line(string label,bool right,float y){
                if(string.IsNullOrEmpty(label))return;
                sideStyle.normal.textColor=right?new Color(.89f,.97f,.90f,.95f):Gold;
                float h=fs+10,w=Math.Min(Screen.width*.33f,Math.Max(right?6.7f*fs:0,sideStyle.CalcSize(new GUIContent(label)).x+16));
                Rect r=new Rect(right?Screen.width-w-12:12,y,w,h);
                Fill(r,new Color(.015f,.065f,.05f,.61f));GUI.Label(r,label,sideStyle);
            }
            if(On(Feature.Status)&&On(Feature.Health))
                Line(Rules.Hint(alerts,Time.unscaledTime),false,Screen.height*.225f);
            if(!On(Feature.Keys))return;
            float y=Screen.height*.225f;
            if(folded.Value)Line(menuKey.Value+"  面板",true,y);
            else foreach(var s in KeyLabels()){Line(s,true,y);y+=fs+12;}
        }
    }
}
