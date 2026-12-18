using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
namespace GreenHellAssistant
{
    public sealed partial class Plugin
    {
        readonly List<Dot> pins=new List<Dot>();
        Dot deathDot,target;
        Texture2D mapImage;
        float span=500f;
        Vector3 center;
        bool follow=true;
        int paint,kind;
        readonly string[] pinTitles={"目的地","营地","水源","物资","地标","事件","洞穴"};
        readonly string[] layers={"所选物资","全部物资","隐藏物资"};
        float xmin,xmax,zmin,zmax;
        string pinFile=>Path.Combine(dir,"pins.txt");
        string clipInfo="";
        void SavePins(){
            Safe("本地标点",()=>{
                Directory.CreateDirectory(dir);
                var data=pins.Select(p=>Rules.Code(p.Pos.x,p.Pos.z)+"|"+p.Name).ToList();
                if(deathDot!=null)data.Add(Rules.Code(deathDot.Pos.x,deathDot.Pos.z)+"|上次死亡");
                File.WriteAllLines(pinFile,data.ToArray());
            });
        }
        void LoadLocal(){
            if(File.Exists(pinFile)){
                foreach(var row in File.ReadLines(pinFile).Take(33)){
                    int end=row.LastIndexOf('|');
                    if(end<1||!Rules.Decode(row.Substring(0,end),out float x,out float z))continue;
                    string name=Text(row.Substring(end+1));if(name.Length>32)continue;
                    var dot=new Dot(new Vector3(x,0,z),name);
                    if(name=="上次死亡")deathDot=dot;else pins.Add(dot);
                }
            }
            string cfg=Path.Combine(dir,"map-bounds.txt"),img=Path.Combine(dir,"map.png");
            if(!File.Exists(cfg)||!File.Exists(img)||new FileInfo(img).Length>12582912)return;
            var bounds=File.ReadAllText(cfg).Trim().Split(',');
            if(bounds.Length!=4)return;
            float[] v=bounds.Select(a=>float.Parse(a,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            if(!(v[0]<v[1]&&v[2]<v[3]))return;
            xmin=v[0];xmax=v[1];zmin=v[2];zmax=v[3];
            var tex=new Texture2D(2,2);
            if(tex.LoadImage(File.ReadAllBytes(img)))mapImage=tex;else Destroy(tex);
        }
        Dot Aim=>On(Feature.Route)&&target!=null&&(target!=deathDot||On(Feature.Death))?target:null;
        void Pin(Vector3 pos,string label){
            if(pins.Count>=32){clipInfo="最多保留 32 个标点，请先删除一个。";return;}
            target=new Dot(pos,label);pins.Add(target);SavePins();clipInfo=label+" 已设为目的地";
        }
        float Distance(Dot d){
            Vector3 r=d.Location-player.transform.position;
            return Mathf.Sqrt(r.x*r.x+r.z*r.z);
        }
        string Guidance(Dot d){
            var off=d.Location-player.transform.position;off.y=0;
            var front=cam.transform.forward;front.y=0;
            float angle=Vector3.SignedAngle(front,off,Vector3.up);
            string turn=off.magnitude<4?"已抵达":Navigation.Turn(angle);
            return d.Name+"  "+Mathf.RoundToInt(off.magnitude)+" m     "+turn;
        }
        static void Fill(Rect r,Color col){
            Color saved=GUI.color;GUI.color=col;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=saved;
        }
        static readonly Color Mint=new Color(.80f,1,.51f),Gold=new Color(1,.83f,.37f),Sky=new Color(.52f,.87f,1),Shade=new Color(.025f,.076f,.065f,.87f);
        static GUIStyle caption;
        static void Tag(float x,float y,string text,Color ink,int size=14){
            if(caption==null)caption=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,richText=false};
            caption.fontSize=size;caption.normal.textColor=ink;
            Vector2 s=caption.CalcSize(new GUIContent(text));var r=new Rect(x-s.x/2-6,y-s.y/2-3,s.x+12,s.y+6);
            Fill(r,Shade);GUI.Label(r,text,caption);
        }
        void Overlay(){
            if(dead||bagOpen||Game.Call(player,"IsLookingAtMap") is true)return;
            // Keep the mini-map readable when labels near the corner overlap it.
            Travel();
            SmallHud();
            try{
            if(On(Feature.Team))foreach(var ally in allies){
                if(!ally.Obj)continue;var v=cam.WorldToViewportPoint(ally.Location+Vector3.up*1.9f);
                float side=v.z<0?1-v.x:v.x;
                string arrow=v.z<0?"身后 ":v.x<0?"← ":v.x>1?"→ ":"";
                Tag(Mathf.Clamp(side*Screen.width,100,Screen.width-100),v.z<0?Screen.height*.85f:Mathf.Clamp((1-v.y)*Screen.height,90,Screen.height-72),arrow+ally.Name+" · "+Mathf.RoundToInt(Distance(ally))+" m",Sky);
            }
            if(!On(Feature.Find)||selected.Count==0)return;
            var occupied=new List<Rect>();
            foreach(var h in vision){
                if(!h.Obj||!h.Obj.gameObject.activeInHierarchy||Game.Stored(h.Obj)||!selected.Contains(h.Key))continue;
                Vector3 pos=h.Location+Vector3.up*.1f;
                Vector3 view=cam.WorldToViewportPoint(pos);
                float d=Vector3.Distance(pos,cam.transform.position);
                if(!Rules.InView(view.x,view.y,view.z,d,radius.Value,true))continue;
                Vector3 eye=cam.transform.position;
                if(Physics.Raycast(eye,(pos-eye).normalized,out RaycastHit hit,Mathf.Max(.01f,d-.12f),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.transform&&!hit.transform.IsChildOf(h.Obj.transform)&&!h.Obj.transform.IsChildOf(hit.transform))continue;
                float px=view.x*Screen.width,py=(1-view.y)*Screen.height;
                Rect box=new Rect(px-72,py-36,144,36);
                Fill(new Rect(px-3,py-3,6,6),Mint);
                if(occupied.Any(a=>a.Overlaps(box)))continue;
                occupied.Add(box);Tag(px,py-21,h.Name+" · "+d.ToString("0.0")+" m",Mint);
                if(occupied.Count>=14)break;
            }
            }finally{Safe("小地图",MiniMap);}
        }
        void Atlas(){
            if(!player){GUILayout.Label("进入游戏存档后可使用地图。");return;}
            RouteRow();
            if(follow)center=player.transform.position;
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("－",GUILayout.Width(48)))span=Mathf.Min(span*1.6f,6000);
            if(GUILayout.Button("＋",GUILayout.Width(48)))span=Mathf.Max(span/1.6f,40);
            if(GUILayout.Button("居中"))follow=true;
            if(On(Feature.MapItems)){if(GUILayout.Button(layers[paint])){paint=(paint+1)%3;nextScan=0;}}
            if(On(Feature.Route)&&GUILayout.Button("落点 · "+pinTitles[kind]))kind=(kind+1)%pinTitles.Length;
            if(GUILayout.Button("攻略点"))Panel(9);
            if(GUILayout.Button("图层"))Panel(8);
            if(GUILayout.Button("攻略地图"))page=5;
            GUILayout.EndHorizontal();
            Rect r=GUILayoutUtility.GetRect(50f,6000f,150f,6000f,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
            if(r.width<5||r.height<5)r=new Rect(0,0,650,340);
            float unit=r.width/span;
            Vector2 Project(Vector3 p)=>new Vector2(r.width*.5f+(p.x-center.x)*unit,r.height*.5f-(p.z-center.z)*unit);
            Vector3 World(Vector2 p)=>center+new Vector3((p.x-r.width*.5f)/unit,0,(r.height*.5f-p.y)/unit);
            var ev=Event.current;Vector2 mouse=ev.mousePosition-r.position;
            if(r.Contains(ev.mousePosition)){
                if(ev.type==EventType.ScrollWheel){span=Mathf.Clamp(span*(ev.delta.y>0?1.18f:.85f),40,6000);ev.Use();}
                else if(ev.type==EventType.MouseDrag&&ev.button==1){follow=false;center+=new Vector3(-ev.delta.x/unit,0,ev.delta.y/unit);ev.Use();}
                else if(ev.type==EventType.MouseDown&&ev.button==0&&On(Feature.Route)){
                    var previous=pins.Concat(sites).Where(d=>(mouse-Project(d.Pos)).sqrMagnitude<155).OrderBy(d=>(mouse-Project(d.Pos)).sqrMagnitude).FirstOrDefault();
                    if(previous!=null)target=previous;
                    else if(deathDot!=null&&On(Feature.Death)&&(mouse-Project(deathDot.Pos)).sqrMagnitude<155)target=deathDot;
                    else Pin(World(mouse),pinTitles[kind]+" "+(pins.Count+1));
                    ev.Use();
                }
            }
            string guideText=GuideDetails(Aim);
            GUI.BeginGroup(r);
            try{
                Rect bounds=new Rect(0,0,r.width,r.height);
                Fill(bounds,new Color(.09f,.18f,.14f));
                if(mapImage){Vector2 pos=Project(new Vector3(xmin,0,zmax));GUI.DrawTexture(new Rect(pos.x,pos.y,(xmax-xmin)*unit,(zmax-zmin)*unit),mapImage);}
                else DrawTerrain(Project,unit,bounds);
                float grid=span>=2000?500:span>=500?100:span>=150?25:10;
                for(float x=Project(Vector3.zero).x%(unit*grid);x<r.width;x+=unit*grid)Fill(new Rect(x,0,1,r.height),new Color(1,1,1,.15f));
                for(float y=Project(Vector3.zero).y%(unit*grid);y<r.height;y+=unit*grid)Fill(new Rect(0,y,r.width,1),new Color(1,1,1,.15f));
                Dot hover=null;float best=130;
                void Point(Dot dot,Color c,float size,bool label,Icon? icon=null){
                    Vector2 p=Project(dot.Location);if(!bounds.Contains(p))return;
                    if(icon.HasValue)DrawMark(p,icon.Value,1.12f);
                    else {
                    Fill(new Rect(p.x-size/2-1,p.y-size/2-1,size+2,size+2),Shade);
                    Fill(new Rect(p.x-size/2,p.y-size/2,size,size),c);}
                    float d=(p-mouse).sqrMagnitude;if(d<best){best=d;hover=dot;}
                    if(label)Tag(p.x,p.y-19,dot.Name,c,13);
                }
                if(On(Feature.MapItems)&&paint!=2){
                    if(On(Feature.History))foreach(var h in memory)
                        if((paint==1||selected.Contains(h.Key))&&(!h.Obj||!seenItems.Contains(h.Obj.GetInstanceID())))Point(new Dot(h.Pos,"曾发现 · "+h.Name),Color.gray,4,false);
                    foreach(var h in hits)if((paint==1||selected.Contains(h.Key))&&h.Obj&&!Game.Stored(h.Obj))
                        Point(h,selected.Contains(h.Key)?Mint:new Color(.86f,.9f,.78f),selected.Contains(h.Key)?7:4,false);
                }
                foreach(var d in sites)if(d!=Aim)Point(d,InkColor(TypeOf(d)),0,false,TypeOf(d));
                if(On(Feature.Route))foreach(var d in pins)if(d!=Aim)Point(d,InkColor(TypeOf(d)),0,true,TypeOf(d));
                if(deathDot!=null&&On(Feature.Death)&&deathDot!=Aim)Point(deathDot,InkColor(Icon.Death),0,true,Icon.Death);
                if(Aim!=null)Point(Aim,Gold,0,true,Icon.Goal);
                foreach(var d in wildlife)if(Current(d))Point(d,InkColor(TypeOf(d)),0,false,TypeOf(d));
                if(On(Feature.Team))foreach(var d in allies)if(d.Obj)Point(d,InkColor(Icon.Friend),0,true,Icon.Friend);
                if(On(Feature.Position)){
                    Vector3 dir=cam?cam.transform.forward:player.transform.forward;
                    var q=Project(player.transform.position);
                    if(bounds.Contains(q))Arrow(q,Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,22,Color.white);
                }
                Tag(85,18,(north.Length>0?"北 "+north+"   ":"")+"每格 "+grid+" m",Color.white,12);
                if(hover!=null&&mapped.ContainsKey(hover))guideText=GuideDetails(hover);
                if(hover!=null)Tag(Mathf.Clamp(mouse.x,90,r.width-90),Mathf.Clamp(mouse.y+30,16,r.height-16),hover.Name+" · "+(int)Distance(hover)+" m",Gold);
            }finally{GUI.EndGroup();}
            if(guideText.Length>0)GUILayout.Label(guideText,Wrap);
            else GUILayout.Label((On(Feature.Position)?(gps.Length>0?gps:"X "+(int)player.transform.position.x+"  Z "+(int)player.transform.position.z)+"   ":"")+"左键标记或选点 · 右键拖动 · 滚轮缩放   绿为所选，灰为历史，物资仅限已加载区域");
            GUILayout.BeginHorizontal();
            if(Aim!=null&&GUILayout.Button("取消跟踪"))target=null;
            if(Aim!=null&&!sites.Contains(Aim)&&GUILayout.Button("删除选中")){if(target==deathDot)deathDot=null;else pins.Remove(target);target=null;SavePins();}
            if(On(Feature.Share)&&On(Feature.Route)){
                if(GUILayout.Button("复制标点码")){Vector3 v=Aim?.Pos??player.transform.position;GUIUtility.systemCopyBuffer=Rules.Code(v.x,v.z);clipInfo="已复制"+(Aim==null?"当前位置":"目标位置")+"，发给同一地图的队友即可。";}
                if(GUILayout.Button("导入队友标点")){
                    if(Rules.Decode(GUIUtility.systemCopyBuffer,out float x,out float z)){
                        var point=new Vector3(x,0,z);Pin(point,"队友标点");center=point;follow=false;
                    }else clipInfo="坐标码无效，请复制完整的 GHA1 标点码。";
                }
            }
            GUILayout.EndHorizontal();
            if(clipInfo.Length>0)GUILayout.Label(clipInfo,Wrap);
        }
        readonly Dictionary<int,Texture2D> terrains=new Dictionary<int,Texture2D>();
        void DrawTerrain(Func<Vector3,Vector2> project,float scale,Rect visible){
            if(Event.current.type!=EventType.Repaint)return;
            if(Time.unscaledTime>=nextTiles){localTiles=Terrain.activeTerrains;nextTiles=Time.unscaledTime+2;}
            bool made=false;
            foreach(Terrain t in localTiles){
                if(t==null||!t.terrainData)continue;
                var data=t.terrainData;var size=data.size;var p=t.transform.position;
                var pos=project(p+Vector3.forward*size.z);
                var rect=new Rect(pos.x,pos.y,size.x*scale,size.z*scale);
                if(!visible.Overlaps(rect))continue;
                if(!terrains.TryGetValue(data.GetInstanceID(),out Texture2D tex)){
                    if(made)continue;
                    made=true;
                    if(terrains.Count>=48){
                        var first=terrains.Keys.First();Destroy(terrains[first]);terrains.Remove(first);
                    }
                    tex=new Texture2D(96,96,TextureFormat.RGB24,false);Color[] pix=new Color[96*96];
                    for(int j=0;j<96;j++)for(int i=0;i<96;i++){
                        float h=data.GetInterpolatedHeight(i/95f,j/95f)+p.y;
                        float l=Mathf.InverseLerp(-20,110,h)*.55f+.2f+.075f*Mathf.Sin(h*.62f);
                        pix[j*96+i]=new Color(.08f+.42f*l,.16f+.45f*l,.11f+.25f*l);
                    }
                    tex.SetPixels(pix);tex.Apply(false,true);terrains.Add(data.GetInstanceID(),tex);
                }
                GUI.DrawTexture(rect,tex);
            }
        }
    }
}
