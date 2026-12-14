// A Windows project folder keeps the editable JSON and its media together.
// Save a copy and never rewrite the open document or its source media.
using System;
using System.IO;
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
            if(!Regex.IsMatch(name,@"^(screen|camera|wallpaper)\.[a-zA-Z0-9]{1,10}$"))
                throw new InvalidDataException("工程素材引用无效。");
            return Path.Combine(folder,name);
        }

        public static EditDocument Read(string path,string json){
            var doc=EditDocument.Deserialize(json);
            string folder=Path.GetDirectoryName(Path.GetFullPath(path));
            doc.Source=Resolve(folder,doc.Source);
            if(doc.Camera!=null)doc.Camera.Source=Resolve(folder,doc.Camera.Source);
            if(doc.Style!=null)doc.Style.ImagePath=Resolve(folder,doc.Style.ImagePath);
            doc.Validate();
            return doc;
        }

        public static void Create(EditDocument snapshot,string folder){
            string pending=folder+"."+Guid.NewGuid().ToString("N")+".tmp";
            Directory.CreateDirectory(pending);
            try{
                var copy=snapshot.RenderSnapshot();
                copy.Source=CopyMedia(copy.Source,"screen",pending);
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
                return Regex.IsMatch(name,@"^(screen|camera|wallpaper)\.[a-zA-Z0-9]{1,10}$")?name:file;
            };
            copy.Source=relative(copy.Source);
            copy.Camera.Source=relative(copy.Camera.Source);
            copy.Style.ImagePath=relative(copy.Style.ImagePath);
            copy.Save(path);
        }
    }
}
