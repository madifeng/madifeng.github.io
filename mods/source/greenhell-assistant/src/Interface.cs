using System;
using UnityEngine;

namespace GreenHellAssistant
{
    public sealed partial class Plugin
    {
        static readonly Color Ink=new Color(.043f,.086f,.098f,.985f),Tile=new Color(.098f,.163f,.175f),
            Selected=new Color(.095f,.255f,.239f),Sea=new Color(.435f,.901f,.752f),
            Quiet=new Color(.651f,.748f,.75f),Paper=new Color(.929f,.967f,.95f);
        GUIStyle brand,subhead,detail,muted,focus,centered,black,amber;
        int section;
        bool narrow;
        GUIStyle LabelStyle(int size,Color ink,TextAnchor anchor=TextAnchor.MiddleLeft,bool bold=false){
            var style=new GUIStyle{fontSize=size,alignment=anchor,richText=false,clipping=TextClipping.Clip,
                                   fontStyle=bold?FontStyle.Bold:FontStyle.Normal};
            style.normal.textColor=style.hover.textColor=style.active.textColor=style.focused.textColor=ink;
            return style;
        }
        void MenuStyles(){
            if(brand!=null)return;
            brand=LabelStyle(21,Paper,TextAnchor.MiddleLeft,true);
            subhead=LabelStyle(18,Paper,TextAnchor.MiddleLeft,true);
            detail=LabelStyle(15,Paper);
            muted=LabelStyle(14,Quiet);muted.wordWrap=true;
            focus=LabelStyle(15,Sea);focus.wordWrap=true;
            centered=LabelStyle(15,Paper,TextAnchor.MiddleCenter);
            black=LabelStyle(15,Ink,TextAnchor.MiddleCenter,true);
            amber=LabelStyle(14,Gold);amber.wordWrap=true;
        }
        // Use Unity's own control IDs, clipping and focus handling. No new textures or skin changes.
        static Rect Cell(float h,float width=0){
            return width>0?GUILayoutUtility.GetRect(width,width,h,h):GUILayoutUtility.GetRect(0,4096,h,h,GUILayout.ExpandWidth(true));
        }
        static void Surface(Rect r,Color fill){
            if(Event.current.type!=EventType.Repaint)return;
            Fill(r,fill);
            if(r.Contains(Event.current.mousePosition))Fill(r,new Color(1,1,1,.08f));
        }
        bool Chip(string text,bool active=false,float width=0,float height=33,bool presetOnly=false){
            Rect r=Cell(height,width);
            if(active&&presetOnly){
                Surface(r,Selected);
                if(Event.current.type==EventType.Repaint)Fill(new Rect(r.x,r.yMax-2,r.width,2),Sea);
                return GUI.Button(r,text,activeTab);
            }
            Surface(r,active?Sea:Tile);
            return GUI.Button(r,text,active?black:centered);
        }
        bool Switch(string name,bool active,float width=0){
            var r=Cell(40,width);
            Surface(r,active?Selected:Tile);
            var flag=new Rect(r.xMax-44,r.y+8,34,24);
            if(Event.current.type==EventType.Repaint)Fill(flag,active?Sea:Ink);
            GUI.Label(new Rect(r.x+12,r.y,r.width-60,r.height),name,detail);
            GUI.Label(flag,active?"开":"关",active?black:centered);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        bool SectionButton(int index){
            var row=Choices[index];int count=0;
            foreach(var f in row)if(On(f))count++;
            var r=Cell(48,narrow?112:165);
            bool active=section==index;
            Surface(r,active?Selected:Ink);
            if(active&&Event.current.type==EventType.Repaint)Fill(new Rect(r.x,r.y,3,r.height),Sea);
            GUI.Label(new Rect(r.x+14,r.y,96,r.height),Sections[index],active?focus:detail);
            if(!narrow)GUI.Label(new Rect(r.xMax-50,r.y,48,r.height),count+" / "+row.Length,muted);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        void Hint(string line,bool warn=false){
            GUILayout.Space(5);
            GUILayout.Label(line,warn?amber:muted,GUILayout.MinHeight(21),GUILayout.ExpandWidth(true));
            GUILayout.Space(5);
        }
        void Window(){
            MenuStyles();
            float w=Mathf.Min(Screen.width-24,page==2?1120:928),h=Mathf.Min(Screen.height-32,page==2?850:638);
            narrow=w<882;
            var box=new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h);
            if(Event.current.type==EventType.Repaint){
                Fill(box,Ink);
                Fill(new Rect(box.x+20,box.y+21,5,22),Sea);
                Fill(new Rect(box.x+20,box.y+102,w-40,1),Tile);
            }
            GUILayout.BeginArea(new Rect(box.x+20,box.y+12,w-40,h-24));
            try{
                GUILayout.BeginHorizontal();
                GUILayout.Space(16);
                GUILayout.Label("GreenHell Assistant",brand,GUILayout.Width(225),GUILayout.Height(40));
                if(w>=720)GUILayout.Label("v0.4.0",muted,GUILayout.Width(72),GUILayout.Height(40));
                GUILayout.FlexibleSpace();
                bool power=Switch(allKey.Value+"  总开关",On(Feature.Master),155);
                GUILayout.Space(8);
                bool close=Chip("关闭   Esc",false,106,40);
                GUILayout.EndHorizontal();
                if(power){Toggle(Feature.Master);return;}
                if(close){Close();return;}
                GUILayout.Space(7);
                int next=page;
                GUILayout.BeginHorizontal();
                for(int i=1;i<titles.Length;i++){
                    if(i>1)GUILayout.Space(4);
                    var r=Cell(43);
                    bool active=i==page;
                    if(Event.current.type==EventType.Repaint){
                        if(active)Fill(new Rect(r.x,r.yMax-3,r.width,3),Sea);
                        else if(r.Contains(Event.current.mousePosition))Fill(r,Tile);
                    }
                    if(GUI.Button(r,titles[i],active?activeTab:centered))next=i;
                }
                GUILayout.EndHorizontal();
                if(next!=page){Panel(next);return;}
                GUILayout.Space(14);
                if(page==2){Atlas();return;}
                if(page==1){Options();return;}
                scroll=GUILayout.BeginScrollView(scroll);
                try{
                    if(page==3)Finder();else if(page==4)Care();else if(page==5)References();
                    else if(page==6)Diagnostics();else if(page==7)CampPage();else if(page==8)ShowLayers();else if(page==9)GuidePanel();
                }finally{GUILayout.EndScrollView();}
            }finally{GUILayout.EndArea();}
        }
        GUIStyle tabInk;
        GUIStyle activeTab=>tabInk??(tabInk=LabelStyle(16,Sea,TextAnchor.MiddleCenter,true));
    }
}
