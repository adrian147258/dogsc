// DogSC Windows, MIT. See RecorderCore/TimelineFreezeFrame.swift,
// MediaTimeline.swift and VideoAudioAttachment.swift.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DogSC.Windows;

namespace DogSC.Replica {
    // Missing Asset means the original recording. This also reads v2 projects
    // without rewriting or duplicating their pointer, marker and camera data.
    public sealed class ClipAsset {
        public string Path;
        public double Duration, Rate;
        public bool Audio;
        public int Width, Height;
        internal ClipAsset Copy(){return (ClipAsset)MemberwiseClone();}
        public static ClipAsset From(EditDocument d) {
            return new ClipAsset { Path=d.Source,Duration=d.Duration,Rate=d.FrameRate,
                Audio=d.Audio,Width=d.Width,Height=d.Height };
        }
        public static ClipAsset AudioFile(string path){
            using(var p=Media.Start("ffprobe","-v error -select_streams a:0 -show_entries stream=codec_type:format=duration -of default=nw=1:nk=1 "+Media.Q(path),true)){
                var errors=p.StandardError.ReadToEndAsync();
                var lines=p.StandardOutput.ReadToEnd().Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
                p.WaitForExit();
                double seconds;
                if(p.ExitCode!=0||lines.Length!=2||lines[0]!="audio"||
                   !double.TryParse(lines[1],NumberStyles.Float,CultureInfo.InvariantCulture,out seconds))
                    throw new InvalidDataException("无法读取音轨或时长。"+errors.Result);
                var result=new ClipAsset {Path=System.IO.Path.GetFullPath(path),Audio=true,Duration=seconds};
                result.Validate(false);return result;
            }
        }
        internal void Validate(bool video){
            if(!System.IO.Path.IsPathRooted(Path)||!File.Exists(Path)||!EditDocument.Finite(Duration)||Duration<=0||
                (video&&(Width<2||Height<2||Width>16384||Height>16384||(long)Width*Height>67108864||
                !EditDocument.Finite(Rate)||Rate<=0||Rate>240))||(!video&&!Audio))
                throw new InvalidDataException("附加素材缺失或媒体信息无效。请检查素材路径和时长。");
        }
    }

    public sealed class Cut {
        public ClipAsset Asset;
        public double Start, End, Speed=1, Hold, Gain=1;
        public bool Muted;
        public double Length {get{return Hold>0?Hold:(End-Start)/Speed;}}
        internal double At(double local) {return Start+(Hold>0?0:EditDocument.Clamp(local,0,Length)*Speed);}
        internal Cut Copy() {
            var copy=(Cut)MemberwiseClone();
            if(Asset!=null)copy.Asset=Asset.Copy();
            return copy;
        }
    }

    // Independent lanes are anchored to output time. Their media range is
    // retained when the main timeline shrinks so it can be extended again.
    public sealed class MediaLane {
        public ClipAsset Asset;
        public bool Video, Muted, Voice, Hidden;
        public double Start, In, End, Speed=1, Gain=1, Hold;
        public double X=.75,Y=.75,Size=.35,Zoom=1,Opacity=1,Radius=.1,Fade;
        public string Mask="原始";
        public double Length {get{return Hold>0?Hold:(End-In)/Speed;}}
        public double At(double time){return In+(Hold>0?0:(time-Start)*Speed);}
        internal MediaLane Copy(){var x=(MediaLane)MemberwiseClone();x.Asset=Asset.Copy();return x;}
        internal void Validate(){
            if(Asset==null)throw new InvalidDataException("缺少轨道素材。");
            Asset.Validate(Video);
            if(new[]{Start,In,End,Speed,Gain,X,Y,Size,Zoom,Opacity,Radius,Fade,Hold}.Any(v=>!EditDocument.Finite(v))||
                Start<0||In<0||End>Asset.Duration+.001||End<=In||Speed<.5||Speed>2||Gain<0||Gain>2||
                X<0||X>1||Y<0||Y>1||Size<.05||Size>1||Zoom<1||Zoom>4||Opacity<0||Opacity>1||Radius<0||Radius>.5||
                Fade<0||Fade>5||Hold<0||Hold>3600||(Hold>0&&!Video))
                throw new InvalidDataException("请检查轨道位置、范围或音量。");
        }
    }

    public partial class EditDocument {
        public List<MediaLane> Lanes=new List<MediaLane>();
        public bool SeparateInputs, Duck, Level;
        public double MicrophoneGain=.5, SystemGain=.5;
        public bool HasAudio {get{return Cuts.Any(c=>c.Asset==null?Audio:c.Asset.Audio) ||
            Lanes.Any(l=>l.Asset.Audio&&l.Start<Length);}}
        public bool MultiSource {get{return Cuts.Any(c=>c.Asset!=null||c.Hold>0);}}
        public bool MixPreview {get{return MultiSource||Lanes.Count>0||SeparateInputs||Level||
            Cuts.Any(c=>c.Muted||c.Gain!=1);}}
        public ClipAsset AssetOf(Cut c){return c.Asset??ClipAsset.From(this);}
        void ValidateTimeline(){
            if(Lanes==null)Lanes=new List<MediaLane>();
            foreach(var c in Cuts){
                if(c==null)throw new InvalidDataException("片段为空。");
                if(c.Asset!=null)c.Asset.Validate(true);
                if(new[]{c.Start,c.End,c.Speed,c.Hold,c.Gain}.Any(n=>!Finite(n))||
                   c.Start<0||c.End>AssetOf(c).Duration+(c.Asset==null?.1:.001)||c.End<=c.Start||
                   c.Speed<.5||c.Speed>2||c.Gain<0||c.Gain>2||c.Hold<0||c.Hold>3600)
                    throw new InvalidDataException("片段时间、速度或音量无效。");
            }
            foreach(var lane in Lanes)lane.Validate();
            if(new[]{MicrophoneGain,SystemGain}.Any(g=>!Finite(g)||g<0||g>2))
                throw new InvalidDataException("录制音量无效。");
        }
        public int SplitAt(double time){
            int i;
            double source=SourceTime(time,out i);
            var a=Cuts[i];double local=time-Cuts.Take(i).Sum(c=>c.Length);
            if(local<.002||a.Length-local<.002)return -1;
            var b=a.Copy();
            if(a.Hold>0){b.Hold-=local;a.Hold=local;}
            else {a.End=source;b.Start=source;}
            Cuts.Insert(i+1,b);return i;
        }
        public int InsertAt(double time,IList<Cut> additions) {
            int i;time=Clamp(time,0,Length);
            SourceTime(time,out i);
            double local=time-Cuts.Take(i).Sum(c=>c.Length);
            if(local>.001&&(local>=Cuts[i].Length-.002||SplitAt(time)>=0))i++;
            Cuts.InsertRange(i,additions);
            GenerateZooms();return i;
        }
        public int FreezeAt(double time,double seconds) {
            int i;double sample=SourceTime(time,out i);var c=Cuts[i].Copy();
            var a=AssetOf(c);
            c.Start=Clamp(sample,0,Math.Max(0,a.Duration-1/a.Rate));
            c.End=Math.Min(a.Duration,c.Start+1/a.Rate);
            c.Hold=Clamp(seconds,.05,3600);c.Speed=1;
            return InsertAt(time,new[]{c});
        }
        public MediaLane Detach(int i) {
            var c=Cuts[i];
            if(c.Hold>0||c.Muted||!AssetOf(c).Audio)throw new InvalidOperationException("片段没有可分离的声音。");
            var lane=new MediaLane {Asset=AssetOf(c).Copy(),Start=Cuts.Take(i).Sum(x=>x.Length),
                In=c.Start,End=c.End,Gain=c.Gain,Speed=c.Speed};
            c.Muted=true;Lanes.Add(lane);return lane;
        }
        public void FreezeLane(MediaLane lane,double at,double seconds){
            if(!lane.Video||at<lane.Start||at>=lane.Start+lane.Length||lane.Hold>0)
                throw new InvalidOperationException("请将播放头放在叠加视频内。");
            int index=Lanes.IndexOf(lane);
            var hold=lane.Copy();var tail=lane.Copy();
            double source=Math.Min(lane.At(at),Math.Max(lane.In,lane.Asset.Duration-1/lane.Asset.Rate));
            hold.Start=at;hold.Hold=Clamp(seconds,.05,3600);hold.In=source;hold.Muted=true;
            tail.In=lane.At(at);tail.Start=at+hold.Hold;
            Lanes.RemoveAt(index);
            if(at-lane.Start>.002){lane.End=tail.In;Lanes.Insert(index++,lane);}
            Lanes.Insert(index++,hold);
            if(tail.Length>.002)Lanes.Insert(index,tail);
        }
    }

    static class MediaDecode {
        internal static string Fit(int w,int h,string format="") {
            return "scale="+w+":"+h+":force_original_aspect_ratio=decrease:flags=lanczos,"+
                   (format.Length==0?"":"format="+format+",")+"pad="+w+":"+h+":(ow-iw)/2:(oh-ih)/2:black,setsar=1";
        }
        static string PerCut(Cut cut,double from,int fps,int width,int height,int frames,string format=""){
            string filter=cut.Hold>0
                ?"loop=loop=-1:size=1:start=0,setpts=N/("+fps+"*TB),fps="+fps
                :"trim=duration="+Media.N(cut.End-from)+",setpts=(PTS-STARTPTS)/"+Media.N(cut.Speed)+",tpad=stop_mode=clone:stop_duration=1,fps="+fps;
            return filter+",trim=end_frame="+frames+","+Fit(width,height,format);
        }
        internal static string Pipe(EditDocument doc,Cut cut,double from,int fps,int width,int height,int frames){
            var asset=doc.AssetOf(cut);
            return "-v error -threads 2 -ss "+Media.N(from)+" -i "+Media.Q(asset.Path)+
                " -an -vf "+PerCut(cut,from,fps,width,height,frames)+" -frames:v "+frames+" -pix_fmt bgra -f rawvideo pipe:1";
        }

        // Bound decoder buffers and command-line length. Larger projects stay
        // on the streaming single-reader path. The filter file never contains
        // user-supplied paths. Frame rounding is cumulative, never per clip.
        internal static bool CanBatch(EditDocument doc){
            return doc.Cuts.Count>1&&doc.Cuts.Count<=8&&doc.Cuts.Sum(c=>{
                var a=doc.AssetOf(c);return (long)a.Width*a.Height;
            })<=12582912&&doc.Cuts.Sum(c=>doc.AssetOf(c).Path.Length)<12000;
        }
        // Keep the audio mixer and video clock running across cut boundaries.
        // Seek only affected inputs, including a seek inside a held frame.
        internal static string PreviewPipe(EditDocument doc,double start,int fps,int w,int h) {
            int next=0;string sources;
            string graph=Batch(doc,fps,w,h,false,ref next,out sources,start,true)+"null[video]";
            return "-v error -filter_complex_threads 2"+sources+" -filter_complex "+
                Media.Q(graph.Replace("\n",""))+" -map [video] -an -r "+fps+
                " -fps_mode cfr -pix_fmt bgra -f rawvideo pipe:1";
        }
        internal static string Batch(EditDocument doc,int fps,int w,int h,bool plate,ref int next,out string extra,
                                     double start=0,bool preview=false){
            var args=new StringBuilder();var graph=new StringBuilder();var pads=new StringBuilder();
            double elapsed=-start;int frames=0,n=0;
            foreach(var c in doc.Cuts){
                double from=c.At(Math.Max(0,-elapsed));
                elapsed+=c.Length;
                int end=checked((int)Math.Ceiling(elapsed*fps-1e-7));
                if(end<=frames)continue;
                var asset=doc.AssetOf(c);
                args.Append(" -threads 1 -ss "+Media.N(from)+" -i "+Media.Q(asset.Path));
                string pad="[piece"+(n++)+"]";
                string filter=PerCut(c,from,fps,w,h,end-frames,preview?"bgra":plate?"rgb24":"yuv420p");
                graph.Append("["+(next++)+":v:0]"+filter+",setpts=N/("+fps+"*TB)"+pad+";\n");
                pads.Append(pad);frames=end;
            }
            extra=args.ToString();
            return graph.Append(pads).Append("concat=n="+n+":v=1:a=0,settb=1/"+fps+",setpts=N,").ToString();
        }
    }
}
