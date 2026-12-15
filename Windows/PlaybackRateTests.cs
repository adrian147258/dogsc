using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DogSC.Windows;

namespace DogSC.Replica {
 public partial class Studio {
  Action previewProbe;
  // Count submissions and WPF rendering opportunities separately. Neither
  // counter establishes physical display cadence or sample-accurate A/V sync.
  public async Task VerifyPreviewMatrix(string folder) {
   Directory.CreateDirectory(folder);
   string log=Path.Combine(Media.Root,"bin","preview-matrix-results.txt");
   File.WriteAllText(log,"Synthetic source, silent playback. WPF callbacks only.\n");
   foreach(int height in new[]{1080,2160})foreach(int fps in new[]{30,60}){
    if(height==2160&&fps==30)continue;
    string label=(height*16/9)+"x"+height;
    string file=Path.Combine(folder,label+"-"+fps+".mp4");
    await Task.Run(()=>StudioMedia.Run("-v error -n -f lavfi -i testsrc2=size="+label+":rate="+fps+
     " -f lavfi -i sine=frequency=440:sample_rate=48000 -t 4 -c:v libx264 -preset ultrafast -threads 4 -c:a aac "+Media.Q(file),CancellationToken.None));
    await Load(file);
    if(Doc==null||Doc.Source!=file||Doc.Height!=height||Math.Abs(Doc.FrameRate-fps)>.01)
     throw new IOException("Failed to load preview fixture "+file);
    Doc.Style.Volume=0;audio.Volume=0;
    Doc.Zooms.Add(new Zoom {Start=.2,End=3.8,Scale=1.6,X=.6,Y=.5});
    foreach(double scale in new[]{1.0,.75,.5}){
     previewQuality=scale;
     var wall=Stopwatch.StartNew();
     var submissions=new List<double>();
     var compositions=new List<double>();
     int seen=0;
     EventHandler tick=(s,e)=>{
      if(seen!=submissions.Count){seen=submissions.Count;compositions.Add(wall.Elapsed.TotalMilliseconds);}
     };
     try{
      while(rendering&&wall.Elapsed.TotalSeconds<15)await Task.Delay(10);
      var previous=preview.Source;
      wall.Restart();Seek(1.5);
      while((rendering||preview.Source==previous)&&wall.Elapsed.TotalSeconds<15)await Task.Delay(10);
      if(rendering||preview.Source==previous)throw new Exception("Preview seek failed");
      double seek=wall.Elapsed.TotalMilliseconds;
      Seek(0);
      previewProbe=()=>submissions.Add(wall.Elapsed.TotalMilliseconds);
      System.Windows.Media.CompositionTarget.Rendering+=tick;
      wall.Restart();Play();
      while(playing&&wall.Elapsed.TotalSeconds<30)await Task.Delay(10);
      if(playing||position<3.9||submissions.Count<2||compositions.Count<2)
       throw new Exception("Incomplete playback. Keep the editor window visible.");
      File.AppendAllText(log,string.Format(System.Globalization.CultureInfo.InvariantCulture,
       "source={0}@{1} viewport={2:F0}x{3:F0} scale={4:F2} seek_ms={5:F2} first_ms={6:F2} submitted={7}/{8} submit_p95_ms={9:F2} wpf_frames={10} wpf_p95_ms={11:F2} elapsed_ms={12:F2}\n",
       label,fps,preview.ActualWidth,preview.ActualHeight,scale,seek,submissions[0],submissions.Count,4*fps,
       P95Gap(submissions),compositions.Count,P95Gap(compositions),wall.Elapsed.TotalMilliseconds));
     }finally{
      System.Windows.Media.CompositionTarget.Rendering-=tick;
      previewProbe=null;previewQuality=1;Pause();
     }
    }
   }
   File.AppendAllText(log,"PASS: completed all 9 playback runs, measurements require native review.\n");
  }
  static double P95Gap(List<double> samples){
   var gaps=samples.Skip(1).Select((v,i)=>v-samples[i]).OrderBy(x=>x).ToArray();
   return gaps[(int)Math.Ceiling(.95*gaps.Length)-1];
  }

  async Task MeasurePreview(string folder) {
   var observations=new List<string>();
   foreach(double quality in new[]{1.0,.75,.5}){
    var samples=new List<double>();
    var watch=Stopwatch.StartNew();
    previewQuality=quality;
    previewProbe=()=>samples.Add(watch.Elapsed.TotalMilliseconds);
    try{
     Seek(0);Play();
     while(playing&&watch.Elapsed.TotalSeconds<15)await Task.Delay(25);
     if(playing||samples.Count<2)throw new Exception("预览没有正常完成");
     observations.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
      "scale={0:F2} first_ms={1:F2} presented={2} interval_p95_ms={3:F2} wall_ms={4:F2}",
      quality,samples[0],samples.Count,P95Gap(samples),watch.Elapsed.TotalMilliseconds));
    }finally{previewProbe=null;previewQuality=1;Pause();}
   }
   File.WriteAllLines(Path.Combine(Media.Root,"bin","preview-timing.txt"),observations);
  }
  public async Task VerifyPlaybackRate(string folder){Directory.CreateDirectory(folder);string source=Path.Combine(folder,"source.mp4");await Task.Run(()=>StudioMedia.Run("-v error -y -f lavfi -i testsrc2=size=640x360:rate=60 -f lavfi -i sine=frequency=440:sample_rate=48000 -t 4 -c:v libx264 -preset ultrafast -c:a aac "+Media.Q(source),CancellationToken.None));await Load(source);if(Doc==null||Doc.Cuts.Count!=1||Doc.Cuts[0].Speed!=1||!Doc.Audio)throw new Exception("录制项目没有默认 1 倍速或音轨");Doc.Style.AutoZoom=true;Doc.Style.Follow=true;Doc.Zooms.Clear();Doc.Zooms.Add(new Zoom {Start=0,End=Doc.Length,Scale=2,Automatic=true});Doc.IndependentCursor=true;for(int i=0;i<240;i++)Doc.Pointer.Add(new PointerSample {Time=i/60.0,X=.3+.4*i/240.0,Y=.5,Click=i%60==0});Doc.Style.Volume=0;audio.Volume=0;await MeasurePreview(folder);playbackTestDelay=70;Seek(0);Play();var startup=Stopwatch.StartNew();while(position<.05&&playing&&startup.Elapsed.TotalSeconds<8)await Task.Delay(30);if(position<.05)throw new Exception("预览未启动");double start=position;var watch=Stopwatch.StartNew();await Task.Delay(1600);double advanced=position-start,elapsed=watch.Elapsed.TotalSeconds;if(advanced<elapsed*.7||advanced>elapsed*1.35)throw new Exception("播放进度与真实时间不符："+advanced+" / "+elapsed);var endWatch=Stopwatch.StartNew();while(playing&&endWatch.Elapsed.TotalSeconds<7)await Task.Delay(30);if(playing||position<3.8)throw new Exception("播放未按正常速度结束："+position);playbackTestDelay=0;Doc.Cuts[0].Speed=.5;Seek(0);Play();startup.Restart();while(position<.05&&playing&&startup.Elapsed.TotalSeconds<8)await Task.Delay(30);await Task.Delay(1000);int index;double timeline=position,sourceTime=Doc.SourceTime(timeline,out index);if(timeline<.65||Math.Abs(sourceTime-timeline*.5)>.03)throw new Exception("手动 0.5 倍速不正确："+timeline+" / "+sourceTime);Pause();playbackTestDelay=0;dirty=false;File.WriteAllText(Path.Combine(Media.Root,"bin","playback-rate-results.txt"),"PASS: 60 FPS video with mouse-follow zoom and audio plays at normal wall-clock rate under 70 ms per-frame render delay; slow frames are skipped; intentional 0.5x remains available.\n");}
 }
}
