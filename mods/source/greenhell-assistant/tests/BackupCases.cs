using System;
using System.IO;
using System.Linq;
using GreenHellAssistant;
internal partial class Verify {
    sealed class Remote {
        public byte[] bytes={0,2,8,9};
        public bool partial;
        public int size=-1;
        public int reads;
        public int GetFileSize(string name)=>size==-1?bytes.Length:size;
        public int FileRead(string name,byte[] output,int count){
            reads++;Array.Copy(bytes,output,count);
            return partial?count-1:count;
        }
        public void FileWrite(string name,byte[] data)=>throw new Exception("must not touch original");
        public void FileDelete(string name)=>throw new Exception("must not delete original");
    }
    static void TestBackups(){
        const string slot="SPSlot0.sav";
        var source=new Remote();
        string root=Path.Combine(Path.GetTempPath(),"gha-copy-"+Guid.NewGuid().ToString("N"));
        string sub=Path.Combine(root,"SaveBackups");
        bool Run(string name){
            SaveCopies.Capture(source,name,root,out bool result);
            return result;
        }
        try{
            foreach(var bad in new[]{null,"","SPSlot.sav","SPSlot0.exe","SPSlot-1.sav","../SPSlot0.sav","C:\\MPSlot3.sav","coop/SPSlot1.sav","SPSlot3.xml"})
                Check(!Run(bad),"reject non slot paths");
            source.size=0;Check(!Run(slot),"no empty copy");
            source.size=SaveCopies.MaxFile+1;Check(!Run(slot)&&source.reads==0,"bound memory");
            source.size=-1;source.partial=true;Check(!Run(slot)&&!Directory.Exists(root),"no short read accepted");
            source.partial=false;
            var first=source.bytes.ToArray();
            Check(Run(slot),"write complete backup");
            string firstFile=Directory.GetFiles(sub).Single();
            Check(File.ReadAllBytes(firstFile).SequenceEqual(first)&&source.bytes.SequenceEqual(first),"verify original and backup");
            Check(Run(slot)&&Directory.GetFiles(sub).Length==1,"deduplicate");
            source.bytes=new byte[65543];source.bytes[65542]=127;
            Check(Run(slot)&&Directory.GetFiles(sub).Length==2&&File.ReadAllBytes(firstFile).SequenceEqual(first),"preserve earlier backup");
            Check(Run("MPSlot2.sav")&&Directory.GetFiles(sub).Length==3,"independent slots");
            Check(Directory.GetFiles(sub,"*.part").Length==0,"no pending copy");
            SaveCopies.Capture(new object(),slot,root,out var ok);
            Check(!ok,"unknown storage declined");
            using(var big=new FileStream(Path.Combine(sub,"limit.sav"),FileMode.CreateNew))big.SetLength(SaveCopies.MaxTotal);
            Check(!Run("SPSlot3.sav")&&Directory.GetFiles(sub).Length==4,"no eviction on reaching budget");
        }finally{if(Directory.Exists(root))Directory.Delete(root,true);}
    }
}
