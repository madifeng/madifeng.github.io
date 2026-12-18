using System;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Rendering;

namespace GreenHellAssistant {
    public sealed partial class Plugin {
        ConfigEntry<int> visibilityMode;
        bool visibilityBound,lightFrame,changedFog,changedAmbient,changedGain,changedSun;
        float strength,ambient0,reflect0,sunBase,fog0,end0;
        Color color0;
        AmbientMode mode0;
        Camera frameCamera;
        Light sun,fillLight;
        GameObject fillObject;
        string visibilityNote="等待玩家相机";

        void BindVisibility(){
            Camera.onPreCull+=BeforeView;
            Camera.onPostRender+=AfterView;
            visibilityBound=true;
        }
        void UnbindVisibility(){
            Camera.onPreCull-=BeforeView;
            Camera.onPostRender-=AfterView;
            visibilityBound=false;
            RestoreLight();
            if(fillObject)Destroy(fillObject);
        }
        string VisibilityStatus()=>"本机可见度 · "+(!On(Feature.Visibility)?"关闭":!visibilityBound?"相机回调不可用":
            !player||!cam?"等待玩家相机":visibilityNote);
        void PrepareVisibility(){
            if(!cam||!visibilityBound)return;
            bool build=visibilityMode.Value==1;
            float hour=float.NaN;
            bool? night=null;
            if(!build){
                object sky=Game.Read(Game.Instance("MainLevel"),"m_TODSky");
                object h=Game.Read(Game.Read(sky,"Cycle"),"Hour");
                if(h is float f)hour=f;
                else if(h is double d)hour=(float)d;
                if(Game.Read(sky,"IsNight") is bool known)night=known;
            }
            strength=VisibilityRules.Strength(visibilityMode.Value,hour,night);
            if(!build&&strength==0){
                visibilityNote=night==null&&!(hour>=0&&hour<=24)?"未读到昼夜状态，保持原画面":"探索模式 · 白天不补光";
                return;
            }
            if(!fillLight){
                if(fillObject)Destroy(fillObject);
                fillObject=new GameObject("GHA View Fill");
                fillObject.hideFlags=HideFlags.HideAndDontSave;
                fillObject.SetActive(false);
                var light=fillObject.AddComponent<Light>();
                light.enabled=false;
                light.type=LightType.Directional;
                light.shadows=LightShadows.None;
                fillObject.transform.rotation=Quaternion.Euler(56f,32f,0);
                fillObject.SetActive(true);
                fillLight=light;
                visibilityNote="等待主相机绘制";
            }
        }
        // Bracket just the local player camera. No time patches or network calls.
        void BeforeView(Camera current){
            if(!isActiveAndEnabled||!player||!cam||current!=cam||!On(Feature.Master))return;
            bool tune=On(Feature.Color);
            bool enhance=On(Feature.Visibility)&&strength>0&&fillLight;
            if(!tune&&!enhance)return;
            try{
                RestoreLight();
                mode0=RenderSettings.ambientMode;
                ambient0=RenderSettings.ambientIntensity;
                reflect0=RenderSettings.reflectionIntensity;
                color0=RenderSettings.ambientLight;
                sun=RenderSettings.sun;
                sunBase=sun?sun.intensity:0;
                lightFrame=true;frameCamera=current;
                float gain=tune?brightness.Value*.01f:1f;
                float direct=tune?contrast.Value*.01f:1f;
                Color tint=color0;
                if(tune){
                    changedGain=true;
                    RenderSettings.ambientIntensity=ambient0*gain;
                    RenderSettings.reflectionIntensity=reflect0*direct;
                    tint=Color.LerpUnclamped(Color.white*color0.grayscale,color0,saturation.Value*.01f)*gain;
                    if(sun){changedSun=true;sun.intensity=sunBase*gain*direct;}
                }
                if(enhance){
                    bool build=visibilityMode.Value==1;
                    float t=strength;
                    var ambient=build?new Color(.74f,.77f,.8f):new Color(.42f,.36f,.33f);
                    // A lower bound on indirect light keeps corners readable at night.
                    Color lit=new Color(Mathf.Max(tint.r,ambient.r),Mathf.Max(tint.g,ambient.g),Mathf.Max(tint.b,ambient.b));
                    tint=Color.Lerp(tint,lit,t);
                    changedAmbient=true;
                    RenderSettings.ambientMode=AmbientMode.Flat;
                    float key=sun&&sun!=fillLight&&sun.isActiveAndEnabled?sun.intensity:0;
                    fillLight.color=build?new Color(1f,.98f,.93f):new Color(1f,.78f,.55f);
                    fillLight.intensity=VisibilityRules.Fill(build,t,key);
                    fillLight.enabled=fillLight.intensity>0;
                    if(build&&RenderSettings.fog){
                        end0=RenderSettings.fogEndDistance;
                        fog0=RenderSettings.fogDensity;
                        changedFog=true;
                        if(RenderSettings.fogMode==FogMode.Linear)
                            RenderSettings.fogEndDistance=Mathf.Max(end0,Mathf.Min(180f,end0*1.5f));
                        else RenderSettings.fogDensity=fog0*.7f;
                    }
                    visibilityNote=build?"建造模式 · 全天日光补光":"探索模式 · 黄昏补光";
                }
                tint.a=color0.a;
                RenderSettings.ambientLight=tint;
            }catch(Exception e){
                visibilityNote="画面调整失败 · "+e.GetType().Name;
                RestoreLight();
            }
        }
        void AfterView(Camera current){
            if(lightFrame&&frameCamera==current)RestoreLight();
        }
        void RestoreLight(){
            if(!lightFrame)return;
            if(fillLight)fillLight.enabled=false;
            if(changedFog){RenderSettings.fogDensity=fog0;RenderSettings.fogEndDistance=end0;}
            if(changedSun&&sun)sun.intensity=sunBase;
            RenderSettings.ambientLight=color0;
            if(changedAmbient)RenderSettings.ambientMode=mode0;
            if(changedGain){RenderSettings.ambientIntensity=ambient0;RenderSettings.reflectionIntensity=reflect0;}
            changedSun=changedGain=changedAmbient=changedFog=lightFrame=false;
            frameCamera=null;sun=null;
        }
    }
}
