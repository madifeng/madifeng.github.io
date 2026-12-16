using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace GreenHellAssistant {
    public sealed partial class Plugin {
        Texture2D pointer;
        Terrain[] localTiles=Array.Empty<Terrain>();
        readonly List<Dot> nearDots=new List<Dot>();
        readonly HashSet<int> drawn=new HashSet<int>();
        float nextTiles,nextCompass;
        string north="";
        void MinimapScan(Vector3 pos) {
            nearDots.Clear();
            if((On(Feature.Mini)||page==2)&&Time.unscaledTime>=nextCompass){
                nextCompass=Time.unscaledTime+30;
                north=Navigation.North(ReadCell,pos.x,pos.z);
            }
            if(!On(Feature.Mini)||!On(Feature.MapItems)||selected.Count==0)return;
            float range=miniRange.Value;
            nearDots.AddRange(hits.Where(h=>selected.Contains(h.Key)&&Math.Abs(h.Pos.x-pos.x)<=range+5&&Math.Abs(h.Pos.z-pos.z)<=range+5)
                .OrderBy(h=>(h.Pos-pos).sqrMagnitude).Take(96));
        }
        void Arrow(Vector2 p,float angle,float size,Color ink) {
            if(!pointer){
                const int n=48;
                var pixels=new Color[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                    float dx=Math.Abs(x-23.5f),dy=47-y;
                    bool body=dx<=dy*.42f&&dy<=35+dx*.53f;
                    bool border=dx<=dy*.42f+3&&dy<=38+dx*.53f;
                    pixels[y*n+x]=body?Color.white:border?new Color(.025f,.075f,.055f):Color.clear;
                }
                pointer=new Texture2D(n,n,TextureFormat.RGBA32,false);
                pointer.wrapMode=TextureWrapMode.Clamp;
                pointer.SetPixels(pixels);pointer.Apply(false,true);
            }
            var old=GUI.matrix;var saved=GUI.color;
            try{
                GUIUtility.RotateAroundPivot(angle,p);GUI.color=ink;
                GUI.DrawTexture(new Rect(p.x-size/2,p.y-size/2,size,size),pointer);
            }finally{GUI.matrix=old;GUI.color=saved;}
        }
        void MiniMap(){
            if(!On(Feature.Mini))return;
            float side=Mathf.Min(miniSize.Value,Screen.height*.32f,Screen.width*.31f);
            if(side<85)return;
            var area=new Rect(Screen.width-side-17,Screen.height-side-Screen.height*.26f,side,side);
            var origin=player.transform.position;
            float half=side*.5f,range=miniRange.Value,unit=half/range,alpha=miniOpacity.Value*.01f;
            var mid=new Vector2(half,half);
            Vector2 Project(Vector3 p)=>new Vector2(half+(p.x-origin.x)*unit,half-(p.z-origin.z)*unit);
            Color old=GUI.color;
            Fill(new Rect(area.x-2,area.y-2,side+4,side+4),new Color(.03f,.085f,.065f,alpha*.38f));
            GUI.BeginGroup(area);
            try{
                var bounds=new Rect(0,0,side,side);
                Fill(bounds,new Color(.055f,.14f,.11f,alpha*.75f));
                GUI.color=new Color(1,1,1,alpha);
                if(mapImage){
                    Vector2 p=Project(new Vector3(xmin,0,zmax));
                    GUI.DrawTexture(new Rect(p.x,p.y,unit*(xmax-xmin),unit*(zmax-zmin)),mapImage);
                }else DrawTerrain(Project,unit,bounds);
                GUI.color=Color.white;
                float step=unit*(range>=100?50:range>=50?25:10);
                var zero=Project(Vector3.zero);
                var rule=new Color(.86f,.97f,.86f,alpha*.23f);
                for(float x=Mathf.Repeat(zero.x,step);x<side;x+=step)Fill(new Rect(x,0,1,side),rule);
                for(float y=Mathf.Repeat(zero.y,step);y<side;y+=step)Fill(new Rect(0,y,side,1),rule);
                Color border=new Color(.85f,1,.83f,.64f);
                Fill(new Rect(0,0,1,side),border);Fill(new Rect(side-1,0,1,side),border);
                Fill(new Rect(0,0,side,1),border);Fill(new Rect(0,side-1,side,1),border);
                var facing=cam.transform.forward;
                if(Math.Abs(facing.x)+Math.Abs(facing.z)<.001f)facing=player.transform.forward;
                var dir=new Vector2(facing.x,-facing.z).normalized;
                void PlaceMark(Vector2 p,Icon k){
                    if(!bounds.Contains(p))return;
                    var v=p-mid;
                    // Keep very close encounters visible just outside the player arrow.
                    if((k==Icon.Risk||k==Icon.Friend)&&v.sqrMagnitude<196)
                        p=mid+(v.sqrMagnitude>.001f?v.normalized:new Vector2(0,-1))*14;
                    DrawMark(p,k);
                }
                drawn.Clear();
                if(On(Feature.MapItems))foreach(var h in nearDots){
                    if(!h.Obj||!h.Obj.gameObject.activeInHierarchy||!selected.Contains(h.Key)||Game.Stored(h.Obj))continue;
                    var p=Project(h.Location);
                    if(!bounds.Contains(p)||!drawn.Add((int)(p.x/7)+(int)(p.y/7)*1000))continue;
                    PlaceMark(p,Icon.Supply);
                    if(drawn.Count>=32)break;
                }
                foreach(var d in sites)if(d!=Aim)PlaceMark(Project(d.Pos),TypeOf(d));
                if(On(Feature.Route))foreach(var d in pins)if(d!=Aim)PlaceMark(Project(d.Pos),TypeOf(d));
                if(On(Feature.Death)&&deathDot!=null&&deathDot!=Aim)PlaceMark(Project(deathDot.Pos),Icon.Death);
                foreach(var d in wildlife)if(d.Key=="animal"&&Current(d))PlaceMark(Project(d.Location),Icon.Animal);
                if(north.Length>0)Tag(19,13,"N "+north,Color.white,11);
                Tag(side-29,side-13,miniRange.Value+"m",Color.white,11);
                if(Aim!=null){
                    var delta=Project(Aim.Location)-mid;
                    float factor=Navigation.Edge(delta.x,delta.y,half-9);
                    var p=mid+factor*delta;
                    Vector2 heading=delta.normalized;
                    for(float t=14;t<delta.magnitude*factor-6;t+=7){
                        var q=mid+heading*t;Fill(new Rect(q.x-1.5f,q.y-1.5f,3,3),Gold);
                    }
                    if(factor<1)Arrow(p,Mathf.Atan2(delta.x,-delta.y)*Mathf.Rad2Deg,15,Gold);
                    else PlaceMark(p,Icon.Goal);
                }
                if(On(Feature.Team))foreach(var a in allies)if(a.Obj)PlaceMark(Project(a.Location),Icon.Friend);
                foreach(var d in wildlife)if(d.Key=="risk"&&Current(d))PlaceMark(Project(d.Location),Icon.Risk);
                Arrow(mid,Mathf.Atan2(dir.x,-dir.y)*Mathf.Rad2Deg,20,Color.white);
            }finally{GUI.color=old;GUI.EndGroup();}
        }
    }
}
