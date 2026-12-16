using System;
namespace GreenHellAssistant {
    internal static class Navigation {
        internal struct Cell {
            internal int W,S;
            internal Cell(int w,int s){ W=w; S=s; }
            internal bool Valid=>W>0&&W<100&&S>0&&S<100;
        }
        // The direction of decreasing S is north. Show no compass label until an axis is confirmed.
        internal static string North(Func<float,float,Cell> read,float x,float z){
            var p=read(x,z);
            if(!p.Valid)return "";
            foreach(float r in new[]{128f,384f}){
                foreach(int sign in new[]{1,-1}){
                    var a=read(x,z+sign*r);
                    if(a.Valid&&a.W==p.W&&a.S!=p.S)return (a.S-p.S)*sign<0?"↑":"↓";
                    a=read(x+sign*r,z);
                    if(a.Valid&&a.W==p.W&&a.S!=p.S)return (a.S-p.S)*sign<0?"→":"←";
                }
            }
            return "";
        }
        internal static float Edge(float x,float y,float half){
            float extent=Math.Max(Math.Abs(x),Math.Abs(y));
            return extent<=half?1:half/extent;
        }
        internal static string Turn(float angle){
            double a=Math.Abs(angle);
            if(a>=150)return "↓ 掉头";
            if(a<=6)return "↑ 直行";
            return (angle<0?"← 左转 ":"右转 → ")+Math.Round(a)+"°";
        }
        // Read the game's actual grid. Coordinates identify a cell, not a particular object in it.
        internal static bool Resolve(Func<float,float,Cell> read,float px,float pz,int w,int s,out float x,out float z){
            x=px;z=pz;
            var here=read(px,pz);
            if(!here.Valid||!new Cell(w,s).Valid)return false;
            bool? normal=null;
            for(float r=64;r<=512&&!normal.HasValue;r*=2){
                foreach(float d in new[]{-r,r}){
                    var xSample=read(px+d,pz);
                    if(!xSample.Valid)continue;
                    if(here.W!=xSample.W&&here.S==xSample.S){normal=true;break;}
                    if(here.W==xSample.W&&here.S!=xSample.S){normal=false;break;}
                }
            }
            if(!normal.HasValue)return false;
            bool direct=normal.Value;
            int Grid(Cell c,bool isW)=>!c.Valid?-1:isW?c.W:c.S;
            if(!FindAxis(v=>Grid(read(v,pz),direct),px,direct?w:s,out x))return false;
            float gx=x;
            if(!FindAxis(v=>Grid(read(gx,v),!direct),pz,direct?s:w,out z))return false;
            var final=read(x,z);
            return final.W==w&&final.S==s;
        }
        static bool FindAxis(Func<float,int> sample,float origin,int target,out float center){
            center=origin;
            int at=sample(origin),sign=0;
            if(at<0)return false;
            for(int i=64;i<=512&&sign==0;i*=2) {
                int a=sample(origin+i),b=sample(origin-i);
                if(a>0&&a!=at)sign=Math.Sign(a-at);
                else if(b>0&&b!=at)sign=Math.Sign(at-b);
            }
            if(sign==0)return false;
            // Bracket both edges even if the API clamps or rejects positions outside the world.
            bool Edge(bool upper,out float edge){
                edge=0;
                float lo=0,hi=0;
                bool Left(int n)=>upper?n<=target:n<target;
                int dir=Left(at)?1:-1;
                for(float r=64;r<=8192;r*=2){
                    float p=dir*r;
                    int val=sample(origin+sign*p);
                    if(val<=0||Left(val)!=Left(at)){
                        if(dir>0)hi=p;else lo=p;
                        for(int j=0;j<18;j++){
                            float m=(lo+hi)*.5f;
                            int n=sample(origin+sign*m);
                            if(n<=0?dir<0:Left(n))lo=m;else hi=m;
                        }
                        edge=(lo+hi)*.5f;
                        return true;
                    }
                    if(dir>0)lo=p;else hi=p;
                }
                return false;
            }
            if(!Edge(false,out float left)||!Edge(true,out float right)||right-left<1||right-left>1024)return false;
            center=origin+sign*(left+right)*.5f;
            return sample(center)==target;
        }
    }
}
