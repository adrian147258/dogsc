// DogSC unofficial Windows port. MIT, Copyright (c) 2026 神烦老狗.
// Only explicitly pinned media is copied. Projects reference immutable assets,
// so removing a favourite must never delete a media file.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DogSC.Replica {
    sealed class MediaLibrary {
        readonly string root;
        static readonly object gate=new object();
        static readonly Regex digest=new Regex(@"\A[0-9a-f]{64}\z");
        public static readonly string[] Video={".mp4",".mov",".mkv",".webm",".avi"};
        static readonly string[] Sound={".wav",".m4a",".aac",".mp3",".ogg",".flac"};
        public MediaLibrary(string path){root=Path.GetFullPath(path);}
        public static bool IsVideo(string path){return Video.Contains(Path.GetExtension(path),StringComparer.OrdinalIgnoreCase);}
        static bool Supported(string path){
            return IsVideo(path)||Sound.Contains(Path.GetExtension(path),StringComparer.OrdinalIgnoreCase);
        }
        string MediaFile(string folder){
            return Directory.EnumerateFiles(folder).FirstOrDefault(Supported);
        }
        public string[] List(){
            if(!Directory.Exists(root))return new string[0];
            return Directory.EnumerateDirectories(root)
                .Where(d=>digest.IsMatch(Path.GetFileName(d))&&File.Exists(Path.Combine(d,"pinned")))
                .Select(MediaFile).Where(f=>f!=null).OrderBy(Path.GetFileName,StringComparer.CurrentCultureIgnoreCase).ToArray();
        }
        public string Pin(string source){
            if(!Supported(source))throw new InvalidDataException("请选择支持的音频或视频素材。");
            Directory.CreateDirectory(root);
            string pending=Path.Combine(root,Guid.NewGuid().ToString("N")+".pending");
            try{
                string hash;
                using(var input=File.OpenRead(source))
                using(var output=new FileStream(pending,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var sha=SHA256.Create()){
                    byte[] block=new byte[256*1024];int count;
                    while((count=input.Read(block,0,block.Length))!=0){
                        sha.TransformBlock(block,0,count,null,0);
                        output.Write(block,0,count);
                    }
                    sha.TransformFinalBlock(block,0,0);
                    hash=BitConverter.ToString(sha.Hash).Replace("-","").ToLowerInvariant();
                }
                lock(gate){
                    string folder=Path.Combine(root,hash);
                    Directory.CreateDirectory(folder);
                    var path=MediaFile(folder);
                    if(path==null){
                        path=Path.Combine(folder,Path.GetFileName(source));
                        File.Move(pending,path);
                    }
                    File.WriteAllText(Path.Combine(folder,"pinned"),"1",Encoding.ASCII);
                    return path;
                }
            }finally{if(File.Exists(pending))File.Delete(pending);}
        }
        public void Unpin(string path){
            lock(gate){
                string file=Path.GetFullPath(path);
                if(!List().Contains(file,StringComparer.OrdinalIgnoreCase))return;
                File.Delete(Path.Combine(Path.GetDirectoryName(file),"pinned"));
            }
        }
    }
}
