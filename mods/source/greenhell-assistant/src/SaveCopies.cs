using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace GreenHellAssistant {
    // Read-only access to the game's existing slot. We never write back, delete saves,
    // decode their content or generate replacements. Only publish a verified local copy.
    internal static class SaveCopies {
        internal const int MaxFile=64*1024*1024;
        internal const long MaxTotal=512L*1024*1024;
        internal static bool Recognized(string slot){
            if(string.IsNullOrEmpty(slot)||slot.Length<11||slot.Length>14||
               !(slot.StartsWith("SPSlot",StringComparison.OrdinalIgnoreCase)||
                 slot.StartsWith("MPSlot",StringComparison.OrdinalIgnoreCase))||
               !slot.EndsWith(".sav",StringComparison.OrdinalIgnoreCase))return false;
            for(int i=6;i<slot.Length-4;i++)if(slot[i]<'0'||slot[i]>'9')return false;
            return true;
        }
        static bool Same(string path,byte[] expected){
            using(var file=File.OpenRead(path)){
                if(file.Length!=expected.Length)return false;
                var block=new byte[65536];
                int pos=0,n;
                while((n=file.Read(block,0,block.Length))>0){
                    if(pos+n>expected.Length)return false;
                    for(int i=0;i<n;i++)if(block[i]!=expected[pos+i])return false;
                    pos+=n;
                }
                return pos==expected.Length;
            }
        }
        internal static string Capture(object storage,string name,string root,out bool verified){
            verified=false;
            if(!Recognized(name))return "未备份 · 未识别的存档名";
            if(storage==null||string.IsNullOrEmpty(root))return "未备份 · 存储接口未就绪";
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
            var size=storage.GetType().GetMethod("GetFileSize",flags,null,new[]{typeof(string)},null);
            var read=storage.GetType().GetMethod("FileRead",flags,null,new[]{typeof(string),typeof(byte[]),typeof(int)},null);
            if(size?.ReturnType!=typeof(int)||read?.ReturnType!=typeof(int))return "未备份 · 存储接口未匹配";
            object[] args={name};
            int length=(int)size.Invoke(storage,args);
            if(length<=0)return "未备份 · 空槽或无法读取旧档";
            if(length>MaxFile)return "未备份 · 单档超过 64 MiB";
            var data=new byte[length];
            if((int)read.Invoke(storage,new object[]{name,data,length})!=length||
               (int)size.Invoke(storage,args)!=length)return "未备份 · 未完整读取旧档";
            string fingerprint;
            using(var hash=SHA256.Create())
                fingerprint=BitConverter.ToString(hash.ComputeHash(data),0,12).Replace("-","");
            var folder=Path.Combine(root,"SaveBackups");
            Directory.CreateDirectory(folder);
            if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)return "未备份 · 目录为链接";
            string prefix=Path.GetFileNameWithoutExtension(name)+"-";
            string suffix="-"+fingerprint+".sav";
            long total=0;
            foreach(var entry in new DirectoryInfo(folder).GetFiles("*.sav")){
                if((entry.Attributes&FileAttributes.ReparsePoint)!=0)continue;
                total+=entry.Length;
                if(entry.Name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)&&entry.Name.EndsWith(suffix,StringComparison.Ordinal)
                   &&Same(entry.FullName,data)){
                    verified=true;return "旧档已有相同备份，已核对";
                }
            }
            if(total+length>MaxTotal)return "未备份 · 请先移出旧备份，目录上限 512 MiB";
            string final=Path.Combine(folder,prefix+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff",System.Globalization.CultureInfo.InvariantCulture)+suffix);
            string temp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".part");
            bool created=false;
            try{
                using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    created=true;
                    output.Write(data,0,data.Length);
                }
                if(!Same(temp,data))return "未备份 · 副本校验失败";
                File.Move(temp,final);
                created=false;verified=true;
                return "旧档已备份并逐字节核对";
            }finally{
                if(created)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}
