using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace GreenHellAssistant {
    public sealed partial class Plugin {
        ConfigEntry<int> guideMode;
        string guideQuery="";
        readonly Dictionary<Dot,GuidePlace> mapped=new Dictionary<Dot,GuidePlace>();
        readonly List<GuidePlace> catalogue=new List<GuidePlace>();
        static bool GuideSwitch(Feature f)=>f==Feature.Sites||f==Feature.Story||f==Feature.GuideLoot||f==Feature.Blueprints;
        GuideLayer Layers=>(On(Feature.Sites)?GuideLayer.Site:0)|(On(Feature.Story)?GuideLayer.Event:0)|
                          (On(Feature.GuideLoot)?GuideLayer.Loot:0)|(On(Feature.Blueprints)?GuideLayer.Plan:0);
        GuideMode Edition=>Guidebook.Mode(guideMode.Value);
        void ClearPlaces(){
            if(target!=null&&mapped.ContainsKey(target)){target=null;clipInfo="";}
            sites.Clear();mapped.Clear();catalogue.Clear();siteIndex=0;nextSiteCheck=0;siteMessage="";
        }
        void MapSites(){
            if(Layers==0||!(On(Feature.Mini)||page==2||page==8||page==9))return;
            if(catalogue.Count==0&&siteIndex==0){
                catalogue.AddRange(Guidebook.Find(Edition,Layers,""));
                if(catalogue.Count==0){siteIndex=1;siteMessage="该模式没有符合此图层的点位";return;}
            }
            if(siteIndex>=catalogue.Count||Time.unscaledTime<nextSiteCheck)return;
            var pos=player.transform.position;
            var check=ReadCell(pos.x,pos.z);object[] gpsArgs={0,0};Game.Call(player,"GetGPSCoordinates",gpsArgs);
            if(!check.Valid||!Equals(gpsArgs[0],check.W)||!Equals(gpsArgs[1],check.S)){
                siteMessage="未能核对手表坐标，请按坐标查找或手动标点";nextSiteCheck=Time.unscaledTime+8;return;
            }
            // At most one independent grid conversion per frame. Never store reference pins in pins.txt.
            var place=catalogue[siteIndex++];
            if(Navigation.Resolve(ReadCell,pos.x,pos.z,place.W,place.S,out float x,out float z)){
                var dot=new Dot(new Vector3(x,pos.y,z),place.Name+" "+place.Position,"guide");
                sites.Add(dot);mapped[dot]=place;
            }
            siteMessage="已定位 "+sites.Count+" / "+catalogue.Count+" 个攻略点"+(siteIndex<catalogue.Count?" · 定位中":"");
        }
        string GuideDetails(Dot d){
            if(d==null||!mapped.TryGetValue(d,out var p))return "";
            return p.Details(p.Visible(Edition,Layers));
        }
        void GuidePanel(){
            Title("攻略点    /    按当前存档选择模式，默认生存");
            GUILayout.BeginHorizontal();
            for(int i=0;i<Guidebook.Modes.Length;i++){
                if(i!=0)GUILayout.Space(6);
                if(Chip(Guidebook.Modes[i],guideMode.Value==i)&&guideMode.Value!=i){
                    guideMode.Value=i;ClearPlaces();guideQuery="";
                }
            }
            GUILayout.EndHorizontal();GUILayout.Space(8);
            foreach(var pair in guidePairs){
                GUILayout.BeginHorizontal();
                foreach(var f in pair){
                    if(f!=pair[0])GUILayout.Space(6);
                    if(Switch(names[(int)f],On(f)))Toggle(f);
                }
                GUILayout.EndHorizontal();GUILayout.Space(6);
            }
            Hint("地图只标记上面已开启的图层。蓝色图纸代表蓝图，青色箱子代表关键物资，粉星含剧透。一个地点可有多条线索。");
            Hint("坐标指向格中心。到场查看实物或互动后按 N 核对蓝图。这里不判断是否已拾取、解锁或触发。");
            GUILayout.BeginHorizontal();
            GUILayout.Label("地点 / 物品 / 蓝图",detail,GUILayout.Width(146),GUILayout.Height(32));
            guideQuery=GUILayout.TextField(guideQuery,42,GUILayout.Height(32));
            GUILayout.Space(6);
            if(Chip("清空",false,70))guideQuery="";
            if(player&&Layers!=0){GUILayout.Space(6);if(Chip("重新定位",false,104))ClearPlaces();}
            GUILayout.EndHorizontal();
            if(Layers==0)Hint("先打开一个图层。例如开启「蓝图解锁点」，搜索「武器架」。");
            else{
                Hint((player?siteMessage:"进入存档后可导航")+"    /    搜索只筛选此列表");
                int count=0;
                foreach(var p in Guidebook.Find(Edition,Layers,guideQuery)){
                    count++;
                    var shown=p.Visible(Edition,Layers);
                    var dot=sites.FirstOrDefault(d=>mapped[d]==p);
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(Symbol(p.Symbol(shown)),GUILayout.Width(24),GUILayout.Height(24));
                    GUILayout.Label(p.Name+"   "+p.Position,detail,GUILayout.Height(32),GUILayout.ExpandWidth(true));
                    bool choose=dot!=null&&Chip("导航   "+(int)Distance(dot)+" m",false,148);
                    GUILayout.EndHorizontal();
                    if(choose){
                        if(!On(Feature.Route))Toggle(Feature.Route);
                        SelectPoint(dot);Panel(2);return;
                    }
                    string desc=p.Details(shown);
                    if(desc.Length>0)Hint(desc);
                    GUILayout.Space(4);
                }
                if(count==0)Hint("没有匹配项，请检查模式、图层或搜索词。生存模式没有剧情事件。");
            }
            if(Chip("返回地图"))Panel(2);
        }
        static readonly Feature[][] guidePairs={new[]{Feature.GuideLoot,Feature.Blueprints},new[]{Feature.Sites,Feature.Story}};
    }
}
