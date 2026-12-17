using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace GreenHellAssistant {
    // Local technical observations only. There is no upload or access to game logs or saves.
    internal sealed class SessionRecord {
        readonly Dictionary<string,string> observations=new Dictionary<string,string>();
        readonly string filename=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".txt";
        string written;

        // Accept short game identifiers, never file paths, player names, chat or exception messages.
        internal static string Token(string s){
            if(string.IsNullOrEmpty(s)||s.Length>70)return "unknown";
            foreach(char c in s)
                if(!(c>='a'&&c<='z'||c>='A'&&c<='Z'||c>='0'&&c<='9'||c=='_'||c=='.'||c=='-'))return "unknown";
            return s;
        }
        internal void Capacity(bool shoulder,string kind,int initial,int current,int factor){
            if(current<=initial||factor<=1||observations.Count>=80)return;
            var label=(shoulder?"肩扛 ":"背包 ")+Token(kind)+" ×"+factor;
            observations[label]=initial+" → "+current;
        }
        internal string Format(string mod,string game,string unity,IEnumerable<string> checks,string runtime){
            var text=new StringBuilder();
            text.AppendLine("版本").AppendLine("GreenHell Assistant "+Token(mod)+" · Game "+Token(game)+" · Unity "+Token(unity));
            text.AppendLine("\n接口结论");
            foreach(var line in checks.Distinct())text.AppendLine(line);
            text.AppendLine("\n修复").AppendLine("待结合本次代码变更核对");
            text.AppendLine("\n验证结果").AppendLine("运行时观测。接口已挂接、格位数或伤害调整次数不能证明实际拾取、砍倒或存档成功。");
            foreach(var kv in observations.OrderBy(k=>k.Key,StringComparer.Ordinal))text.AppendLine(kv.Key+"  "+kv.Value);
            text.AppendLine(runtime);
            return text.ToString();
        }
        internal bool Write(string directory,string text){
            var folder=Path.Combine(directory,"Diagnostics");
            var file=Path.Combine(folder,filename);
            if(text==written&&File.Exists(file))return false;
            Directory.CreateDirectory(folder);
            File.WriteAllText(file,text,new UTF8Encoding(true));
            written=text;
            return true;
        }
    }
}
