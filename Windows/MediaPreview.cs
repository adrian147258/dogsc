using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace DogSC.Replica {
    public partial class Studio {
        string mixPath,mixKey;
        readonly Dictionary<string,List<BitmapSource>> cutImages=new Dictionary<string,List<BitmapSource>>();
        readonly Dictionary<string,BitmapSource> cutWaves=new Dictionary<string,BitmapSource>();

        void ReleaseMix(){
            if(mixPath==null)return;
            audio.Close();
            try{File.Delete(mixPath);}catch(IOException){}catch(UnauthorizedAccessException){}
            mixKey=mixPath=null;
        }

        // Mix once per audio edit. Camera/zoom/scrubbing changes reuse the file.
        // A canceled background render must not replace a newer project's audio.
        async Task PrepareSound(EditDocument doc,CancellationToken token){
            if(!doc.MixPreview||!doc.HasAudio){
                ReleaseMix();
                if(doc.HasAudio&&(audio.Source==null||audio.Source.LocalPath!=doc.Source))
                    audio.Open(new Uri(doc.Source));
                return;
            }
            string key=EditDocument.Serializer().Serialize(new{doc.Source,doc.Cuts,doc.Lanes,
                doc.SeparateInputs,doc.MicrophoneGain,doc.SystemGain,doc.Duck,doc.Level,doc.Style.Volume});
            if(key==mixKey&&File.Exists(mixPath))return;
            string pending=Path.Combine(Path.GetTempPath(),"dogsc-preview-"+Guid.NewGuid().ToString("N")+".m4a");
            try {
                Status("正在准备预览混音…");
                await Task.Run(()=>StudioRenderer.Export(doc,pending,180,30,(x,s)=>{},token,null,
                    new ExportSettings {AudioOnly=true}),token);
                token.ThrowIfCancellationRequested();
                ReleaseMix();audio.Open(new Uri(pending));
                mixPath=pending;mixKey=key;pending=null;
                Status("预览混音已就绪");
            }finally{
                if(pending!=null&&File.Exists(pending))File.Delete(pending);
            }
        }

        async Task ExtraThumbnails(EditDocument doc,CancellationToken token){
            var sources=doc.Cuts.Where(c=>c.Asset!=null).Select(c=>c.Asset)
                .GroupBy(a=>a.Path).Select(g=>g.First()).ToArray();
            foreach(var a in sources){
                token.ThrowIfCancellationRequested();
                List<BitmapSource> list;
                if(!cutImages.TryGetValue(a.Path,out list))cutImages.Add(a.Path,list=new List<BitmapSource>());
                for(int i=list.Count;i<8;i++){
                    double at=Math.Max(0,Math.Min(a.Duration-1/a.Rate,a.Duration*i/8));
                    var image=await Task.Run(()=>UI.Image(StudioMedia.Frame(a.Path,at,200,token)));
                    token.ThrowIfCancellationRequested();
                    if(doc!=Doc)return;
                    list.Add(image);if(i==0)DrawTimeline();
                }
                if(a.Audio&&!cutWaves.ContainsKey(a.Path)){
                    var wave=await Task.Run(()=>ReadWaveform(new EditDocument{Source=a.Path,Audio=true},token));
                    token.ThrowIfCancellationRequested();
                    if(doc!=Doc)return;
                    if(wave!=null)cutWaves[a.Path]=wave;
                }
                DrawTimeline();
            }
        }
    }
}
