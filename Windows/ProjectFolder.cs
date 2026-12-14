// A Windows project folder keeps the editable JSON and its media together.
// Save a copy and never rewrite the open document or its source media.
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DogSC.Replica {
    static class ProjectFolder {
        static string CopyMedia(string source,string stem,string folder){
            if(string.IsNullOrEmpty(source))return null;
            string extension=Path.GetExtension(source);
            if(!Regex.IsMatch(extension,@"^\.[a-zA-Z0-9]{1,10}$"))extension=".media";
            string name=stem+extension;
            File.Copy(source,Path.Combine(folder,name),false);
            return name;
        }

        static string Resolve(string folder,string name){
            if(string.IsNullOrEmpty(name)||Path.IsPathRooted(name))return name;
            if(!Regex.IsMatch(name,@"^(screen|camera|wallpaper|asset[0-9]+)\.[a-zA-Z0-9]{1,10}$"))
                throw new InvalidDataException("工程素材引用无效。");
            return Path.Combine(folder,name);
        }

        static IEnumerable<ClipAsset> Assets(EditDocument doc){
            return doc.Cuts.Where(c=>c.Asset!=null).Select(c=>c.Asset)
                .Concat(doc.Lanes.Select(l=>l.Asset)).Distinct();
        }

        public static EditDocument Read(string path,string json){
            var doc=EditDocument.Deserialize(json);
            string folder=Path.GetDirectoryName(Path.GetFullPath(path));
            doc.Source=Resolve(folder,doc.Source);
            if(doc.Camera!=null)doc.Camera.Source=Resolve(folder,doc.Camera.Source);
            if(doc.Style!=null)doc.Style.ImagePath=Resolve(folder,doc.Style.ImagePath);
            foreach(var asset in Assets(doc))asset.Path=Resolve(folder,asset.Path);
            doc.Validate();
            return doc;
        }

        public static void Create(EditDocument snapshot,string folder){
            string pending=folder+"."+Guid.NewGuid().ToString("N")+".tmp";
            Directory.CreateDirectory(pending);
            try{
                var copy=snapshot.RenderSnapshot();
                var original=copy.Source;
                copy.Source=CopyMedia(original,"screen",pending);
                var mapped=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                mapped[original]=copy.Source;
                foreach(var asset in Assets(copy)){
                    string relative;
                    if(!mapped.TryGetValue(asset.Path,out relative)){
                        relative=CopyMedia(asset.Path,"asset"+mapped.Count,pending);
                        mapped[asset.Path]=relative;
                    }
                    asset.Path=relative;
                }
                copy.Camera.Source=CopyMedia(copy.Camera.Source,"camera",pending);
                copy.Style.ImagePath=copy.Style.Background=="image"?CopyMedia(copy.Style.ImagePath,"wallpaper",pending):"";
                string path=Path.Combine(pending,"project.dogscwin");
                copy.Save(path);
                Read(path,File.ReadAllText(path));
                Directory.Move(pending,folder);
            }finally{
                if(Directory.Exists(pending))Directory.Delete(pending,true);
            }
        }

        // Keep adjacent assets relative when saving a moved portable project.
        public static void Save(EditDocument doc,string path){
            var copy=doc.RenderSnapshot();
            string folder=Path.GetDirectoryName(Path.GetFullPath(path));
            Func<string,string> relative=file=>{
                if(string.IsNullOrEmpty(file)||!string.Equals(Path.GetDirectoryName(file),folder,StringComparison.OrdinalIgnoreCase))
                    return file;
                string name=Path.GetFileName(file);
                return Regex.IsMatch(name,@"^(screen|camera|wallpaper|asset[0-9]+)\.[a-zA-Z0-9]{1,10}$")?name:file;
            };
            foreach(var asset in Assets(copy))asset.Path=relative(asset.Path);
            copy.Source=relative(copy.Source);
            copy.Camera.Source=relative(copy.Camera.Source);
            copy.Style.ImagePath=relative(copy.Style.ImagePath);
            copy.Save(path);
        }
    }
}
