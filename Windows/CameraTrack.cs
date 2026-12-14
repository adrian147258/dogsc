// Adapted from RecorderCore/CameraMotion.swift. MIT, Copyright (c) 2026 神烦老狗.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using DogSC.Windows;

namespace DogSC.Replica {
    public sealed class CameraLayout {
        public string Source;
        public bool Visible=true, Mirror, Fullscreen;
        public double X=.86,Y=.82,Size=.35,Roundness=.5,Opacity=1,Delay;
        internal CameraLayout Copy(){ return (CameraLayout)MemberwiseClone(); }

        internal void Validate() {
            if (new[]{X,Y,Size,Roundness,Opacity,Delay}.Any(v=>!EditDocument.Finite(v)))
                throw new InvalidDataException("摄像头布局参数无效。");
            if (!string.IsNullOrEmpty(Source) && (!Path.IsPathRooted(Source)||!File.Exists(Source)))
                throw new FileNotFoundException("找不到摄像头素材。请恢复原文件。");
            X=EditDocument.Clamp(X,0,1);Y=EditDocument.Clamp(Y,0,1);
            Size=EditDocument.Clamp(Size,.05,1);Roundness=EditDocument.Clamp(Roundness,0,.5);
            Opacity=EditDocument.Clamp(Opacity,0,1);Delay=EditDocument.Clamp(Delay,-2,2);
        }

        internal bool Active {get{return Visible&&!string.IsNullOrEmpty(Source);}}

        internal void Draw(Graphics g,MotionEvaluator motion,EditDocument doc,double time,int width,int height) {
            if (!Active) return;
            int index;
            double source=doc.SourceTime(time,out index)-Delay;
            if (source<0||doc.Cuts[index].Asset!=null) return;
            double x=X,y=Y,size=Size,round=Roundness,alpha=Opacity;
            var clip=doc.Overlays.LastOrDefault(o=>o.Kind=="camera"&&o.Contains(time));
            if (clip!=null) {
                double f=EffectRenderer.Envelope(clip,time);
                x+=(clip.X-x)*f; y+=(clip.Y-y)*f; size+=(clip.Width-size)*f;
                round+=(clip.Corner-round)*f; alpha+=(clip.Opacity-alpha)*f;
            }
            if (alpha<=.001) return;
            var image=motion.CameraFrame(Source,source);
            if (image==null) return;
            int edge=Math.Max(2,(int)Math.Round(Math.Min(width,height)*size));
            var rect=Fullscreen ? new Rectangle(0,0,width,height) :
                new Rectangle((int)Math.Round((width-edge)*x),(int)Math.Round((height-edge)*y),edge,edge);
            double scale=Math.Max((double)rect.Width/image.Width,(double)rect.Height/image.Height);
            float w=(float)(rect.Width/scale),h=(float)(rect.Height/scale);
            var state=g.Save();
            try {
                if (Mirror) { g.TranslateTransform(rect.Left+rect.Right,0);g.ScaleTransform(-1,1); }
                using(var mask=StudioRenderer.Round(rect,Fullscreen?0:(float)(edge*round)))
                using(var attrs=new ImageAttributes()) {
                    g.SetClip(mask,CombineMode.Intersect);
                    var matrix=new ColorMatrix();matrix.Matrix33=(float)alpha;attrs.SetColorMatrix(matrix);
                    g.DrawImage(image,rect,(image.Width-w)/2,(image.Height-h)/2,w,h,GraphicsUnit.Pixel,attrs);
                }
            } finally { g.Restore(state); }
        }
    }

    public partial class MotionEvaluator {
        CameraReader cameraReader;
        internal CancellationToken RenderToken;
        internal Bitmap CameraFrame(string file,double seconds) {
            if (cameraReader==null)cameraReader=new CameraReader(file,RenderToken);
            return cameraReader.Read(seconds);
        }
    }

    // Sequential reads share a decoder. Reordering or jumping across a long gap
    // seeks a new reader rather than caching the recording in memory.
    sealed class CameraReader:IDisposable {
        readonly string file;
        readonly int width,height;
        readonly double duration,rate;
        readonly Bitmap frame;
        readonly byte[] pixels;
        readonly CancellationToken token;
        CancellationTokenRegistration registration;
        Process process;
        Task<string> errors;
        int current=-1;
        public CameraReader(string path,CancellationToken cancellation,double fps=30) {
            rate=Math.Min(90,Math.Max(1,fps));
            file=path;token=cancellation;
            var media=StudioMedia.Import(file);
            duration=media.Duration;
            width=media.Width;height=media.Height;
            pixels=new byte[checked(width*height*4)];
            frame=new Bitmap(width,height,PixelFormat.Format32bppArgb);
        }
        public Bitmap Read(double seconds) {
            token.ThrowIfCancellationRequested();
            if(seconds>=duration)return null;
            int target=(int)Math.Floor(seconds*rate+1e-5);
            if(process==null||target<current||target-current>30){
                CloseReader();
                process=Media.Start("ffmpeg","-v error -threads 2 -ss "+Media.N(target/rate)+" -i "+Media.Q(file)+
                    " -an -vf tpad=stop_mode=clone:stop_duration=1,fps="+Media.N(rate)+",scale="+width+":"+height+" -pix_fmt bgra -f rawvideo pipe:1",true);
                errors=process.StandardError.ReadToEndAsync();
                var reader=process;
                registration=token.Register(()=>{try{if(!reader.HasExited)reader.Kill();}catch{}});
                current=target-1;
            }
            while(current<target){
                int count,used=0;
                while(used<pixels.Length&&(count=process.StandardOutput.BaseStream.Read(pixels,used,pixels.Length-used))>0)used+=count;
                token.ThrowIfCancellationRequested();
                if(used!=pixels.Length){
                    process.WaitForExit();
                    if(process.ExitCode!=0||used!=0)throw new IOException("摄像头解码失败。"+errors.Result);
                    return null;
                }
                if(++current!=target)continue;
                var data=frame.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
                try{Marshal.Copy(pixels,0,data.Scan0,pixels.Length);}finally{frame.UnlockBits(data);}
            }
            return frame;
        }
        void CloseReader(){
            if(process==null)return;
            registration.Dispose();
            try{if(!process.HasExited)process.Kill();process.WaitForExit();}catch(InvalidOperationException){}
            process.Dispose();process=null;
        }
        public void Dispose(){CloseReader();frame.Dispose();}
    }
}
