using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
namespace GreenHellAssistant {
    public sealed partial class Plugin {
        readonly Dictionary<Icon,Texture2D> symbols=new Dictionary<Icon,Texture2D>();
        readonly Dictionary<string,ConfigEntry<bool>> types=new Dictionary<string,ConfigEntry<bool>>();
        readonly List<Dot> wildlife=new List<Dot>();
        readonly List<Dot> sites=new List<Dot>();
        readonly HashSet<int> scanned=new HashSet<int>();
        int siteIndex;
        float nextSiteCheck;
        string siteMessage="";
        static Icon TypeOf(Dot d)=>d.Key=="risk"?Icon.Risk:d.Key=="animal"?Icon.Animal:d.Key=="story"?Icon.Event:d.Key=="site"?Icon.Site:Markers.ForPin(d.Name);
        static Color InkColor(Icon k){
            int n=Markers.Colors[(int)k];
            return new Color(((n>>16)&255)/255f,((n>>8)&255)/255f,(n&255)/255f,1);
        }
        Texture2D Symbol(Icon k){
            if(symbols.TryGetValue(k,out var old))return old;
            int n=Markers.Sizes[(int)k],size=(n+2)*4;
            Color color=InkColor(k);var px=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                double u=(2*x+1-size)/(4.0*n),v=(size-1-2*y)/(4.0*n);
                if(Markers.Ink(k,u,v))px[y*size+x]=color;
                else for(int j=0;j<12;j++){
                    double a=j*Math.PI/6;
                    if(Markers.Ink(k,u+2.1/n*Math.Cos(a),v+2.1/n*Math.Sin(a))){
                        px[y*size+x]=new Color(.018f,.048f,.037f,.98f);break;
                    }
                }
            }
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true);
            tex.wrapMode=TextureWrapMode.Clamp;tex.SetPixels(px);tex.Apply(true,true);
            symbols[k]=tex;return tex;
        }
        void DrawMark(Vector2 p,Icon k,float scale=1){
            float n=(Markers.Sizes[(int)k]+2)*scale;
            GUI.DrawTexture(new Rect(Mathf.Round(p.x-n*.5f),Mathf.Round(p.y-n*.5f),n,n),Symbol(k));
        }
        void SetupLayers(){
            foreach(var group in Markers.Groups)types[group.Key]=Config.Bind("Wildlife",group.Key,true,group.Label);
            checks.Add("活动动物 "+Game.Validate("AIs.AIManager","m_ActiveAIs"));
        }
        void UpdatePlaces(Feature f){
            if(!On(f)){
                string key=f==Feature.Sites?"site":"story";
                if(target?.Key==key){target=null;clipInfo="";}
                sites.RemoveAll(d=>d.Key==key);
            }
            siteIndex=0;nextSiteCheck=0;siteMessage="";
        }
        void ClearPlaces(){
            if(sites.Contains(target))target=null;
            sites.Clear();siteIndex=0;nextSiteCheck=0;siteMessage="";
        }
        void ScanFauna(){
            wildlife.Clear();scanned.Clear();
            if((!On(Feature.Risk)&&!On(Feature.Animal))||(!On(Feature.Mini)&&page!=2))return;
            if(!(Game.Read(Game.Instance("AIs.AIManager"),"m_ActiveAIs") is IEnumerable list))return;
            foreach(var raw in list){
                if(!(raw is Component ai)||!ai||!ai.gameObject.activeInHierarchy||!scanned.Add(ai.GetInstanceID()))continue;
                string id=Game.Str(ai,"m_ID");
                if(!Markers.Identify(id,true,out var group)||!On(group.Risk?Feature.Risk:Feature.Animal)||!types[group.Key].Value)continue;
                if(!(Game.Call(ai,"IsDead") is false)||Game.Bool(ai,"m_Hallucination"))continue;
                wildlife.Add(new Dot(ai.transform.position,Markers.AnimalName(id,group),group.Risk?"risk":"animal",ai));
            }
        }
        bool Current(Dot d){
            return d.Obj&&d.Obj.gameObject.activeInHierarchy&&On(d.Key=="risk"?Feature.Risk:Feature.Animal);
        }
        void MapSites(){
            if(!(On(Feature.Sites)||On(Feature.Story))||!(On(Feature.Mini)||page==2||page==8))return;
            if(siteIndex>=Markers.Places.Length||Time.unscaledTime<nextSiteCheck)return;
            var pos=player.transform.position;
            var check=ReadCell(pos.x,pos.z);object[] gpsArgs={0,0};Game.Call(player,"GetGPSCoordinates",gpsArgs);
            if(!check.Valid||!Equals(gpsArgs[0],check.W)||!Equals(gpsArgs[1],check.S)){
                siteMessage="未能核对手表坐标，保留手动标点";nextSiteCheck=Time.unscaledTime+8;return;
            }
            // At most one grid conversion per frame, once per scene or layer change.
            var place=Markers.Places[siteIndex++];
            if(On(place.Story?Feature.Story:Feature.Sites)&&!sites.Any(d=>d.Name.StartsWith(place.Name+" "))&&Navigation.Resolve(ReadCell,pos.x,pos.z,place.W,place.S,out float x,out float z))
                sites.Add(new Dot(new Vector3(x,0,z),place.Name+" "+place.W+"W "+place.S+"S",place.Story?"story":"site"));
            siteMessage="已定位 "+sites.Count+" / "+Markers.Places.Count(a=>On(a.Story?Feature.Story:Feature.Sites))+" 个参考地点";
        }
        void ShowLayers(){
            MiniSettings();
            Title("地图图例    /    小地图和 F7 共用");
            for(int i=0;i<Markers.Labels.Length;i+=3){
                GUILayout.BeginHorizontal();
                for(int j=i;j<i+3&&j<Markers.Labels.Length;j++){
                    GUILayout.Label(Symbol((Icon)j),GUILayout.Width(23),GUILayout.Height(23));
                    GUILayout.Label(Markers.Labels[j],Wrap,GUILayout.ExpandWidth(true));
                }
                GUILayout.EndHorizontal();
            }
            Title("动物   ·   只显示游戏当前已加载、存活且能识别的个体");
            foreach(bool risk in new[]{true,false}){
                var key=risk?Feature.Risk:Feature.Animal;
                if(GUILayout.Button(names[(int)key]+"   "+(On(key)?"已开":"已关"),GUILayout.Height(30)))Toggle(key);
                if(!On(key))continue;
                foreach(var g in Markers.Groups.Where(a=>a.Risk==risk)){
                    var opt=types[g.Key];var newValue=GUILayout.Toggle(opt.Value,g.Label);
                    if(newValue!=opt.Value){opt.Value=newValue;nextScan=0;wildlife.Clear();}
                }
            }
            GUILayout.Label("红点用于提醒靠近时要留意的物种，不表示动物正在攻击。队友显示需开启“队友常显与距离”。",Wrap);
            Title("参考地点   ·   默认关闭，剧情层包含剧透");
            foreach(var f in new[]{Feature.Sites,Feature.Story})
                if(GUILayout.Button(names[(int)f]+"   "+(On(f)?"已开":"已关"),GUILayout.Height(28)))Toggle(f);
            GUILayout.Label("参考地点指向攻略坐标格中心，可能与不同模式的实际位置有偏差。事件星号表示剧情相关位置或你的标记，无法判断事件是否已触发。",Wrap);
            if(player&&(On(Feature.Sites)||On(Feature.Story))){
                GUILayout.Label(siteMessage,Wrap);
                foreach(var place in sites){
                    if(GUILayout.Button(place.Name+"    ·    "+(int)Distance(place)+" m")){
                        if(!On(Feature.Route))Toggle(Feature.Route);SelectPoint(place);Panel(2);
                    }
                }
                if(GUILayout.Button("重新定位"))ClearPlaces();
            }
            if(GUILayout.Button("返回地图"))Panel(2);
        }
    }
}
