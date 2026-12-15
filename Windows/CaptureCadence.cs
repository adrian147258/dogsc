// Separate the sequence produced by the synthetic WPF window from the sequence
// that survives capture. Static frames and startup are excluded from motion loss.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DogSC.Windows;
using D=System.Drawing;

namespace DogSC.Replica {
    static class CadenceMarker {
        public const int Cells=18;
        public static byte[] Encode(int id){
            var samples=new byte[Cells];
            samples[0]=255;
            for(int bit=0;bit<16;bit++)samples[bit+1]=(byte)(((id>>bit)&1)*255);
            return samples;
        }
        static int Decode(byte[] samples,int offset){
            if(samples[offset]<180||samples[offset+17]>75)throw new InvalidDataException("Frame marker obscured");
            int id=0;
            for(int bit=0;bit<16;bit++)if(samples[offset+bit+1]>127)id|=1<<bit;
            return id;
        }
        public static int[] Read(string path){
            using(var p=Media.Start("ffmpeg","-v error -i "+Media.Q(path)+
                " -an -vf crop=576:32:0:0,scale=18:1:flags=neighbor,format=gray -fps_mode passthrough -f rawvideo pipe:1",true))
            using(var buffer=new MemoryStream()){
                var errors=p.StandardError.ReadToEndAsync();
                p.StandardOutput.BaseStream.CopyTo(buffer);p.WaitForExit();
                if(p.ExitCode!=0||buffer.Length==0||buffer.Length%Cells!=0)throw new IOException("Marker decode failed "+errors.Result);
                var data=buffer.ToArray();
                return Enumerable.Range(0,data.Length/Cells).Select(i=>Decode(data,i*Cells)).ToArray();
            }
        }
        public static string Measure(IEnumerable<int> ids,int expected){
            int previous=0,repeated=0,count=0,held=0,lastChange=0,updates=0;
            var intervals=new List<int>();
            foreach(int id in ids){
                if(id<previous||id>expected+1)throw new InvalidDataException("Invalid or reordered synthetic marker");
                if(id==0)continue;
                if(id==expected+1){held++;previous=id;continue;}
                count++;
                if(id==previous){repeated++;continue;}
                if(updates>0)intervals.Add(count-lastChange);
                lastChange=count;previous=id;updates++;
            }
            if(intervals.Count==0||held==0)throw new InvalidDataException("Missing motion or static section");
            intervals.Sort();
            return string.Format(CultureInfo.InvariantCulture,
                "moving={0} unique={1} missing_ids={2} repeated={3} p95_change_frames={4} static={5}",
                count,updates,expected-updates,repeated,intervals[(int)Math.Ceiling(intervals.Count*.95)-1],held);
        }
        internal static void Test(string folder){
            int[] ids={0,1,2,2,4,5,6,6};
            string raw=Path.Combine(folder,"marker.raw"),mp4=Path.Combine(folder,"marker.mp4");
            File.WriteAllBytes(raw,ids.SelectMany(Encode).ToArray());
            StudioMedia.Run("-v error -n -f rawvideo -pixel_format gray -video_size 18x1 -framerate 30 -i "+
                Media.Q(raw)+" -vf scale=576:32:flags=neighbor -c:v libx264 -pix_fmt yuv420p "+Media.Q(mp4),
                System.Threading.CancellationToken.None);
            var decoded=Read(mp4);
            if(!ids.SequenceEqual(decoded)||Measure(decoded,5)!="moving=5 unique=4 missing_ids=1 repeated=1 p95_change_frames=2 static=2")
                throw new InvalidDataException("Cadence marker regression");
        }
    }

    static partial class CapturePerformanceTests {
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);

        public static async Task RunCaptureMatrix(){
            string folder=Path.Combine(Media.Root,"bin","capture-matrix",Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string log=Path.Combine(Media.Root,"bin","capture-matrix-results.txt");
            File.WriteAllText(log,"Artifacts: "+folder+"\n");
            var screen=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            int completed=0;
            foreach(int height in new[]{1080,2160})foreach(int fps in new[]{30,60}){
                if(height==2160&&fps==30)continue;
                int width=height*16/9;
                string label=width+"x"+height+"-"+fps;
                if(screen.Width<width||screen.Height<height){
                    File.AppendAllText(log,"UNMEASURED "+label+" (primary monitor too small)\n");continue;
                }
                string output=Path.Combine(folder,label+".mp4");
                var scene=new Canvas {Background=UI.Brush("#193E51")};
                var box=new Border {Width=160,Height=120,Background=UI.Brush("#C5F4DD")};
                scene.Children.Add(box);
                var bits=new WriteableBitmap(CadenceMarker.Cells,1,96,96,PixelFormats.Gray8,null);
                var marker=new Image {Source=bits,Stretch=Stretch.Fill};
                RenderOptions.SetBitmapScalingMode(marker,BitmapScalingMode.NearestNeighbor);
                scene.Children.Add(marker);
                var window=new Window {WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Topmost=true,
                    ShowInTaskbar=false,Title="DogSC capture cadence test",Content=scene,Width=640,Height=360};
                CaptureSession session=null;
                var clock=new Stopwatch();
                int last=-1,expected=fps*50;
                var emitted=new List<int>();
                bool interrupted=false;
                window.Closing+=(s,e)=>{if(session!=null){e.Cancel=true;interrupted=true;}};
                window.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)interrupted=true;};
                EventHandler tick=(s,e)=>{
                    int id=clock.IsRunning?Math.Min(expected+1,1+(int)(clock.Elapsed.TotalSeconds*fps)):0;
                    if(id==last)return;
                    last=id;emitted.Add(id);
                    bits.WritePixels(new Int32Rect(0,0,CadenceMarker.Cells,1),CadenceMarker.Encode(id),CadenceMarker.Cells,0);
                    Canvas.SetLeft(box,(Math.Sin(id*4.0/fps)+1)*Math.Max(0,scene.ActualWidth-180)/2);
                    Canvas.SetTop(box,80+(Math.Cos(id*3.0/fps)+1)*Math.Max(0,scene.ActualHeight-220)/2);
                };
                try{
                    window.Show();
                    var handle=new WindowInteropHelper(window).Handle;
                    var scale=PresentationSource.FromVisual(window).CompositionTarget.TransformToDevice;
                    marker.Width=576/scale.M11;marker.Height=32/scale.M22;
                    if(!SetWindowPos(handle,new IntPtr(-1),screen.X,screen.Y,width,height,0))throw new IOException("Test window positioning failed");
                    CompositionTarget.Rendering+=tick;
                    await Task.Delay(600);
                    RECT rect;var origin=new Native.Point();
                    if(!GetClientRect(handle,out rect)||!ClientToScreen(handle,ref origin)||
                       rect.Right-rect.Left!=width||rect.Bottom-rect.Top!=height||origin.X!=screen.X||origin.Y!=screen.Y||!window.IsVisible||!window.IsActive||interrupted)
                        throw new IOException("Synthetic surface does not cover the exact requested bounds");
                    session=await CaptureEngine.StartBenchmark(new D.Rectangle(origin.X,origin.Y,width,height),fps,output,false);
                    double cpu=session.CpuSeconds;clock.Start();
                    while(clock.Elapsed.TotalSeconds<60&&!interrupted&&window.IsVisible&&window.IsActive&&!session.Process.HasExited)
                        await Task.Delay(100);
                    bool complete=clock.Elapsed.TotalSeconds>=60;
                    double load=(session.CpuSeconds-cpu)/clock.Elapsed.TotalSeconds;
                    if(await CaptureEngine.Finish(session,output)||!complete)throw new IOException("Incomplete capture "+label);
                    CompositionTarget.Rendering-=tick;window.Hide();
                    var doc=await Task.Run(()=>StudioMedia.Import(output));
                    if(doc.Width!=width||doc.Height!=height||doc.Duration<59.9||Math.Abs(doc.FrameRate-fps)>.01)
                        throw new IOException("Recording format or duration changed");
                    var ids=await Task.Run(()=>CadenceMarker.Read(output));
                    File.WriteAllLines(output+".source.txt",emitted.Select(i=>i.ToString()).ToArray());
                    File.WriteAllLines(output+".recorded.txt",ids.Select(i=>i.ToString()).ToArray());
                    File.AppendAllText(log,label+" "+session.Backend+" source_updates="+emitted.Count(i=>i>0&&i<=expected)+
                        " ffmpeg_cpu_cores="+load.ToString("F3",CultureInfo.InvariantCulture)+" dropped="+session.Dropped+
                        " duplicated="+session.Duplicated+" "+CadenceMarker.Measure(ids,expected)+"\n");
                    completed++;
                }finally{
                    CompositionTarget.Rendering-=tick;
                    if(session!=null){
                        try{if(!session.Process.HasExited)session.Process.Kill();}catch(InvalidOperationException){}
                        session.Process.Dispose();session=null;
                    }
                    window.Close();
                }
            }
            if(completed==0)throw new IOException("At least a 1920x1080 primary display required");
            if(completed!=3)throw new IOException("Completed "+completed+"/3 captures. Remaining mode unmeasured.");
            File.AppendAllText(log,"PASS: completed 3/3 synthetic captures. Review frame data and run a separate A/V drift check.\n");
        }
    }
}
