using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace GreenHellAssistant {
    public sealed partial class Plugin {
        ConfigEntry<bool> saveCopies;
        int readHooks,writeHooks;
        string backupStatus="未检测到可备份的旧档";
        bool copying;
        void RegisterSaveGuard(){
            var api=Game.T("SaveGame");
            if(api==null){checks.Add("SaveGame 未识别 · 未启用存档备份接口");return;}
            const BindingFlags flags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
            foreach(var method in api.GetMethods(flags)){
                var args=method.GetParameters();
                if(method.ContainsGenericParameters||method.ReturnType!=typeof(void)||args.Length==0||
                   args[0].ParameterType!=typeof(string))continue;
                bool write=method.Name=="Save"||method.Name=="SaveCoop";
                bool read=method.Name=="FullLoad"||method.Name=="PlayerLoad"||method.Name=="LoadPlayer"||method.Name=="Load";
                if(!write&&!read)continue;
                if(args.Length!=1&&!(method.Name=="Load"&&args.Length==2&&args[1].ParameterType.Name=="GameMode"))continue;
                try{
                    var prefix=typeof(Plugin).GetMethod(write?nameof(ObserveSaveStart):nameof(ObserveLoadStart),flags);
                    harmony.Patch(method,prefix:new HarmonyMethod(prefix));
                    if(write)writeHooks++;else readHooks++;
                }catch(Exception){checks.Add("SaveGame."+method.Name+" 未挂接");}
            }
            checks.Add("旧档备份入口 · 读 "+readHooks+" · 写 "+writeHooks);
        }
        // Void prefixes cannot cancel the game's operation or replace its arguments.
        static void ObserveSaveStart(string __0)=>ObserveSlot(__0,true);
        static void ObserveLoadStart(string __0)=>ObserveSlot(__0,false);
        static void ObserveSlot(string name,bool write){
            var p=Active;
            if(p==null||p.copying)return;
            p.copying=true;
            try{
                if(p.saveCopies!=null&&p.saveCopies.Value){
                    p.backupStatus="未备份 · 读取中";
                    bool ok=false;
                    try{
                        var storage=Game.Read(Game.Read(Game.T("GreenHellGame"),"Instance"),"m_RemoteStorage");
                        p.backupStatus=SaveCopies.Capture(storage,name,p.dir,out ok);
                    }catch(Exception){p.backupStatus="未备份 · 读取或写入副本失败";}
                    if(!ok)p.Flash(p.backupStatus+"，请保留独立备份");
                }
                if(write&&(p.loadAlerts>0||p.ExtendedInUse()))
                    p.Flash("存在扩展格或读档风险 · 请勿覆盖原档");
            }catch(Exception){p.backupStatus="保护检查失败，请保留独立备份";}
            finally{p.copying=false;}
        }
        string BackupReport(){
            if(saveCopies==null||!saveCopies.Value)return "本地旧档备份已关闭";
            return "备份入口 · 读 "+readHooks+" / 写 "+writeHooks+" · 最近一次检查 · "+backupStatus;
        }
    }
}
