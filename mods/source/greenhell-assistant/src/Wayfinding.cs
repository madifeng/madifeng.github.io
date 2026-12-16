using System;
using System.Linq;
using UnityEngine;
namespace GreenHellAssistant {
    public sealed partial class Plugin {
        string gridW="",gridS="",navNote="";
        float arrivalStart=-1f,arrivedUntil=-1;
        Dot arriving;
        Navigation.Cell ReadCell(float x,float z){
            object[] args={new Vector3(x,player.transform.position.y,z),0,0};
            Game.Call(player,"GetGPSCoordinates",args);
            return args[1] is int w&&args[2] is int s?new Navigation.Cell(w,s):default;
        }
        void SelectPoint(Dot pin){
            target=pin;center=pin.Pos;follow=false;
            clipInfo="导航至 "+pin.Name+"  ·  "+Mathf.RoundToInt(Distance(pin))+" m";
        }
        void SetGrid(){
            if(!int.TryParse(gridW,out var w)||!int.TryParse(gridS,out var s)||!new Navigation.Cell(w,s).Valid){
                clipInfo="请输入手表上的两组正整数，例如 45 W、30 S。";return;
            }
            Vector3 pos=player.transform.position;
            var here=ReadCell(pos.x,pos.z);
            object[] watch={0,0};Game.Call(player,"GetGPSCoordinates",watch);
            if(!here.Valid||!Equals(watch[0],here.W)||!Equals(watch[1],here.S)){
                clipInfo="手表坐标接口未匹配，未更改目标。可用左键标点。";return;
            }
            if(!Navigation.Resolve(ReadCell,pos.x,pos.z,w,s,out var x,out var z)){
                clipInfo="未能核对目标格，请检查坐标或直接在图上标点。";return;
            }
            var point=new Vector3(x,pos.y,z);
            string name=w+"W "+s+"S";
            var prior=pins.FirstOrDefault(d=>d.Name==name&&Math.Abs(d.Pos.x-x)<1&&Math.Abs(d.Pos.z-z)<1);
            if(prior!=null)SelectPoint(prior);
            else if(pins.Count>=32){clipInfo="标点数量已达 32 个，先删除一个再试。";return;}
            else { Pin(point,name);SelectPoint(target); }
            clipInfo=name+"   导航至坐标格中心，具体位置有偏差。";
        }
        void RouteRow(){
            if(!On(Feature.Route)){
                if(GUILayout.Button("标点已关闭  ·  开启标点与导航"))Toggle(Feature.Route);
                return;
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("W",GUILayout.Width(21));
            gridW=GUILayout.TextField(gridW,2,GUILayout.Width(56));
            GUILayout.Label("S",GUILayout.Width(21));
            gridS=GUILayout.TextField(gridS,2,GUILayout.Width(56));
            if(GUILayout.Button("坐标导航"))Safe("手表导航",SetGrid);
            if(GUILayout.Button("记为营地")){
                var pos=player.transform.position;
                var home=pins.FirstOrDefault(d=>d.Name.StartsWith("营地")&&Distance(d)<4);
                if(home!=null)clipInfo=home.Name+" 已保存";
                else{
                    var before=target;int total=pins.Count;
                    Pin(pos,"营地 "+(1+pins.Count));
                    target=before;
                    if(pins.Count>total)clipInfo="已保存当前位置。出发后点“返回营地”即可导航。";
                }
            }
            if(GUILayout.Button("返回营地")){
                var home=pins.LastOrDefault(d=>d.Name.StartsWith("营地"));
                if(home!=null)SelectPoint(home);else clipInfo="还没有营地。先点“记为营地”，或切换落点类型后在图上点营地。";
            }
            if(GUILayout.Button("切换标点")){
                if(pins.Count>0)SelectPoint(pins[(pins.IndexOf(target)+1)%pins.Count]);
                else clipInfo="暂无标点，左键点地图添加。";
            }
            GUILayout.EndHorizontal();
        }
        void Travel(){
            var aim=Aim;
            float now=Time.unscaledTime;
            if(aim==null){
                arriving=null;
                if(now<arrivedUntil&&On(Feature.Route))Tag(Screen.width*.5f,35,navNote,Mint,15);
                return;
            }
            if(arriving!=aim){arriving=aim;arrivalStart=-1;}
            if(Distance(aim)<4f){
                if(arrivalStart<0)arrivalStart=now;
                if(now-arrivalStart>=1.5f){
                    navNote="已抵达  "+aim.Name;arrivedUntil=now+2f;
                    target=null;arriving=null;clipInfo=navNote;return;
                }
            }else arrivalStart=-1;
            Tag(Screen.width*.5f,35,Guidance(aim),Gold,16);
        }
    }
}
